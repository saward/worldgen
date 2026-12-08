namespace WorldGen;

/// Stage 1-4: landmass, climate, rivers, biome paint, special-biome overlays.
/// The guiding rule: no large area may be homogeneous. Coastlines are
/// domain-warped, biome borders are dithered, and every biome gets local
/// texture from later decor passes.
public static partial class Gen
{
    private const int W = World.W, H = World.H;

    public static void Heightmap(World w, Noise nBase, Noise nWarp1, Noise nWarp2, Noise nRidge, Noise nMask, Noise nIsle)
    {
        Parallel.For(0, H, y =>
        {
            for (int x = 0; x < W; x++)
            {
                float fx = x, fy = y;

                // Two-level domain warp: this is what kills smooth, boring
                // coastlines. The second warp feeds the first.
                float q1 = nWarp1.Fbm(fx / 420f, fy / 420f, 4);
                float q2 = nWarp1.Fbm(fx / 420f + 5.2f, fy / 420f + 1.3f, 4);
                float r1 = nWarp2.Fbm(fx / 160f + 4f * q1, fy / 160f + 4f * q2, 4);
                float r2 = nWarp2.Fbm(fx / 160f + 4f * q1 + 8.1f, fy / 160f + 4f * q2 + 2.7f, 4);
                float wx = fx + 260f * q1 + 60f * r1;
                float wy = fy + 260f * q2 + 60f * r2;

                float cont = nBase.Fbm(wx / 950f, wy / 950f, 6);          // continents
                float detail = nBase.Fbm(wx / 180f, wy / 180f, 5) * 0.22f; // coastal crinkle
                float h = cont + detail;

                // Mountain chains: ridged noise gated by a slowly-varying mask
                // so ranges form belts instead of uniform roughness.
                float mask = MathF.Max(0f, nMask.Fbm(fx / 1100f, fy / 1100f, 3) + 0.15f);
                float ridge = nRidge.Ridged(wx / 340f, wy / 340f, 5);
                h += ridge * ridge * mask * 1.1f;

                // Island arcs: sparse bright spots that only matter at sea.
                float isle = MathF.Max(0f, nIsle.Fbm(fx / 95f, fy / 95f, 4) - 0.38f);
                if (cont < -0.05f) h += isle * 1.9f;

                w.Height[World.Idx(x, y)] = h;
            }
        });

        // Sea level by quantile: every seed gets ~52% land regardless of how
        // the noise came out.
        var sample = new float[4096];
        var rs = new Rng(w.Seed ^ 0xA11CE);
        for (int i = 0; i < sample.Length; i++) sample[i] = w.Height[rs.Next(W * H)];
        Array.Sort(sample);
        w.SeaLevel = sample[(int)(sample.Length * 0.48f)];
    }

    public static void Climate(World w, Noise nT, Noise nM)
    {
        float sea = w.SeaLevel;
        Parallel.For(0, H, y =>
        {
            for (int x = 0; x < W; x++)
            {
                int i = World.Idx(x, y);
                float lat = y / (float)H;                       // 0 = north pole-ish
                float alt = MathF.Max(0, w.Height[i] - sea);
                float t = 0.12f + lat * 0.95f                   // hot south
                          + nT.Fbm(x / 600f, y / 600f, 4) * 0.18f
                          - alt * 1.15f;
                float m = 0.5f + nM.Fbm(x / 520f, y / 520f, 4) * 0.55f
                          + nM.Fbm(x / 110f + 9f, y / 110f, 3) * 0.18f;
                w.Temp[i] = Math.Clamp(t, 0f, 1f);
                w.Moist[i] = Math.Clamp(m, 0f, 1f);
            }
        });
    }

    /// Droplet rivers: start high, walk downhill with carving, pond when
    /// stuck, join the sea or another river. Narrow (1-2 tiles) on purpose —
    /// wide rivers read as empty space.
    public static void Rivers(World w, Rng rng, Noise meander)
    {
        float sea = w.SeaLevel;
        var springs = new List<(int x, int y)>();
        int attempts = 0;
        while (springs.Count < 240 && attempts++ < 30000)
        {
            int x = rng.Range(8, W - 8), y = rng.Range(8, H - 8);
            float h = w.Height[World.Idx(x, y)];
            if (h < sea + 0.18f || w.Moist[World.Idx(x, y)] < 0.35f) continue;
            bool far = true;
            foreach (var s in springs)
                if (Math.Abs(s.x - x) + Math.Abs(s.y - y) < 55) { far = false; break; }
            if (far) springs.Add((x, y));
        }

        foreach (var (sx, sy) in springs)
        {
            int x = sx, y = sy;
            float hCur = w.Height[World.Idx(x, y)];
            int len = 0, carved = 0;
            var path = new List<int>(512);
            while (len++ < 3000)
            {
                int i = World.Idx(x, y);
                if (w.Height[i] < sea) break;                   // reached the sea
                if (w.IsRiver(x, y) && len > 4) break;          // joined another river
                path.Add(i);
                w.Flag(x, y, 16);

                int bx = x, by = y; float best = float.MaxValue;
                float bias = meander.At(x / 23f, y / 23f) * 0.012f;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        int nx = x + dx, ny = y + dy;
                        if (!World.In(nx, ny)) continue;
                        int ni = World.Idx(nx, ny);
                        if (path.Count > 1 && ni == path[^2]) continue;
                        float hh = w.Height[ni] + ((dx + dy) % 2 == 0 ? 0.0008f : 0f) + (dx == 1 ? bias : dx == -1 ? -bias : 0);
                        if (hh < best) { best = hh; bx = nx; by = ny; }
                    }
                if (bx == x && by == y) break;
                if (best >= hCur)
                {
                    // Stuck in a pit: carve through, or pond and give up if
                    // we've been carving too long.
                    if (++carved > 350) { Pond(w, x, y, 2 + rng.Next(3)); break; }
                    w.Height[World.Idx(bx, by)] = hCur - 0.0004f;
                }
                x = bx; y = by;
                hCur = w.Height[World.Idx(x, y)];

                // Lower reaches widen to 2 tiles.
                if (path.Count > 220 && World.In(x + 1, y)) w.Flag(x + 1, y, 16);
            }
            if (path.Count < 25)                                 // trickle: erase
                foreach (var i in path) w.Flags[i] &= unchecked((byte)~16);
        }
    }

    private static void Pond(World w, int cx, int cy, int r)
    {
        for (int y = cy - r; y <= cy + r; y++)
            for (int x = cx - r; x <= cx + r; x++)
                if (World.In(x, y) && (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r)
                    w.Flag(x, y, 16);
    }

    public static void Biomes(World w, Noise dither, Noise patch)
    {
        float sea = w.SeaLevel;
        Parallel.For(0, H, y =>
        {
            for (int x = 0; x < W; x++)
            {
                int i = World.Idx(x, y);
                float h = w.Height[i];
                float rel = h - sea;
                // Dither climate before lookup → ragged organic borders.
                float t = w.Temp[i] + dither.At(x / 13f, y / 13f) * 0.05f;
                float m = w.Moist[i] + dither.At(x / 17f + 99, y / 17f) * 0.07f;
                float pv = patch.Fbm(x / 60f, y / 60f, 3);

                byte ter;
                if (rel < -0.16f) ter = T.DeepOcean;
                else if (rel < -0.035f) ter = T.Ocean;
                else if (rel < 0f) ter = T.Shallows;
                else if (rel > 0.46f) ter = t < 0.45f ? T.Snow : T.Mountain;
                else if (rel > 0.36f) ter = t < 0.4f ? T.Alpine : T.Mountain;
                else if (rel > 0.30f) ter = pv > 0.15f ? T.Scree : T.Hills;
                else if (t < 0.14f) ter = m > 0.6f ? T.Ice : T.Snow;
                else if (t < 0.26f) ter = m > 0.55f ? T.Taiga : T.Tundra;
                else if (t > 0.74f && m < 0.26f) ter = T.Sand;
                else if (t > 0.70f && m < 0.38f) ter = pv > 0.2f ? T.Badlands : T.RockyDesert;
                else if (t > 0.68f && m > 0.72f) ter = T.Jungle;
                else if (m > 0.78f && t > 0.32f && rel < 0.08f) ter = pv > 0f ? T.Swamp : T.Marsh;
                else if (m > 0.62f) ter = m > 0.7f ? T.DenseForest : T.Forest;
                else if (m > 0.47f) ter = pv > 0.25f ? T.Forest : (t > 0.6f ? T.Grass : T.Meadow);
                else if (t > 0.62f && m < 0.42f) ter = T.Savanna;
                else if (m < 0.36f) ter = T.Shrubland;
                else ter = pv > 0.3f ? T.Meadow : T.Grass;

                w.Terrain[i] = ter;
                if (rel < 0) w.Flags[i] |= 1;
            }
        });

        // Rivers & ponds onto the map (after biome paint so they always win).
        Parallel.For(0, H, y =>
        {
            for (int x = 0; x < W; x++)
            {
                int i = World.Idx(x, y);
                if ((w.Flags[i] & 16) != 0 && (w.Flags[i] & 1) == 0)
                {
                    w.Terrain[i] = w.Temp[i] < 0.14f ? T.Ice : T.River;
                    w.Flags[i] |= 1;
                }
            }
        });

        // Beaches / gravel shores where land meets sea.
        var ter2 = (byte[])w.Terrain.Clone();
        Parallel.For(1, H - 1, y =>
        {
            for (int x = 1; x < W - 1; x++)
            {
                int i = World.Idx(x, y);
                if ((w.Flags[i] & 1) != 0) continue;
                if (w.Height[i] - sea > 0.025f) continue;
                bool nearSea = false;
                for (int dy = -2; dy <= 2 && !nearSea; dy++)
                    for (int dx = -2; dx <= 2 && !nearSea; dx++)
                    {
                        if (!World.In(x + dx, y + dy)) continue;
                        byte tt = ter2[World.Idx(x + dx, y + dy)];
                        if (tt == T.Ocean || tt == T.Shallows) nearSea = true;
                    }
                if (nearSea)
                    w.Terrain[i] = w.Temp[i] < 0.3f ? T.GravelShore : T.Beach;
            }
        });
    }

    /// Hand-placed special biomes: one circle of weird is worth a thousand
    /// tiles of plain forest. Each overlays terrain and seeds its own flavour.
    public static void SpecialBiomes(World w, Rng rng, Noise shape)
    {
        // Volcanic fields
        int volcanoes = 2 + rng.Next(3);
        for (int v = 0; v < volcanoes; v++)
        {
            var (cx, cy) = FindSpot(w, rng, 4000, (x, y) =>
                w.Height[World.Idx(x, y)] - w.SeaLevel > 0.25f && !w.IsReserved(x, y));
            if (cx < 0) continue;
            string name = Names.Region(rng, "volcanic");
            Overlay(w, shape, cx, cy, 26, (x, y, d, n) =>
            {
                int i = World.Idx(x, y);
                if ((w.Flags[i] & 1) != 0) return;
                float e = d + n * 6f;
                if (e < 3) { w.Terrain[i] = T.Lava; w.Flags[i] |= 1; }
                else if (e < 8) w.Terrain[i] = T.LavaRock;
                else if (e < 19) w.Terrain[i] = T.Ash;
                else w.Terrain[i] = T.Scorched;
            });
            // Lava trickles downhill from the caldera.
            for (int s = 0; s < 3; s++) LavaFlow(w, rng, cx, cy);
            w.AddPoi("volcano", name, cx, cy, "An active volcano. The air shimmers.");
            w.Reserve(cx, cy, 6);
        }

        // Blighted land
        int blights = 1 + rng.Next(2);
        for (int v = 0; v < blights; v++)
        {
            var (cx, cy) = FindSpot(w, rng, 4000, (x, y) =>
                IsPlainLand(w, x, y) && !w.IsReserved(x, y));
            if (cx < 0) continue;
            Overlay(w, shape, cx, cy, 20, (x, y, d, n) =>
            {
                int i = World.Idx(x, y);
                if ((w.Flags[i] & 1) != 0) return;
                if (d + n * 5f < 18) w.Terrain[i] = T.Blight;
            });
            w.AddPoi("blight", $"Blight of {Names.Figure(rng)}", cx, cy, "The land here is wrong. Nothing wholesome grows.");
        }

        // Feywood
        int feys = 2 + rng.Next(2);
        for (int v = 0; v < feys; v++)
        {
            var (cx, cy) = FindSpot(w, rng, 5000, (x, y) =>
            {
                byte t = w.Ter(x, y);
                return (t == T.Forest || t == T.DenseForest || t == T.Meadow) && !w.IsReserved(x, y);
            });
            if (cx < 0) continue;
            Overlay(w, shape, cx, cy, 19, (x, y, d, n) =>
            {
                int i = World.Idx(x, y);
                if ((w.Flags[i] & 1) != 0) return;
                if (d + n * 5f < 17) w.Terrain[i] = T.FeyGrass;
            });
            w.AddPoi("feywood", Names.Elvish(rng), cx, cy, "A wood where the light falls strangely. The fair folk are near.");
        }

        // Crystal fields
        int crys = 1 + rng.Next(2);
        for (int v = 0; v < crys; v++)
        {
            var (cx, cy) = FindSpot(w, rng, 4000, (x, y) =>
            {
                byte t = w.Ter(x, y);
                return (t == T.Tundra || t == T.Hills || t == T.Scree || t == T.Alpine) && !w.IsReserved(x, y);
            });
            if (cx < 0) continue;
            Overlay(w, shape, cx, cy, 13, (x, y, d, n) =>
            {
                int i = World.Idx(x, y);
                if ((w.Flags[i] & 1) != 0) return;
                if (d + n * 4f < 11) w.Terrain[i] = T.CrystalFld;
            });
            w.AddPoi("crystal", $"The {Names.Adjective(rng)} Shards", cx, cy, "Crystal spires hum at a pitch just below hearing.");
        }

        // Fungal forests
        int shrooms = 1 + rng.Next(2);
        for (int v = 0; v < shrooms; v++)
        {
            var (cx, cy) = FindSpot(w, rng, 4000, (x, y) =>
            {
                byte t = w.Ter(x, y);
                return (t == T.Swamp || t == T.Marsh || t == T.DenseForest) && !w.IsReserved(x, y);
            });
            if (cx < 0) continue;
            Overlay(w, shape, cx, cy, 15, (x, y, d, n) =>
            {
                int i = World.Idx(x, y);
                if ((w.Flags[i] & 1) != 0) return;
                if (d + n * 4f < 13) w.Terrain[i] = T.MushSoil;
            });
            w.AddPoi("fungal", $"The {Names.Adjective(rng)} Sporewood", cx, cy, "Towercaps the size of oaks. Spores drift like snow.");
        }
    }

    private static void LavaFlow(World w, Rng rng, int x, int y)
    {
        for (int s = 0; s < 22; s++)
        {
            int bx = x, by = y; float best = float.MaxValue;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    int nx = x + dx, ny = y + dy;
                    if (!World.In(nx, ny)) continue;
                    float hh = w.Height[World.Idx(nx, ny)] + rng.Float() * 0.01f;
                    if (hh < best) { best = hh; bx = nx; by = ny; }
                }
            if (bx == x && by == y) break;
            x = bx; y = by;
            int i = World.Idx(x, y);
            if ((w.Flags[i] & 1) != 0 && w.Terrain[i] != T.Lava) break;
            w.Terrain[i] = T.Lava;
            w.Flags[i] |= 1;
        }
    }

    private static void Overlay(World w, Noise shape, int cx, int cy, int r, Action<int, int, float, float> paint)
    {
        for (int y = Math.Max(0, cy - r); y <= Math.Min(H - 1, cy + r); y++)
            for (int x = Math.Max(0, cx - r); x <= Math.Min(W - 1, cx + r); x++)
            {
                float d = MathF.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                if (d > r) continue;
                paint(x, y, d, shape.At(x / 9f, y / 9f));
            }
    }

    public static bool IsPlainLand(World w, int x, int y)
    {
        byte t = w.Ter(x, y);
        return !w.IsWater(x, y) && t != T.Mountain && t != T.Snow && t != T.Alpine && t != T.Lava;
    }

    public static (int, int) FindSpot(World w, Rng rng, int tries, Func<int, int, bool> ok)
    {
        for (int i = 0; i < tries; i++)
        {
            int x = rng.Range(16, W - 16), y = rng.Range(16, H - 16);
            if (ok(x, y)) return (x, y);
        }
        return (-1, -1);
    }
}
