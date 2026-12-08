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
                float t = 0.06f + lat * 1.08f                   // hot south, cold north,
                          + nT.Fbm(x / 800f, y / 800f, 4) * 0.26f   // both belts a little wider
                          - alt * 1.15f;
                // Broad moisture belts: big forests, big deserts, big swamps.
                float m = 0.50f + nM.Fbm(x / 750f, y / 750f, 4) * 0.72f
                          + nM.Fbm(x / 140f + 9f, y / 140f, 3) * 0.16f;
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
        // Fixed thresholds leave some seeds with no true mountains at all, so
        // the rock bands are quantiles over land height: every world gets real
        // ranges with hills at the skirts and snowcapped peaks at the core.
        var land = new List<float>(120_000);
        var lowMoist = new List<float>(60_000);
        for (int sy = 0; sy < H; sy += 5)
            for (int sx = 0; sx < W; sx += 5)
            {
                float r = w.Height[World.Idx(sx, sy)] - sea;
                if (r > 0f) land.Add(r);
                // moisture spectrum of the low-lying land, for the wetland quantile
                if (r > 0f && r < 0.06f) lowMoist.Add(w.Moist[World.Idx(sx, sy)]);
            }
        land.Sort();
        float Q(float p) => land[Math.Min(land.Count - 1, (int)(land.Count * p))];
        w.HillLevel = Q(0.90f); w.MntLevel = Q(0.935f); w.PeakLevel = Q(0.985f);
        // Fixed moisture thresholds leave dry seeds with no wetlands at all, so
        // swamps claim the wettest slice of the bottomlands on every world.
        lowMoist.Sort();
        float wetLevel = lowMoist.Count == 0 ? 0.74f
            : Math.Min(0.74f, lowMoist[Math.Min(lowMoist.Count - 1, (int)(lowMoist.Count * 0.90f))]);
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
                else if (rel > w.PeakLevel) ter = t < 0.52f ? T.Snow : T.Mountain;
                else if (rel > w.MntLevel) ter = t < 0.40f ? T.Alpine : T.Mountain;
                else if (rel > w.HillLevel) ter = pv > 0.15f ? T.Scree : T.Hills;
                else if (t < 0.14f) ter = m > 0.6f ? T.Ice : T.Snow;
                else if (t < 0.26f) ter = m > 0.52f ? T.Taiga : T.Tundra;
                else if (t > 0.72f && m < 0.30f) ter = T.Sand;
                else if (t > 0.68f && m < 0.40f) ter = pv > 0.2f ? T.Badlands : T.RockyDesert;
                else if (t > 0.64f && m > 0.62f) ter = T.Jungle;
                else if (m > wetLevel && t > 0.30f && rel < 0.09f) ter = pv > 0f ? T.Swamp : T.Marsh;
                else if (m > 0.52f) ter = m > 0.64f ? T.DenseForest : T.Forest;
                else if (m > 0.40f) ter = pv > 0.1f ? T.Forest : (t > 0.6f ? T.Grass : T.Meadow);
                else if (t > 0.60f && m < 0.36f) ter = T.Savanna;
                else if (m < 0.32f) ter = T.Shrubland;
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

    /// Hand-placed special biomes. Multi-lobed noisy patches, not circles:
    /// each biome sprawls through several overlapping lobes so its outline
    /// reads like geography, not like a stamp.
    /// Volcanic provinces, Vulcanus-style: two latitudinal belts — one
    /// sub-arctic, one at the desert's edge — where low-frequency noise
    /// gates big irregular wastelands of basalt, ash and open lava. The far
    /// north stays pure snow, the far south pure desert; the transition
    /// latitudes are where the world burns.
    public static void VolcanicProvinces(World w, Rng rng, Noise shape)
    {
        float LatWeight(int y)
        {
            float lat = y / (float)H;
            float n = (lat - 0.19f) / 0.09f, so = (lat - 0.83f) / 0.09f;
            return MathF.Max(MathF.Exp(-n * n), MathF.Exp(-so * so));
        }
        float Field(int x, int y) => (shape.Fbm(x / 320f + 777f, y / 320f + 777f, 4) + 0.55f) * LatWeight(y);

        // quantile threshold over the weighted field: every seed gets provinces
        var vals = new List<float>(80_000);
        var spots = new List<(int x, int y, float f)>();
        for (int sy = 10; sy < H - 10; sy += 6)
            for (int sx = 10; sx < W - 10; sx += 6)
            {
                if ((w.Flags[World.Idx(sx, sy)] & 1) != 0) continue;
                float f = Field(sx, sy);
                if (f > 0.01f) { vals.Add(f); if (f > 0.3f) spots.Add((sx, sy, f)); }
            }
        if (vals.Count < 100) return;
        vals.Sort();
        float thresh = vals[(int)(vals.Count * 0.955f)];
        float peak = vals[^1];
        if (peak - thresh < 0.01f) return;

        Parallel.For(0, H, y =>
        {
            for (int x = 0; x < W; x++)
            {
                int i = World.Idx(x, y);
                if ((w.Flags[i] & (1 | 4 | 8 | 16)) != 0) continue;
                float f = Field(x, y);
                if (f < thresh) continue;
                float q = (f - thresh) / (peak - thresh);
                float detail = shape.Fbm(x / 24f + 55f, y / 24f, 3);
                byte ter;
                if (q > 0.42f && detail > 0.20f) { ter = T.Lava; w.Flags[i] |= 1; }
                else if (q > 0.42f) ter = T.LavaRock;
                else if (q > 0.16f) ter = detail > 0.08f ? T.Ash : T.LavaRock;
                else ter = detail > 0.33f ? T.Scorched : T.Ash;
                w.Terrain[i] = ter;
                ulong h = Rng.Hash((ulong)x * 48611UL, (ulong)y * 59359UL);
                ushort feat = F.None;
                if (ter == T.Ash) feat = h % 41 == 0 ? F.BurntTree : h % 53 == 0 ? F.Bones : h % 47 == 0 ? F.Embers : F.None;
                else if (ter == T.LavaRock) feat = h % 29 == 0 ? F.Obsidian : h % 43 == 0 ? F.Steam : h % 59 == 0 ? F.RockPile : F.None;
                else if (ter == T.Scorched) feat = h % 31 == 0 ? F.BurntTree : h % 61 == 0 ? F.DeadTree : F.None;
                w.Feature[i] = feat;
            }
        });

        // name the hearts of the biggest provinces; something lives in the heat
        spots.Sort((a, b) => b.f.CompareTo(a.f));
        var named = new List<(int x, int y)>();
        foreach (var (sx, sy, f) in spots)
        {
            if (named.Count >= 4) break;
            if (f < thresh) break;
            byte t = w.Ter(sx, sy);
            if (t != T.Ash && t != T.LavaRock) continue;
            bool near = false;
            foreach (var (px, py) in named)
                if (Math.Abs(px - sx) + Math.Abs(py - sy) < 220) { near = true; break; }
            if (near) continue;
            named.Add((sx, sy));
            PutIfEmpty(w, sx + 1, sy, F.Elemental);
            PutIfEmpty(w, sx - 2, sy + 1, F.Obsidian);
            w.Reserve(sx, sy, 4);
            w.AddPoi("ashland", Names.Region(rng, "volcanic"), sx, sy,
                "Basalt sheets and drifting ash as far as the haze allows. The ground smokes where it cracks, and something in the heat-shimmer is walking.");
        }
    }

    public static void SpecialBiomes(World w, Rng rng, Noise shape)
    {
        // Special-biome sites keep their distance from each other.
        var placed = new List<(int x, int y)>();
        bool FarFrom(int x, int y, int minD)
        {
            foreach (var (px, py) in placed)
                if ((long)(px - x) * (px - x) + (long)(py - y) * (py - y) < (long)minD * minD) return false;
            return true;
        }

        // Volcanoes: a cone with radiating lava-flow fingers down the old
        // drainage lines, and an ash fan skewed by the prevailing wind.
        // Nothing about a real stratovolcano is circular from above.
        int volcanoes = 3 + rng.Next(2);
        for (int v = 0; v < volcanoes; v++)
        {
            // a cone rising out of an ash province is the natural order of things
            var (cx, cy) = FindSpot(w, rng, 4000, (x, y) =>
            {
                byte t = w.Ter(x, y);
                return (t == T.Ash || t == T.LavaRock) && !w.IsReserved(x, y) && FarFrom(x, y, 240);
            });
            if (cx < 0)
                (cx, cy) = FindSpot(w, rng, 6000, (x, y) =>
                    w.Height[World.Idx(x, y)] - w.SeaLevel > 0.25f && !w.IsReserved(x, y) && FarFrom(x, y, 240));
            if (cx < 0) continue;
            placed.Add((cx, cy));
            DrawVolcano(w, rng, shape, cx, cy);
            w.AddPoi("volcano", Names.Region(rng, "volcanic"), cx, cy, "An active volcano. The air shimmers.");
            w.Reserve(cx, cy, 8);
        }

        // Blighted land
        for (int v = 0; v < 2 + rng.Next(2); v++)
        {
            var (cx, cy) = FindSpot(w, rng, 4000, (x, y) => IsPlainLand(w, x, y) && !w.IsReserved(x, y) && FarFrom(x, y, 110));
            if (cx < 0) continue;
            OrganicPatch(w, rng, shape, cx, cy, 20, 4, (x, y) =>
            {
                int i = World.Idx(x, y);
                if ((w.Flags[i] & 1) == 0 && IsPlainLand(w, x, y)) w.Terrain[i] = T.Blight;
            });
            placed.Add((cx, cy));
            w.AddPoi("blight", $"Blight of {Names.Figure(rng)}", cx, cy, "The land here is wrong. Nothing wholesome grows.");
        }

        // Feywood
        for (int v = 0; v < 3 + rng.Next(2); v++)
        {
            var (cx, cy) = FindSpot(w, rng, 5000, (x, y) =>
            {
                byte t = w.Ter(x, y);
                return (t == T.Forest || t == T.DenseForest || t == T.Meadow) && !w.IsReserved(x, y) && FarFrom(x, y, 110);
            });
            if (cx < 0) continue;
            OrganicPatch(w, rng, shape, cx, cy, 22, 4, (x, y) =>
            {
                int i = World.Idx(x, y);
                if ((w.Flags[i] & 1) == 0 && IsPlainLand(w, x, y)) w.Terrain[i] = T.FeyGrass;
            });
            placed.Add((cx, cy));
            w.AddPoi("feywood", Names.Elvish(rng), cx, cy, "A wood where the light falls strangely. The fair folk are near.");
        }

        // Crystal fields
        for (int v = 0; v < 2 + rng.Next(2); v++)
        {
            var (cx, cy) = FindSpot(w, rng, 4000, (x, y) =>
            {
                byte t = w.Ter(x, y);
                return (t == T.Tundra || t == T.Hills || t == T.Scree || t == T.Alpine) && !w.IsReserved(x, y) && FarFrom(x, y, 110);
            });
            if (cx < 0) continue;
            OrganicPatch(w, rng, shape, cx, cy, 14, 3, (x, y) =>
            {
                int i = World.Idx(x, y);
                if ((w.Flags[i] & 1) == 0) w.Terrain[i] = T.CrystalFld;
            });
            placed.Add((cx, cy));
            w.AddPoi("crystal", $"The {Names.Adjective(rng)} Shards", cx, cy, "Crystal spires hum at a pitch just below hearing.");
        }

        // Fungal forests
        for (int v = 0; v < 2 + rng.Next(2); v++)
        {
            var (cx, cy) = FindSpot(w, rng, 4000, (x, y) =>
            {
                byte t = w.Ter(x, y);
                return (t == T.Swamp || t == T.Marsh || t == T.DenseForest) && !w.IsReserved(x, y) && FarFrom(x, y, 110);
            });
            if (cx < 0) continue;
            OrganicPatch(w, rng, shape, cx, cy, 17, 4, (x, y) =>
            {
                int i = World.Idx(x, y);
                if ((w.Flags[i] & 1) == 0 && IsPlainLand(w, x, y)) w.Terrain[i] = T.MushSoil;
            });
            placed.Add((cx, cy));
            w.AddPoi("fungal", $"The {Names.Adjective(rng)} Sporewood", cx, cy, "Towercaps the size of oaks. Spores drift like snow.");
        }
    }

    /// Paint a sprawling patch as a chain of noisy lobes random-walked from
    /// the seed point.
    private static void OrganicPatch(World w, Rng rng, Noise shape, int cx, int cy, int baseR, int lobes, Action<int, int> paint)
    {
        int x = cx, y = cy;
        for (int l = 0; l < lobes; l++)
        {
            int r = (int)(baseR * (0.55f + rng.Float() * 0.5f));
            for (int yy = Math.Max(0, y - r); yy <= Math.Min(H - 1, y + r); yy++)
                for (int xx = Math.Max(0, x - r); xx <= Math.Min(W - 1, x + r); xx++)
                {
                    float d = MathF.Sqrt((xx - x) * (xx - x) + (yy - y) * (yy - y)) / r;
                    if (d + shape.At(xx / 14f, yy / 14f) * 0.55f < 0.95f) paint(xx, yy);
                }
            double ang = rng.Double() * Math.PI * 2;
            x += (int)(Math.Cos(ang) * r * 0.9);
            y += (int)(Math.Sin(ang) * r * 0.9);
            if (!World.In(x, y)) break;
        }
    }

    private static void DrawVolcano(World w, Rng rng, Noise shape, int cx, int cy)
    {
        float wind = (float)(rng.Double() * Math.PI * 2);
        float ox = rng.Float() * 40f, oy = rng.Float() * 40f;
        const int R = 36;

        // Lobed outline + downwind ash fan.
        for (int y = Math.Max(0, cy - R); y <= Math.Min(H - 1, cy + R); y++)
            for (int x = Math.Max(0, cx - R); x <= Math.Min(W - 1, cx + R); x++)
            {
                int i = World.Idx(x, y);
                if ((w.Flags[i] & 1) != 0) continue;
                float dx = x - cx, dy = y - cy;
                float d = MathF.Sqrt(dx * dx + dy * dy);
                if (d > R) continue;
                float th = MathF.Atan2(dy, dx);
                float lobes = shape.At(MathF.Cos(th) * 2.3f + ox, MathF.Sin(th) * 2.3f + oy);
                float detail = shape.At(MathF.Cos(th) * 5.1f + ox + 9f, MathF.Sin(th) * 5.1f + oy);
                float fan = 1f + 0.55f * MathF.Max(0f, MathF.Cos(th - wind));
                float rAsh = 17f * (1f + 0.40f * lobes + 0.18f * detail) * fan;
                float rRock = 7.2f * (1f + 0.55f * detail);
                float rScorch = rAsh + 3.5f + 2.5f * detail;
                if (d < 2.6f) { w.Terrain[i] = T.Lava; w.Flags[i] |= 1; }
                else if (d < rRock) w.Terrain[i] = T.LavaRock;
                else if (d < rAsh) w.Terrain[i] = T.Ash;
                else if (d < rScorch) w.Terrain[i] = T.Scorched;
            }

        // Radiating flow fingers: old lava following the drainage, a few
        // still glowing at the tip. This is the starfish.
        int rays = 5 + rng.Next(4);
        for (int rr = 0; rr < rays; rr++)
        {
            float th = rr * MathF.Tau / rays + (rng.Float() - 0.5f) * 0.6f;
            int len = 13 + rng.Next(15);
            bool live = rng.Chance(0.45f);
            float fx = cx, fy = cy;
            for (int st = 0; st < len; st++)
            {
                th += (rng.Float() - 0.5f) * 0.24f;
                fx += MathF.Cos(th); fy += MathF.Sin(th);
                int px = (int)fx, py = (int)fy;
                int wdt = st < len / 2 ? 1 : 0;
                for (int by = -wdt; by <= wdt; by++)
                    for (int bx = -wdt; bx <= wdt; bx++)
                    {
                        int qx = px + bx, qy = py + by;
                        if (!World.In(qx, qy)) continue;
                        int qi = World.Idx(qx, qy);
                        if ((w.Flags[qi] & 1) != 0) continue;
                        if (live && st > len * 0.62f && bx == 0 && by == 0)
                        { w.Terrain[qi] = T.Lava; w.Flags[qi] |= 1; }
                        else w.Terrain[qi] = T.LavaRock;
                    }
            }
        }

        // Fumaroles, embers, something living in the heat.
        Sprinkle(w, rng, cx, cy, 8, F.Steam, 5);
        Sprinkle(w, rng, cx, cy, 14, F.Embers, 6);
        Sprinkle(w, rng, cx, cy, 6, F.Elemental, 1 + rng.Next(2));
        Sprinkle(w, rng, cx, cy, 16, F.Bones, 3);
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
        return !w.IsWater(x, y) && t != T.Mountain && t != T.Snow && t != T.Alpine && t != T.Lava
            && t != T.Ash && t != T.LavaRock && t != T.Scorched;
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
