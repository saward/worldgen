namespace WorldGen;

/// Rivers are worth following: waterfalls where they drop a band, stepping-
/// stone fords, ferry crossings with the ferryman's hut, heron rookeries
/// where the water widens around a dead tree, and the odd boat mid-stream.
public static partial class Gen
{
    public static void RiverLife(World w, Rng rng)
    {
        var river = new List<int>();
        for (int i = 0; i < W * H; i++)
            if ((w.Flags[i] & 16) != 0 && (w.Flags[i] & 1) != 0) river.Add(i);
        if (river.Count < 100) return;

        Waterfalls(w, rng, river);
        Rookeries(w, rng, river);
        Fords(w, rng, river);
        Ferries(w, rng, river);
        // boats mid-stream, pure dressing
        for (int k = 0, placed = 0; k < 4000 && placed < 10; k++)
        {
            int i = river[rng.Next(river.Count)];
            int x = i % W, y = i / W;
            if (w.Feature[i] != F.None || w.IsReserved(x, y)) continue;
            w.SetFeat(x, y, F.Boat); placed++;
        }
    }

    // ------------------------------------------------------------ waterfalls

    private static void Waterfalls(World w, Rng rng, List<int> river)
    {
        var cand = new List<(int i, float drop)>();
        foreach (int i in river)
        {
            int x = i % W, y = i / W;
            float h = w.Height[i], drop = 0;
            if (x > 0 && (w.Flags[i - 1] & 16) != 0) drop = Math.Max(drop, h - w.Height[i - 1]);
            if (x < W - 1 && (w.Flags[i + 1] & 16) != 0) drop = Math.Max(drop, h - w.Height[i + 1]);
            if (y > 0 && (w.Flags[i - W] & 16) != 0) drop = Math.Max(drop, h - w.Height[i - W]);
            if (y < H - 1 && (w.Flags[i + W] & 16) != 0) drop = Math.Max(drop, h - w.Height[i + W]);
            if (drop > 0) cand.Add((i, drop));
        }
        if (cand.Count == 0) return;
        cand.Sort((a, b) => b.drop.CompareTo(a.drop));

        var placed = new List<(int x, int y)>();
        foreach (var (i, drop) in cand)
        {
            if (placed.Count >= 10) break;
            int x = i % W, y = i / W;
            if (w.IsReserved(x, y) || w.Feature[i] != F.None) continue;
            bool near = false;
            foreach (var p in placed)
                if (Math.Abs(p.x - x) + Math.Abs(p.y - y) < 70) { near = true; break; }
            if (near) continue;
            w.SetFeat(x, y, F.Waterfall);
            // mist in the plunge pool below
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int xx = x + dx, yy = y + dy;
                    if (!World.In(xx, yy) || !w.IsWater(xx, yy) || w.Feat(xx, yy) != F.None) continue;
                    if (w.Height[World.Idx(xx, yy)] < w.Height[i] && Rng.Hash((ulong)xx, (ulong)yy) % 3 == 0)
                        w.SetFeat(xx, yy, F.Steam);
                }
            placed.Add((x, y));
            w.AddPoi("waterfall", $"The {Names.Adjective(rng)} Falls", x, y,
                "The river steps off an edge here. You hear it before you see it.");
        }
    }

    // ------------------------------------------------------------- rookeries

    private static void Rookeries(World w, Rng rng, List<int> river)
    {
        int placed = 0;
        for (int tries = 0; tries < 6000 && placed < 4; tries++)
        {
            int i = river[rng.Next(river.Count)];
            int cx = i % W, cy = i / W;
            if (cx < 20 || cy < 20 || cx >= W - 20 || cy >= H - 20) continue;
            if (w.IsReserved(cx, cy) || !FitsRegion(cx, cy, 7)) continue;
            // needs quiet banks: no structures or roads around
            bool bad = false;
            for (int dy = -6; dy <= 6 && !bad; dy += 2)
                for (int dx = -6; dx <= 6 && !bad; dx += 2)
                    if (w.IsStructure(cx + dx, cy + dy) || w.IsRoad(cx + dx, cy + dy) || w.IsReserved(cx + dx, cy + dy)) bad = true;
            if (bad) continue;

            // widen the river into a pool, leave an islet in the middle
            for (int dy = -4; dy <= 4; dy++)
                for (int dx = -4; dx <= 4; dx++)
                {
                    int x = cx + dx, y = cy + dy;
                    float d = MathF.Sqrt(dx * dx + dy * dy);
                    float r = 3.1f + Rng.Hash((ulong)(x * 7), (ulong)(y * 13)) % 10 * 0.1f;
                    if (d > r) continue;
                    w.SetTer(x, y, T.River); w.SetFeat(x, y, F.None); w.Flag(x, y, 1); w.Flag(x, y, 16);
                }
            w.SetTer(cx, cy, T.Marsh); w.Unflag(cx, cy, 1); w.SetFeat(cx, cy, F.DeadTree);
            foreach (var (ox, oy) in new[] { (1, 0), (0, 1), (-1, -1) })
            {
                int x = cx + ox, y = cy + oy;
                if (w.IsWater(x, y) && Rng.Hash((ulong)x, (ulong)(y + 9)) % 2 == 0) w.SetFeat(x, y, F.Heron);
            }
            // reedy shore
            for (int dy = -5; dy <= 5; dy++)
                for (int dx = -5; dx <= 5; dx++)
                {
                    int x = cx + dx, y = cy + dy;
                    if (!World.In(x, y) || w.IsWater(x, y) || w.Feat(x, y) != F.None) continue;
                    bool shore = w.IsWater(x + 1, y) || w.IsWater(x - 1, y) || w.IsWater(x, y + 1) || w.IsWater(x, y - 1);
                    ulong h = Rng.Hash((ulong)(x + 3), (ulong)(y + 17));
                    if (shore && h % 3 != 0) w.SetFeat(x, y, F.Reeds);
                    else if (shore && h % 7 == 0) w.SetFeat(x, y, F.Heron);
                }
            w.Reserve(cx, cy, 7);
            w.AddPoi("heron rookery", $"{Names.Adjective(rng)} Pool", cx, cy,
                "The river widens around a dead tree gone white with droppings. The herons watch you fish.");
            placed++;
        }
    }

    // ----------------------------------------------------------------- fords

    private static void Fords(World w, Rng rng, List<int> river)
    {
        var placed = new List<(int x, int y)>();
        for (int tries = 0; tries < 20000 && placed.Count < 12; tries++)
        {
            int i = river[rng.Next(river.Count)];
            int cx = i % W, cy = i / W;
            if (cx < 10 || cy < 10 || cx >= W - 10 || cy >= H - 10) continue;
            if (w.IsReserved(cx, cy)) continue;
            bool near = false;
            foreach (var p in placed)
                if (Math.Abs(p.x - cx) + Math.Abs(p.y - cy) < 110) { near = true; break; }
            if (near) continue;

            // find a short straight crossing: land within 3 tiles on both sides
            foreach (var (dx, dy) in new[] { (1, 0), (0, 1) })
            {
                int a = 0, b = 0;
                while (a < 4 && w.IsWater(cx - dx * (a + 1), cy - dy * (a + 1))) a++;
                while (b < 4 && w.IsWater(cx + dx * (b + 1), cy + dy * (b + 1))) b++;
                if (a >= 4 || b >= 4) continue;                    // too wide
                int lx = cx - dx * (a + 1), ly = cy - dy * (a + 1);
                int rx = cx + dx * (b + 1), ry = cy + dy * (b + 1);
                if (w.IsStructure(lx, ly) || w.IsStructure(rx, ry)) continue;
                bool blocked = false;
                for (int k = -a; k <= b && !blocked; k++)
                    if (w.Feat(cx + dx * k, cy + dy * k) != F.None) blocked = true;
                if (blocked) continue;
                for (int k = -a; k <= b; k++)
                    w.SetFeat(cx + dx * k, cy + dy * k, F.Stepstones);
                // worn trail stubs on each bank
                SceneTrail(w, lx - dx * 4, ly - dy * 4, lx, ly, 0.7f);
                SceneTrail(w, rx, ry, rx + dx * 4, ry + dy * 4, 0.7f);
                placed.Add((cx, cy));
                w.AddPoi("ford", $"{Names.Town(rng)} Ford", cx, cy,
                    "Stepping stones worn smooth. The water is cold and the crossing is older than any road.");
                break;
            }
        }
    }

    // --------------------------------------------------------------- ferries

    private static void Ferries(World w, Rng rng, List<int> river)
    {
        var placed = new List<(int x, int y)>();
        for (int tries = 0; tries < 20000 && placed.Count < 5; tries++)
        {
            int i = river[rng.Next(river.Count)];
            int cx = i % W, cy = i / W;
            if (cx < 15 || cy < 15 || cx >= W - 15 || cy >= H - 15) continue;
            if (w.IsReserved(cx, cy) || !FitsRegion(cx, cy, 9)) continue;
            bool near = false;
            foreach (var p in placed)
                if (Math.Abs(p.x - cx) + Math.Abs(p.y - cy) < 200) { near = true; break; }
            if (near) continue;

            foreach (var (dx, dy) in new[] { (1, 0), (0, 1) })
            {
                int a = 0, b = 0;
                while (a < 8 && w.IsWater(cx - dx * (a + 1), cy - dy * (a + 1))) a++;
                while (b < 8 && w.IsWater(cx + dx * (b + 1), cy + dy * (b + 1))) b++;
                if (a + b + 1 < 4 || a >= 8 || b >= 8) continue;   // ferries earn their keep on wide water
                int lx = cx - dx * (a + 1), ly = cy - dy * (a + 1);
                int rx = cx + dx * (b + 1), ry = cy + dy * (b + 1);
                // hut side needs dry open ground
                if (!LandClear(w, lx - dx * 3, ly - dy * 3, 3)) continue;
                if (w.IsStructure(rx, ry) || w.IsReserved(rx, ry)) continue;

                w.SetFeat(lx, ly, F.Dock); w.SetFeat(rx, ry, F.Dock);
                w.SetFeat(cx, cy, F.Boat);
                // the ferryman's hut
                int hx = lx - dx * 3, hy = ly - dy * 3;
                for (int yy = hy - 1; yy <= hy + 1; yy++)
                    for (int xx = hx - 1; xx <= hx + 1; xx++)
                    {
                        w.SetTer(xx, yy, T.FloorWood); w.Flag(xx, yy, 4);
                        bool edge = xx == hx - 1 || xx == hx + 1 || yy == hy - 1 || yy == hy + 1;
                        w.SetFeat(xx, yy, edge ? F.WallWood : F.None);
                    }
                w.SetFeat(hx + dx, hy + dy, F.Door);
                w.SetFeat(hx, hy, F.Bed);
                PutIfEmpty(w, hx + dx * 2, hy + dy * 2, F.Villager);
                PutIfEmpty(w, hx - dy, hy - dx, F.Barrel);
                SceneTrail(w, hx - dx * 5, hy - dy * 5, hx, hy, 0.6f);
                w.Reserve(lx, ly, 5); w.Reserve(rx, ry, 3);
                placed.Add((cx, cy));
                w.AddPoi("ferry crossing", $"{Names.Town(rng)} Ferry", cx, cy,
                    "A flat-bottomed boat on a rope line. The ferryman's hut leans toward the water.");
                break;
            }
        }
    }
}
