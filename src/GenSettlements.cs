namespace WorldGen;

/// Stage 5a: settlements. Cities, towns, villages, fishing villages — drawn
/// tile-by-tile with walls, doors, furniture and inhabitants, because a town
/// that is just a label is exactly the boring we're avoiding.
public static partial class Gen
{
    public sealed record Settlement(string Kind, string Name, int X, int Y, List<(int x, int y)> Gates);
    public static readonly List<Settlement> Settlements = new();

    public static void PlaceSettlements(World w, Rng rng)
    {
        Settlements.Clear();
        ResetCityLandmarkPool(rng.Fork());
        var sites = ScoreSites(w);

        PlaceOfKind(w, rng, sites, "city", 4, 300, 26);
        PlaceOfKind(w, rng, sites, "town", 8, 150, 17);
        PlaceOfKind(w, rng, sites, "village", 14, 90, 11);
        PlaceFishingVillages(w, rng, 6);
    }

    /// Suitability: flat, dry land near fresh water scores best. Scored on an
    /// 8x downsample, fine-placed later.
    private static List<(int x, int y, float score)> ScoreSites(World w)
    {
        var sites = new List<(int, int, float)>();
        const int S = 8;
        for (int gy = 2; gy < H / S - 2; gy++)
            for (int gx = 2; gx < W / S - 2; gx++)
            {
                int cx = gx * S + S / 2, cy = gy * S + S / 2;
                int land = 0, water = 0, river = 0;
                float hMin = float.MaxValue, hMax = float.MinValue;
                for (int dy = -8; dy <= 8; dy += 2)
                    for (int dx = -8; dx <= 8; dx += 2)
                    {
                        int x = cx + dx, y = cy + dy;
                        if (!World.In(x, y)) continue;
                        if (w.IsWater(x, y)) { water++; if (w.IsRiver(x, y)) river++; }
                        else if (IsPlainLand(w, x, y)) land++;
                        float h = w.Height[World.Idx(x, y)];
                        hMin = Math.Min(hMin, h); hMax = Math.Max(hMax, h);
                    }
                if (land < 55) continue;
                float flat = 1f - Math.Clamp((hMax - hMin) * 8f, 0f, 1f);
                float t = w.Temp[World.Idx(cx, cy)];
                float temperate = 1f - MathF.Abs(t - 0.5f) * 1.6f;
                float score = flat * 2f + temperate + (river > 0 ? 1.2f : 0f) + (water > 0 ? 0.5f : 0f);
                if (score > 1.8f) sites.Add((cx, cy, score));
            }
        sites.Sort((a, b) => b.Item3.CompareTo(a.Item3));
        return sites;
    }

    private static void PlaceOfKind(World w, Rng rng, List<(int x, int y, float score)> sites, string kind, int count, int minDist, int reserve)
    {
        int placed = 0;
        foreach (var (x, y, _) in sites)
        {
            if (placed >= count) break;
            if (w.IsReserved(x, y) || !FitsRegion(x, y, reserve)) continue;
            bool clear = true;
            foreach (var s in Settlements)
                if (Math.Abs(s.X - x) + Math.Abs(s.Y - y) < minDist) { clear = false; break; }
            if (!clear) continue;

            string name = Names.Town(rng);
            var gates = new List<(int, int)>();
            switch (kind)
            {
                case "city": DrawCity(w, rng, x, y, gates, name); break;
                case "town": DrawTown(w, rng, x, y, gates); break;
                default: DrawVillage(w, rng, x, y, gates); break;
            }
            w.Reserve(x, y, reserve + 6);
            Settlements.Add(new Settlement(kind, name, x, y, gates));
            w.AddPoi(kind, name, x, y, kind switch
            {
                "city" => "A walled city. Smoke from a hundred chimneys.",
                "town" => "A market town astride the road.",
                _ => "A farming village.",
            });
            placed++;
        }
    }

    // ---------------------------------------------------------------- tools

    /// Fill a rect of floor, raise walls, cut a door, mark structure flags.
    private static void Building(World w, Rng rng, int x0, int y0, int bw, int bh, ushort wall, byte floor, int doorSide, Action<int, int> furnish = null)
    {
        for (int y = y0; y < y0 + bh; y++)
            for (int x = x0; x < x0 + bw; x++)
            {
                if (!World.In(x, y)) return;
                bool edge = x == x0 || y == y0 || x == x0 + bw - 1 || y == y0 + bh - 1;
                w.SetTer(x, y, floor);
                w.SetFeat(x, y, edge ? wall : F.None);
                w.Flag(x, y, 4);
                w.Unflag(x, y, 1);
            }
        int dx = doorSide switch { 0 => x0 + bw / 2, 1 => x0 + bw - 1, 2 => x0 + bw / 2, _ => x0 };
        int dy = doorSide switch { 0 => y0, 1 => y0 + bh / 2, 2 => y0 + bh - 1, _ => y0 + bh / 2 };
        w.SetFeat(dx, dy, F.Door);
        furnish?.Invoke(x0, y0);
    }

    private static void PutIfEmpty(World w, int x, int y, ushort f)
    {
        if (World.In(x, y) && w.Feat(x, y) == F.None && !w.IsWater(x, y)) w.SetFeat(x, y, f);
    }

    private static void ScatterIn(World w, Rng rng, int x0, int y0, int bw, int bh, ushort f, int n)
    {
        for (int k = 0; k < n * 3 && n > 0; k++)
        {
            int x = x0 + 1 + rng.Next(Math.Max(1, bw - 2)), y = y0 + 1 + rng.Next(Math.Max(1, bh - 2));
            if (World.In(x, y) && w.Feat(x, y) == F.None) { w.SetFeat(x, y, f); n--; }
        }
    }

    private static void House(World w, Rng rng, int x, int y, int bw, int bh, int doorSide, bool stone = false)
    {
        Building(w, rng, x, y, bw, bh, stone ? F.WallStone : F.WallWood, stone ? T.FloorStone : T.FloorWood, doorSide);
        ScatterIn(w, rng, x, y, bw, bh, F.Bed, 1 + rng.Next(2));
        ScatterIn(w, rng, x, y, bw, bh, F.Table, 1);
        ScatterIn(w, rng, x, y, bw, bh, F.Chair, rng.Next(2));
        if (rng.Chance(0.4f)) ScatterIn(w, rng, x, y, bw, bh, F.Barrel, 1);
    }

    // ---------------------------------------------------------------- city

    private static void DrawCity(World w, Rng rng, int cx, int cy, List<(int, int)> gates, string name)
    {
        int rw = 23 + rng.Next(5), rh = 23 + rng.Next(5);
        int x0 = cx - rw, y0 = cy - rh, x1 = cx + rw, y1 = cy + rh;

        // Clear the footprint to courtyard, remember what was water.
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                if (!World.In(x, y)) continue;
                if (w.IsWater(x, y)) continue; // wall will route around; keep rivers
                w.SetTer(x, y, T.Courtyard);
                w.SetFeat(x, y, F.None);
                w.Flag(x, y, 4);
            }

        // Walls with corner towers.
        for (int x = x0; x <= x1; x++) { PutWall(w, x, y0); PutWall(w, x, y1); }
        for (int y = y0; y <= y1; y++) { PutWall(w, x0, y); PutWall(w, x1, y); }
        foreach (var (tx, ty) in new[] { (x0, y0), (x1 - 2, y0), (x0, y1 - 2), (x1 - 2, y1 - 2) })
            for (int y = ty; y < ty + 3; y++)
                for (int x = tx; x < tx + 3; x++)
                    PutWall(w, x, y);

        // Gates mid-edge; roads will aim here.
        var gatePts = new[] { (cx, y0), (cx, y1), (x0, cy), (x1, cy) };
        foreach (var (gx, gy) in gatePts)
        {
            if (!World.In(gx, gy)) continue;
            w.SetFeat(gx, gy, F.Gate);
            w.SetTer(gx, gy, T.StoneRoad);
            gates.Add((gx, gy));
        }

        // Main cross streets.
        for (int x = x0 + 1; x < x1; x++) { Street(w, x, cy); Street(w, x, cy + 1); }
        for (int y = y0 + 1; y < y1; y++) { Street(w, cx, y); Street(w, cx + 1, y); }

        // The keep, off-center.
        int kx = cx + (rng.Chance(0.5f) ? -rw / 2 : rw / 2) - 5, ky = cy - rh / 2 - 2;
        Building(w, rng, kx, ky, 11, 9, F.WallStone, T.FloorStone, 2);
        w.SetFeat(kx + 5, ky + 2, F.Throne);
        PutIfEmpty(w, kx + 4, ky + 3, F.Noble);
        PutIfEmpty(w, kx + 7, ky + 5, F.Guard);
        PutIfEmpty(w, kx + 3, ky + 6, F.Guard);
        ScatterIn(w, rng, kx, ky, 11, 9, F.Banner, 2);

        // Market square near center.
        int mx = cx + 2, my = cy + 2;
        for (int k = 0; k < 6; k++)
        {
            int sx = mx + rng.Next(8), sy = my + rng.Next(6);
            PutIfEmpty(w, sx, sy, F.Stall);
        }
        PutIfEmpty(w, mx + 3, my + 3, F.Fountain);

        // Temple & smithy.
        Building(w, rng, cx - rw / 2 - 4, cy + rh / 2 - 3, 7, 7, F.WallStone, T.FloorStone, 0, (bx, by) =>
        {
            w.SetFeat(bx + 3, by + 4, F.Altar);
            PutIfEmpty(w, bx + 2, by + 3, F.Priest);
            PutIfEmpty(w, bx + 4, by + 2, F.Brazier);
        });
        Building(w, rng, cx + rw / 2, cy + rh / 2 - 2, 6, 5, F.WallWood, T.FloorStone, 3, (bx, by) =>
        {
            w.SetFeat(bx + 2, by + 2, F.Anvil);
            w.SetFeat(bx + 4, by + 2, F.Forge);
        });

        // The city's one-of-a-kind building goes in while the ground is open.
        TryCityLandmark(w, rng, name, x0, y0, x1, y1);

        // Row housing along the streets.
        int tries = 170, houses = 0;
        while (tries-- > 0 && houses < 24)
        {
            int bw = 4 + rng.Next(4), bh = 4 + rng.Next(3);
            int bx = x0 + 2 + rng.Next(rw * 2 - bw - 3), by = y0 + 2 + rng.Next(rh * 2 - bh - 3);
            if (!AreaIsCourtyard(w, bx - 1, by - 1, bw + 2, bh + 2)) continue;
            House(w, rng, bx, by, bw, bh, rng.Next(4), rng.Chance(0.5f));
            houses++;
        }

        // Courtyard clutter so open ground reads lived-in.
        for (int k = 0; k < 22; k++)
        {
            int ox = x0 + 2 + rng.Next(rw * 2 - 3), oy = y0 + 2 + rng.Next(rh * 2 - 3);
            if (w.Ter(ox, oy) != T.Courtyard || w.Feat(ox, oy) != F.None) continue;
            w.SetFeat(ox, oy, rng.Next(6) switch { 0 => F.Barrel, 1 => F.Crate, 2 => F.Cart, 3 => F.Horse, 4 => F.Statue, _ => F.Chicken });
        }
        // A well, citizens, guards at gates.
        PutIfEmpty(w, cx - 3, cy - 3, F.Well);
        for (int k = 0; k < 12; k++)
            PutIfEmpty(w, x0 + 2 + rng.Next(rw * 2 - 3), y0 + 2 + rng.Next(rh * 2 - 3), rng.Chance(0.25f) ? F.Guard : F.Villager);
        foreach (var (gx, gy) in gates)
        {
            PutIfEmpty(w, gx + (gy == y0 || gy == y1 ? 1 : 0), gy + (gx == x0 || gx == x1 ? 1 : 0), F.Guard);
        }

        Farms(w, rng, cx, cy, Math.Max(rw, rh) + 4, 4);
    }

    private static void PutWall(World w, int x, int y)
    {
        if (!World.In(x, y) || w.IsWater(x, y)) return;
        w.SetFeat(x, y, F.WallStone);
        w.SetTer(x, y, T.FloorStone);
        w.Flag(x, y, 4);
    }

    private static void Street(World w, int x, int y)
    {
        if (!World.In(x, y) || w.Feat(x, y) != F.None) return;
        if (w.IsWater(x, y))
        {
            if (!w.IsRiver(x, y)) return;
            w.SetTer(x, y, T.BridgeStone);  // city streets bridge their river
            w.Unflag(x, y, 1);
        }
        else w.SetTer(x, y, T.StoneRoad);
        w.Flag(x, y, 2);
    }

    private static bool AreaIsCourtyard(World w, int x0, int y0, int bw, int bh)
    {
        for (int y = y0; y < y0 + bh; y++)
            for (int x = x0; x < x0 + bw; x++)
            {
                if (!World.In(x, y)) return false;
                if (w.Ter(x, y) != T.Courtyard || w.Feat(x, y) != F.None) return false;
            }
        return true;
    }

    // ---------------------------------------------------------------- town

    private static void DrawTown(World w, Rng rng, int cx, int cy, List<(int, int)> gates)
    {
        int r = 13 + rng.Next(3);
        for (int y = cy - r; y <= cy + r; y++)
            for (int x = cx - r; x <= cx + r; x++)
            {
                if (!World.In(x, y) || w.IsWater(x, y)) continue;
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) > r * r) continue;
                w.SetTer(x, y, T.Courtyard);
                w.SetFeat(x, y, F.None);
                w.Flag(x, y, 4);
            }
        gates.Add((cx - r, cy)); gates.Add((cx + r, cy)); gates.Add((cx, cy - r)); gates.Add((cx, cy + r));

        for (int x = cx - r; x <= cx + r; x++) Street(w, x, cy);
        for (int y = cy - r; y <= cy + r; y++) Street(w, cx, y);

        // Tavern with beds & tables; the heart of any town.
        Building(w, rng, cx + 2, cy + 2, 8, 6, F.WallWood, T.FloorWood, 0, (bx, by) =>
        {
            ScatterIn(w, rng, bx, by, 8, 6, F.Table, 3);
            ScatterIn(w, rng, bx, by, 8, 6, F.Chair, 3);
            ScatterIn(w, rng, bx, by, 8, 6, F.Bed, 2);
            ScatterIn(w, rng, bx, by, 8, 6, F.Barrel, 2);
            PutIfEmpty(w, bx + 3, by + 2, F.Villager);
        });
        // Smithy
        Building(w, rng, cx - 8, cy + 2, 5, 5, F.WallWood, T.FloorStone, 0, (bx, by) =>
        {
            w.SetFeat(bx + 2, by + 2, F.Anvil);
            w.SetFeat(bx + 3, by + 3, F.Forge);
        });

        int tries = 50, houses = 0;
        while (tries-- > 0 && houses < 8)
        {
            int bw = 4 + rng.Next(3), bh = 4 + rng.Next(3);
            int bx = cx - r + 2 + rng.Next(2 * r - bw - 3), by = cy - r + 2 + rng.Next(2 * r - bh - 3);
            if (!AreaIsCourtyard(w, bx - 1, by - 1, bw + 2, bh + 2)) continue;
            House(w, rng, bx, by, bw, bh, rng.Next(4));
            houses++;
        }

        PutIfEmpty(w, cx - 2, cy - 2, F.Well);
        for (int k = 0; k < 7; k++)
            PutIfEmpty(w, cx - r + 2 + rng.Next(2 * r - 3), cy - r + 2 + rng.Next(2 * r - 3), rng.Chance(0.15f) ? F.Guard : F.Villager);

        Farms(w, rng, cx, cy, r + 3, 3);
    }

    // ---------------------------------------------------------------- village

    private static void DrawVillage(World w, Rng rng, int cx, int cy, List<(int, int)> gates)
    {
        gates.Add((cx, cy));
        int huts = 5 + rng.Next(4);
        for (int k = 0; k < huts; k++)
        {
            double ang = rng.Double() * Math.PI * 2;
            int d = 5 + rng.Next(5);
            int bx = cx + (int)(Math.Cos(ang) * d) - 2, by = cy + (int)(Math.Sin(ang) * d) - 2;
            if (!World.In(bx, by) || w.IsWater(bx + 2, by + 2)) continue;
            House(w, rng, bx, by, 4 + rng.Next(2), 4 + rng.Next(2), rng.Next(4));
        }
        PutIfEmpty(w, cx, cy, F.Well);
        for (int k = 0; k < 4; k++)
            PutIfEmpty(w, cx - 6 + rng.Next(13), cy - 6 + rng.Next(13), F.Villager);
        if (rng.Chance(0.5f)) PutIfEmpty(w, cx + 2, cy - 1, F.Chicken);
        Farms(w, rng, cx, cy, 11, 2 + rng.Next(2));
    }

    /// Fields and pasture ringing a settlement — the worked land that makes
    /// it look lived-in from a distance.
    private static void Farms(World w, Rng rng, int cx, int cy, int dist, int count)
    {
        for (int f = 0; f < count; f++)
        {
            double ang = rng.Double() * Math.PI * 2;
            int fx = cx + (int)(Math.Cos(ang) * (dist + 4 + rng.Next(8)));
            int fy = cy + (int)(Math.Sin(ang) * (dist + 4 + rng.Next(8)));
            int fw = 6 + rng.Next(6), fh = 5 + rng.Next(4);
            bool pasture = rng.Chance(0.35f);
            for (int y = fy; y < fy + fh; y++)
                for (int x = fx; x < fx + fw; x++)
                {
                    if (!World.In(x, y) || w.IsWater(x, y) || w.IsStructure(x, y)) continue;
                    if (!IsPlainLand(w, x, y)) continue;
                    w.SetTer(x, y, pasture ? T.Pasture : T.Farmland);
                    w.SetFeat(x, y, F.None);
                    bool edge = x == fx || y == fy || x == fx + fw - 1 || y == fy + fh - 1;
                    if (pasture && edge && rng.Chance(0.8f)) w.SetFeat(x, y, F.Fence);
                    else if (!pasture && (x - fx) % 2 == 1 && !edge) w.SetFeat(x, y, F.Crops);
                }
            if (pasture)
            {
                ushort beast = rng.Chance(0.5f) ? F.Sheep : F.Cow;
                for (int k = 0; k < 2 + rng.Next(3); k++)
                    PutIfEmpty(w, fx + 1 + rng.Next(Math.Max(1, fw - 2)), fy + 1 + rng.Next(Math.Max(1, fh - 2)), beast);
            }
            else if (rng.Chance(0.5f))
                PutIfEmpty(w, fx + rng.Next(fw), fy + rng.Next(fh), F.Villager);
        }
    }

    // ---------------------------------------------------------------- coast

    private static void PlaceFishingVillages(World w, Rng rng, int count)
    {
        for (int k = 0; k < count; k++)
        {
            var (cx, cy) = FindSpot(w, rng, 6000, (x, y) =>
            {
                if (!IsPlainLand(w, x, y) || w.IsReserved(x, y) || !FitsRegion(x, y, 9)) return false;
                if (w.Temp[World.Idx(x, y)] < 0.2f) return false;
                int sea = 0;
                for (int dy = -4; dy <= 4; dy++)
                    for (int dx = -4; dx <= 4; dx++)
                        if (World.In(x + dx, y + dy) && (w.Ter(x + dx, y + dy) == T.Shallows || w.Ter(x + dx, y + dy) == T.Ocean)) sea++;
                return sea > 12;
            });
            if (cx < 0) continue;

            string name = Names.Town(rng);
            for (int h = 0; h < 3 + rng.Next(3); h++)
            {
                int bx = cx - 6 + rng.Next(10), by = cy - 6 + rng.Next(10);
                if (!World.In(bx + 4, by + 4) || w.IsWater(bx + 2, by + 2)) continue;
                House(w, rng, bx, by, 4, 4, rng.Next(4));
            }
            // A dock running out into the water.
            var (dirx, diry) = SeaDirection(w, cx, cy);
            for (int d = 1; d <= 7; d++)
            {
                int x = cx + dirx * d, y = cy + diry * d;
                if (!World.In(x, y)) break;
                w.SetTer(x, y, T.BridgeWood);
                w.Unflag(x, y, 1);
                w.Flag(x, y, 4);
                if (d == 7) w.SetFeat(x, y, F.Dock);
            }
            PutIfEmpty(w, cx + dirx * 8, cy + diry * 8, F.Boat);
            PutIfEmpty(w, cx + dirx * 3 + diry, cy + diry * 3 + dirx, F.Fisher);
            PutIfEmpty(w, cx - dirx, cy - diry, F.Villager);
            if (rng.Chance(0.6f)) PutIfEmpty(w, cx + dirx * 10 + 1, cy + diry * 10, F.Ship);

            w.Reserve(cx, cy, 12);
            Settlements.Add(new Settlement("village", name, cx, cy, new List<(int, int)> { (cx, cy) }));
            w.AddPoi("fishing village", name, cx, cy, "Nets drying on racks; the smell of tar and fish.");
        }
    }

    private static (int, int) SeaDirection(World w, int x, int y)
    {
        var dirs = new[] { (1, 0), (-1, 0), (0, 1), (0, -1) };
        foreach (var (dx, dy) in dirs)
            for (int d = 1; d <= 6; d++)
            {
                int nx = x + dx * d, ny = y + dy * d;
                if (World.In(nx, ny) && (w.Ter(nx, ny) == T.Shallows || w.Ter(nx, ny) == T.Ocean)) return (dx, dy);
            }
        return (1, 0);
    }
}
