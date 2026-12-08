namespace WorldGen;

/// Unique landmarks: a pool of one-off set pieces, 3-5 drawn per world so no
/// two worlds share the same silhouette. Each is a destination, not a label —
/// something you'd walk a day out of your way to stand in front of.
public static partial class Gen
{
    private delegate bool LandmarkDrawer(World w, Rng rng);

    public static void Landmarks(World w, Rng rng)
    {
        var pool = new (string name, LandmarkDrawer draw)[]
        {
            ("colossus", Colossus),
            ("rift", GreatRift),
            ("sunken city", SunkenCity),
            ("world tree", WorldTree),
            ("crater lake", CraterLake),
            ("leviathan graveyard", LeviathanGraveyard),
            ("giants' ring", GiantsRing),
            ("obsidian spire", ObsidianSpire),
            ("hedge maze", HedgeMaze),
        };
        // shuffle, then walk the pool until 3-5 have landed
        for (int i = pool.Length - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (pool[i], pool[j]) = (pool[j], pool[i]);
        }
        int want = 3 + rng.Next(3), placed = 0;
        foreach (var (name, draw) in pool)
        {
            if (placed >= want) break;
            if (draw(w, rng.Fork())) placed++;
        }
        Console.WriteLine($"[gen]   landmarks placed: {placed}");
    }

    /// Scan for a spot satisfying `ok`, keeping distance from other landmarks
    /// via the reserve flags they all set.
    private static (int x, int y) LandmarkSpot(World w, Rng rng, Func<int, int, bool> ok, int fit = 0, int tries = 5000)
    {
        for (int k = 0; k < tries; k++)
        {
            int x = rng.Range(60, W - 60), y = rng.Range(60, H - 60);
            if (fit > 0 && !FitsRegion(x, y, fit)) continue;
            if (!w.IsReserved(x, y) && ok(x, y)) return (x, y);
        }
        return (-1, -1);
    }

    /// A fallen god-statue: head, torso and legs in separate pieces along a
    /// diagonal, moss-grown, with a camp of awestruck pilgrims at its feet.
    private static bool Colossus(World w, Rng rng)
    {
        var (cx, cy) = LandmarkSpot(w, rng, (x, y) => LandClear(w, x, y, 14) && !w.IsWater(x, y), fit: 20);
        if (cx < 0) return false;
        int dx = rng.Chance(0.5f) ? 1 : -1;
        // three pieces: legs (12 long), torso (10x6), head (5x5), slightly offset
        void Slab(int x0, int y0, int bw, int bh)
        {
            for (int y = y0; y < y0 + bh; y++)
                for (int x = x0; x < x0 + bw; x++)
                {
                    if (!World.In(x, y) || w.IsWater(x, y)) continue;
                    w.SetTer(x, y, T.FloorStone);
                    bool edge = x == x0 || y == y0 || x == x0 + bw - 1 || y == y0 + bh - 1;
                    ulong h = Rng.Hash((ulong)x, (ulong)y);
                    w.SetFeat(x, y, edge && (h & 7) < 6 ? F.AncientWall : (h & 15) < 3 ? F.Rubble : F.None);
                    w.Flag(x, y, 4);
                }
        }
        Slab(cx - dx * 14 - 2, cy + 6, 13, 4);          // legs
        Slab(cx - dx * 2 - 5, cy - 2, 11, 6);           // torso
        Slab(cx + dx * 8, cy - 6, 5, 5);                // head
        PutIfEmpty(w, cx + dx * 10, cy - 4, F.Treasure); // the hollow skull
        PutIfEmpty(w, cx + dx * 9, cy - 3, F.Skeleton);
        Sprinkle(w, rng, cx, cy, 10, F.Fern, 8);
        Sprinkle(w, rng, cx, cy, 10, F.Shrub, 6);
        // one upraised hand, apart from the rest
        int hx = cx - dx * 6, hy = cy + 14;
        for (int k = 0; k < 4; k++) PutIfEmpty(w, hx + k * dx, hy - k, F.AncientWall);
        // pilgrims
        PutIfEmpty(w, cx, cy + 10, F.Tent); PutIfEmpty(w, cx + 1, cy + 10, F.Priest);
        PutIfEmpty(w, cx - 1, cy + 11, F.Campfire);
        w.Reserve(cx, cy, 20);
        w.AddPoi("landmark", "The Fallen Colossus", cx, cy,
            "A statue the size of a hill, face-down for a thousand years. Pilgrims camp at the sole of its foot.");
        w.AddPoi("landmark detail", "The Colossus's Hand", hx, hy, "Four fingers of cyclopean stone, reaching out of the turf.");
        return true;
    }

    /// A chasm snaking across the land, crossed by one rope bridge.
    private static bool GreatRift(World w, Rng rng)
    {
        var (cx, cy) = LandmarkSpot(w, rng, (x, y) =>
        {
            byte t = w.Ter(x, y);
            return !w.IsWater(x, y) && t != T.Mountain && t != T.Alpine && LandClear(w, x, y, 8);
        });
        if (cx < 0) return false;
        double ang = rng.Double() * Math.PI;
        int len = 150 + rng.Next(80);
        var spine = new List<(int x, int y)>();
        double a = ang;
        float fx = cx, fy = cy;
        for (int i = -len / 2; i <= len / 2; i++)
        {
            a += (rng.Double() - 0.5) * 0.14;
            fx = cx + (float)(Math.Cos(a) * i); fy = cy + (float)(Math.Sin(a) * i);
            int x = (int)fx, y = (int)fy;
            if (!World.In(x, y) || w.IsWater(x, y) || w.IsReserved(x, y)) continue;
            spine.Add((x, y));
        }
        if (spine.Count < 80) return false;
        int bi = spine.Count / 2 + rng.Range(-10, 11);
        foreach (var (idx, (x, y)) in spine.Select((p, i) => (i, p)))
        {
            int wdt = 2 + (int)(2.5f * MathF.Sin(idx / (float)spine.Count * MathF.PI));
            for (int dy = -wdt - 1; dy <= wdt + 1; dy++)
                for (int dx2 = -wdt - 1; dx2 <= wdt + 1; dx2++)
                {
                    int xx = x + dx2, yy = y + dy;
                    if (!World.In(xx, yy) || w.IsWater(xx, yy) || w.IsStructure(xx, yy)) continue;
                    int d2 = dx2 * dx2 + dy * dy;
                    if (d2 <= wdt * wdt) { w.SetTer(xx, yy, T.CaveFloor); w.SetFeat(xx, yy, F.None); }
                    else if (d2 <= (wdt + 1) * (wdt + 1) && w.Ter(xx, yy) != T.CaveFloor)
                    { w.SetTer(xx, yy, T.Scree); if ((Rng.Hash((ulong)xx, (ulong)yy) & 7) == 0) w.SetFeat(xx, yy, F.Boulder); }
                }
            if (idx == bi) // the one crossing
            {
                for (int dy = -wdt - 1; dy <= wdt + 1; dy++)
                    if (World.In(x, y + dy)) { w.SetTer(x, y + dy, T.BridgeWood); w.SetFeat(x, y + dy, F.None); w.Flag(x, y + dy, 2); }
                w.AddPoi("landmark detail", "The Rift Bridge", x, y, "A rope-and-plank crossing. It moves more than you'd like.");
            }
        }
        var mid = spine[spine.Count / 2];
        Sprinkle(w, rng, mid.x, mid.y, 6, F.Harpy, 3);
        Sprinkle(w, rng, spine[spine.Count / 4].x, spine[spine.Count / 4].y, 4, F.Bat, 3);
        w.Reserve(mid.x, mid.y, 10);
        w.AddPoi("landmark", $"The {Names.Adjective(rng)} Rift", mid.x, mid.y,
            "A crack in the world, too deep to see bottom. Harpies ride the updraft.");
        return true;
    }

    /// A drowned city in the shallows: a street grid of broken walls and
    /// columns under clear water.
    private static bool SunkenCity(World w, Rng rng)
    {
        var (cx, cy) = LandmarkSpot(w, rng, (x, y) =>
        {
            if (w.Ter(x, y) != T.Shallows || w.IsReserved(x, y)) return false;
            int sh = 0;
            for (int dy = -12; dy <= 12; dy += 4)
                for (int dx = -12; dx <= 12; dx += 4)
                    if (World.In(x + dx, y + dy) && w.Ter(x + dx, y + dy) == T.Shallows) sh++;
            return sh >= 40;
        }, fit: 16);
        if (cx < 0) return false;
        for (int y = cy - 15; y <= cy + 15; y++)
            for (int x = cx - 15; x <= cx + 15; x++)
            {
                if (!World.In(x, y) || w.Ter(x, y) != T.Shallows) continue;
                int dx = x - cx, dy = y - cy;
                if (dx * dx + dy * dy > 225) continue;
                bool street = (dx % 6 == 0) || (dy % 6 == 0);
                ulong h = Rng.Hash((ulong)x * 31, (ulong)y * 17);
                if (!street && (h & 7) < 3) w.SetFeat(x, y, (h & 31) < 4 ? F.Column : F.WallRuin);
                else if (street && (h & 63) == 0) w.SetFeat(x, y, F.Statue);
            }
        PutIfEmpty(w, cx, cy, F.Serpent);
        Sprinkle(w, rng, cx, cy, 12, F.Fish, 4);
        for (int k = 0; k < 3; k++)
        {
            int x = cx + rng.Range(-10, 11), y = cy + rng.Range(-10, 11);
            if (World.In(x, y) && w.Feat(x, y) == F.None) w.SetFeat(x, y, F.Treasure);
        }
        w.Reserve(cx, cy, 18);
        w.AddPoi("landmark", $"Sunken {Names.Elvish(rng)}", cx, cy,
            "Streets and columns under glass-clear water. Gulls perch on the drowned statues.");
        return true;
    }

    /// One impossible tree, its trunk wider than a keep, a grove-court of
    /// roots around it.
    private static bool WorldTree(World w, Rng rng)
    {
        var (cx, cy) = LandmarkSpot(w, rng, (x, y) =>
        {
            byte t = w.Ter(x, y);
            return (t == T.Forest || t == T.DenseForest || t == T.Grass || t == T.Meadow) && LandClear(w, x, y, 13);
        }, fit: 14);
        if (cx < 0) return false;
        for (int y = cy - 12; y <= cy + 12; y++)
            for (int x = cx - 12; x <= cx + 12; x++)
            {
                if (!World.In(x, y)) continue;
                int d2 = (x - cx) * (x - cx) + (y - cy) * (y - cy);
                if (d2 > 144) continue;
                w.Flag(x, y, 4);
                if (d2 <= 9) { w.SetTer(x, y, T.FloorWood); w.SetFeat(x, y, F.Oak); } // the trunk
                else if (d2 <= 25 && (Rng.Hash((ulong)x, (ulong)y) & 3) < 2) { w.SetTer(x, y, T.Forest); w.SetFeat(x, y, F.Oak); } // root-buttresses
                else if (d2 <= 144) { w.SetTer(x, y, T.Forest); if ((Rng.Hash((ulong)x * 7, (ulong)y) & 15) < 3) w.SetFeat(x, y, F.Fern); }
            }
        Ring(w, rng, cx, cy, 8.5f, F.Mushroom, 18, 0.3f);
        PutIfEmpty(w, cx + 5, cy + 5, F.Druid); PutIfEmpty(w, cx - 5, cy + 4, F.Druid);
        PutIfEmpty(w, cx + 4, cy - 6, F.Deer); PutIfEmpty(w, cx - 6, cy - 4, F.Unicorn);
        PutIfEmpty(w, cx, cy + 7, F.Altar);
        w.Reserve(cx, cy, 16);
        w.AddPoi("landmark", $"The {Names.Adjective(rng)} Tree", cx, cy,
            "A tree like a tower, older than every name for it. The grove beneath never sees weather.");
        return true;
    }

    /// A ring of peaks around a perfectly round lake with a stone-crowned
    /// island at its eye.
    private static bool CraterLake(World w, Rng rng)
    {
        var (cx, cy) = LandmarkSpot(w, rng, (x, y) => LandClear(w, x, y, 20), fit: 22);
        if (cx < 0) return false;
        const int R = 16;
        for (int y = cy - R - 3; y <= cy + R + 3; y++)
            for (int x = cx - R - 3; x <= cx + R + 3; x++)
            {
                if (!World.In(x, y)) continue;
                float d = MathF.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                float rim = R + ((Rng.Hash((ulong)x, (ulong)y) & 3) - 1.5f) * 0.8f;
                w.Flag(x, y, 4);
                if (d <= 3.4f) { w.SetTer(x, y, T.Meadow); w.SetFeat(x, y, F.None); }            // the island
                else if (d <= rim - 3) { w.SetTer(x, y, T.Lake); w.SetFeat(x, y, F.None); w.Flag(x, y, 1); }
                else if (d <= rim) { w.SetTer(x, y, T.GravelShore); w.SetFeat(x, y, F.None); w.Unflag(x, y, 1); }
                else if (d <= rim + 3) { w.SetTer(x, y, T.Mountain); if ((Rng.Hash((ulong)y, (ulong)x) & 15) == 0) w.SetFeat(x, y, F.Boulder); w.Unflag(x, y, 1); }
            }
        Ring(w, rng, cx, cy, 2.4f, F.StandingStone, 7, 0f);
        w.SetFeat(cx, cy, F.DarkAltar);
        PutIfEmpty(w, cx + 1, cy, F.Wisp); PutIfEmpty(w, cx - 1, cy + 1, F.Wisp);
        w.Reserve(cx, cy, R + 6);
        w.AddPoi("landmark", $"The Eye of {Names.Figure(rng)}", cx, cy,
            "A round lake in a crown of rock. The island's stones predate the crater — somehow.");
        return true;
    }

    /// Whale-road's end: half a dozen leviathan skeletons on one grey strand.
    private static bool LeviathanGraveyard(World w, Rng rng)
    {
        var (cx, cy) = LandmarkSpot(w, rng, (x, y) =>
        {
            byte t = w.Ter(x, y);
            if (t != T.Beach && t != T.GravelShore) return false;
            int beach = 0;
            for (int dy = -10; dy <= 10; dy += 2)
                for (int dx = -10; dx <= 10; dx += 2)
                {
                    byte tt = w.Ter(Math.Clamp(x + dx, 0, W - 1), Math.Clamp(y + dy, 0, H - 1));
                    if (tt == T.Beach || tt == T.GravelShore || tt == T.Shallows) beach++;
                }
            return beach >= 60 && !w.IsReserved(x, y);
        }, fit: 15);
        if (cx < 0) return false;
        for (int k = 0; k < 5; k++)
        {
            int sx = cx + rng.Range(-12, 13), sy = cy + rng.Range(-9, 10);
            double a = rng.Double() * Math.PI;
            int ribs = 5 + rng.Next(3);
            for (int i = -ribs; i <= ribs; i++)
            {
                int x = sx + (int)(Math.Cos(a) * i * 1.3), y = sy + (int)(Math.Sin(a) * i * 1.3);
                if (!World.In(x, y) || w.IsWater(x, y)) continue;
                w.SetFeat(x, y, Math.Abs(i) % 2 == 0 ? F.StoneTree : F.Bones); // ribs & vertebrae
            }
            if (World.In(sx, sy)) w.SetFeat(sx, sy, F.Bones);
        }
        PutIfEmpty(w, cx, cy + 6, F.Tent); PutIfEmpty(w, cx + 1, cy + 6, F.Hunter);
        PutIfEmpty(w, cx - 1, cy + 7, F.Campfire);
        Sprinkle(w, rng, cx, cy, 10, F.Vulture, 3);
        w.Reserve(cx, cy, 15);
        w.AddPoi("landmark", "The Leviathan Strand", cx, cy,
            "Six ribcages big as halls, bleaching in a row. Something keeps beaching them here.");
        return true;
    }

    /// A stone circle at giant scale — monoliths three men high, a ditch you
    /// could lose a cart in, and a dolmen like a roofed house.
    private static bool GiantsRing(World w, Rng rng)
    {
        var (cx, cy) = LandmarkSpot(w, rng, (x, y) =>
        {
            byte t = w.Ter(x, y);
            return (t == T.Grass || t == T.Meadow || t == T.Shrubland || t == T.Savanna || t == T.Tundra) && LandClear(w, x, y, 17);
        }, fit: 20);
        if (cx < 0) return false;
        const float R = 13f;
        for (int k = 0; k < 18; k++)
        {
            double a = Math.PI * 2 * k / 18;
            int x = cx + (int)Math.Round(Math.Cos(a) * R), y = cy + (int)Math.Round(Math.Sin(a) * R);
            if (!World.In(x, y) || w.IsWater(x, y)) continue;
            if (k % 3 == 2 && rng.Chance(0.5f)) { w.SetFeat(x, y, F.Rubble); continue; } // the toppled ones
            w.SetFeat(x, y, F.AncientWall);
            if (World.In(x, y - 1) && rng.Chance(0.4f)) w.SetFeat(x, y - 1, F.StandingStone);
        }
        // ditch ring
        for (int y = cy - 17; y <= cy + 17; y++)
            for (int x = cx - 17; x <= cx + 17; x++)
            {
                if (!World.In(x, y)) continue;
                float d = MathF.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                if (d > 15.2f && d < 16.8f && !w.IsWater(x, y)) { w.SetTer(x, y, T.Shrubland); w.Flag(x, y, 4); }
            }
        // dolmen heart
        for (int dy = -1; dy <= 1; dy++) for (int dx = -2; dx <= 2; dx++) w.SetTer(cx + dx, cy + dy, T.FloorStone);
        w.SetFeat(cx - 2, cy, F.AncientWall); w.SetFeat(cx + 2, cy, F.AncientWall);
        w.SetFeat(cx, cy - 1, F.AncientWall); w.SetFeat(cx, cy, F.Altar);
        Sprinkle(w, rng, cx, cy, 9, F.Wisp, 2);
        if (rng.Chance(0.4f)) Sprinkle(w, rng, cx, cy, 11, F.Sheep, 4); // someone grazes here anyway
        w.Reserve(cx, cy, 20);
        w.AddPoi("landmark", $"The Ring of {Names.Figure(rng)}", cx, cy,
            "Monoliths no crew of men could raise. The grass inside the ring grows in a spiral.");
        return true;
    }

    /// A black glass needle driven through the ground, crystals and heat
    /// around its base.
    private static bool ObsidianSpire(World w, Rng rng)
    {
        var (cx, cy) = LandmarkSpot(w, rng, (x, y) => LandClear(w, x, y, 11) && !w.IsWater(x, y), fit: 13);
        if (cx < 0) return false;
        for (int y = cy - 9; y <= cy + 9; y++)
            for (int x = cx - 9; x <= cx + 9; x++)
            {
                if (!World.In(x, y)) continue;
                int d2 = (x - cx) * (x - cx) + (y - cy) * (y - cy);
                if (d2 > 81) continue;
                w.Flag(x, y, 4);
                if (d2 <= 4) { w.SetTer(x, y, T.LavaRock); w.SetFeat(x, y, F.Obelisk); }
                else if (d2 <= 25) { w.SetTer(x, y, T.LavaRock); if ((Rng.Hash((ulong)x, (ulong)y) & 7) < 2) w.SetFeat(x, y, F.Crystal); }
                else { w.SetTer(x, y, T.Scorched); if ((Rng.Hash((ulong)x, (ulong)y) & 15) == 0) w.SetFeat(x, y, F.BurntTree); }
            }
        PutIfEmpty(w, cx + 3, cy + 3, F.Steam);
        PutIfEmpty(w, cx - 3, cy + 2, F.Cultist); PutIfEmpty(w, cx - 4, cy + 3, F.Cultist);
        PutIfEmpty(w, cx - 3, cy + 4, F.DarkAltar);
        w.Reserve(cx, cy, 13);
        w.AddPoi("landmark", $"The {Names.Adjective(rng)} Needle", cx, cy,
            "A spire of black glass, warm to the touch. It hums when storms pass. It fell, or it landed.");
        return true;
    }

    /// A royal hedge maze that outlived its palace. Something paces the
    /// centre. Classic recursive-backtracker on an odd grid.
    private static bool HedgeMaze(World w, Rng rng)
    {
        var (cx, cy) = LandmarkSpot(w, rng, (x, y) =>
        {
            byte t = w.Ter(x, y);
            return (t == T.Grass || t == T.Meadow || t == T.Forest) && LandClear(w, x, y, 15);
        }, fit: 16);
        if (cx < 0) return false;
        const int MZ = 25; // odd
        var open = new bool[MZ * MZ];
        var stack = new Stack<(int x, int y)>();
        open[(MZ / 2) * MZ + MZ / 2] = true;
        stack.Push((MZ / 2, MZ / 2));
        Span<(int dx, int dy)> dirs = stackalloc[] { (0, -2), (0, 2), (-2, 0), (2, 0) };
        while (stack.Count > 0)
        {
            var (mx, my) = stack.Peek();
            var opts = new List<(int dx, int dy)>();
            foreach (var (dx, dy) in dirs)
            {
                int nx = mx + dx, ny = my + dy;
                if (nx > 0 && ny > 0 && nx < MZ - 1 && ny < MZ - 1 && !open[ny * MZ + nx]) opts.Add((dx, dy));
            }
            if (opts.Count == 0) { stack.Pop(); continue; }
            var d = rng.Pick(opts);
            open[(my + d.dy / 2) * MZ + (mx + d.dx / 2)] = true;
            open[(my + d.dy) * MZ + (mx + d.dx)] = true;
            stack.Push((mx + d.dx, my + d.dy));
        }
        int x0 = cx - MZ / 2, y0 = cy - MZ / 2;
        for (int my = 0; my < MZ; my++)
            for (int mx = 0; mx < MZ; mx++)
            {
                int x = x0 + mx, y = y0 + my;
                if (!World.In(x, y) || w.IsWater(x, y)) continue;
                w.Flag(x, y, 4);
                w.SetTer(x, y, T.Meadow);
                ulong h = Rng.Hash((ulong)x * 3, (ulong)y * 5);
                w.SetFeat(x, y, !open[my * MZ + mx] && (h & 15) < 14 ? F.Hedge : F.None);
            }
        w.SetFeat(x0 + MZ / 2, y0 + MZ - 1, F.None); // the way in
        w.SetFeat(x0 + MZ / 2, y0 + MZ / 2, F.Fountain);
        PutIfEmpty(w, x0 + MZ / 2 + 1, y0 + MZ / 2, F.Treasure);
        PutIfEmpty(w, x0 + MZ / 2 - 1, y0 + MZ / 2, F.Skeleton);
        PutIfEmpty(w, x0 + MZ / 2, y0 + MZ / 2 + 1, F.Basilisk);
        PutIfEmpty(w, x0 + MZ / 2 - 1, y0 + MZ - 2, F.Statue);
        w.Reserve(cx, cy, MZ / 2 + 4);
        w.AddPoi("landmark", $"The Maze of {Names.Figure(rng)}", cx, cy,
            "A living maze, still neatly trimmed. Nobody admits to trimming it.");
        return true;
    }
}
