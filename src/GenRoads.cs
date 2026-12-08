namespace WorldGen;

/// Stage 6: roads. A* over a 4x-downsampled cost field, then drawn at full
/// resolution with bridges, wayside shrines, inns, signposts — and the odd
/// troll. Roads are connective tissue: they lead the eye (and the imaginary
/// traveller) from one interesting thing to the next.
public static partial class Gen
{
    private const int RS = 4; // road grid scale
    private const int GW = W / RS, GH = H / RS;

    public static void Roads(World w, Rng rng)
    {
        var cost = BuildCostField(w);

        // Connect each settlement to its 2 nearest neighbours; dedupe pairs.
        var links = new HashSet<(int, int)>();
        for (int i = 0; i < Settlements.Count; i++)
        {
            var near = Settlements
                .Select((s, j) => (j, d: Math.Abs(s.X - Settlements[i].X) + Math.Abs(s.Y - Settlements[i].Y)))
                .Where(p => p.j != i)
                .OrderBy(p => p.d)
                .Take(Settlements[i].Kind == "city" ? 3 : 2);
            foreach (var (j, d) in near)
            {
                if (d > 900) continue;
                var key = (Math.Min(i, j), Math.Max(i, j));
                links.Add(key);
            }
        }

        foreach (var (i, j) in links)
        {
            var path = AStar(cost, Settlements[i].X / RS, Settlements[i].Y / RS, Settlements[j].X / RS, Settlements[j].Y / RS);
            if (path == null) continue;
            DrawRoad(w, rng, path);
            // Roads make existing routes cheaper → organic trunk roads.
            foreach (var (gx, gy) in path) cost[gy * GW + gx] = Math.Min(cost[gy * GW + gx], 0.5f);
        }
    }

    private static float[] BuildCostField(World w)
    {
        var cost = new float[GW * GH];
        Parallel.For(0, GH, gy =>
        {
            for (int gx = 0; gx < GW; gx++)
            {
                int x = gx * RS + RS / 2, y = gy * RS + RS / 2;
                byte t = w.Ter(x, y);
                float c;
                if (t == T.DeepOcean || t == T.Ocean) c = 220f;
                else if (t == T.Shallows || t == T.Lake) c = 80f;
                else if (t == T.River) c = 22f;                    // bridgeable
                else if (t == T.Lava) c = 9999f;
                else if (t == T.Mountain || t == T.Alpine || t == T.Snow) c = 26f;
                else if (t == T.Scree || t == T.Hills) c = 8f;
                else if (t == T.Swamp || t == T.Marsh) c = 10f;
                else if (t == T.DenseForest || t == T.Jungle) c = 5f;
                else if (t == T.Forest || t == T.Taiga) c = 3f;
                else c = 1f;
                if (w.IsReserved(x, y)) c += 4f;                   // skirt POIs
                cost[gy * GW + gx] = c;
            }
        });
        return cost;
    }

    private static List<(int x, int y)> AStar(float[] cost, int sx, int sy, int tx, int ty)
    {
        var open = new PriorityQueue<int, float>();
        var g = new Dictionary<int, float>();
        var from = new Dictionary<int, int>();
        int start = sy * GW + sx, goal = ty * GW + tx;
        g[start] = 0;
        open.Enqueue(start, 0);
        Span<(int dx, int dy, float m)> dirs = stackalloc (int, int, float)[]
            { (1, 0, 1f), (-1, 0, 1f), (0, 1, 1f), (0, -1, 1f), (1, 1, 1.41f), (-1, 1, 1.41f), (1, -1, 1.41f), (-1, -1, 1.41f) };
        int expanded = 0;
        while (open.TryDequeue(out int cur, out _))
        {
            if (cur == goal) break;
            if (++expanded > 500000) return null;
            int cx = cur % GW, cy = cur / GW;
            float gc = g[cur];
            foreach (var (dx, dy, m) in dirs)
            {
                int nx = cx + dx, ny = cy + dy;
                if (nx < 0 || ny < 0 || nx >= GW || ny >= GH) continue;
                int ni = ny * GW + nx;
                float ng = gc + cost[ni] * m;
                if (g.TryGetValue(ni, out float old) && old <= ng) continue;
                g[ni] = ng;
                from[ni] = cur;
                float hx = Math.Abs(nx - tx), hy = Math.Abs(ny - ty);
                open.Enqueue(ni, ng + (hx + hy) * 0.9f);
            }
        }
        if (!from.ContainsKey(goal) && goal != start) return null;
        var path = new List<(int, int)>();
        int node = goal;
        while (node != start)
        {
            path.Add((node % GW, node / GW));
            if (!from.TryGetValue(node, out node)) return null;
        }
        path.Add((sx, sy));
        path.Reverse();
        return path;
    }

    private static void DrawRoad(World w, Rng rng, List<(int x, int y)> gridPath)
    {
        int sinceDecor = 0;
        (int px, int py) = (-1, -1);
        foreach (var (gx, gy) in gridPath)
        {
            int cx = gx * RS + RS / 2, cy = gy * RS + RS / 2;
            if (px < 0) { (px, py) = (cx, cy); }
            // Walk full-res line between grid nodes.
            int steps = Math.Max(Math.Abs(cx - px), Math.Abs(cy - py));
            for (int s = 0; s <= steps; s++)
            {
                int x = px + (cx - px) * s / Math.Max(1, steps);
                int y = py + (cy - py) * s / Math.Max(1, steps);
                PaintRoadTile(w, rng, x, y);
                sinceDecor++;
            }
            (px, py) = (cx, cy);

            // Wayside flavour at long intervals.
            if (sinceDecor > 90 && !w.IsStructure(cx, cy) && !w.IsWater(cx, cy))
            {
                sinceDecor = 0;
                float roll = rng.Float();
                if (roll < 0.18f) RoadsideInn(w, rng, cx, cy);
                else if (roll < 0.38f) PutNear(w, rng, cx, cy, F.Shrine);
                else if (roll < 0.52f) PutNear(w, rng, cx, cy, F.Signpost);
                else if (roll < 0.58f) { PutNear(w, rng, cx, cy, F.Cart); PutNear(w, rng, cx, cy, F.Bones); }
                else if (roll < 0.64f) PutNear(w, rng, cx, cy, F.Gallows);
            }
        }
    }

    private static void PaintRoadTile(World w, Rng rng, int x, int y)
    {
        if (!World.In(x, y)) return;
        byte t = w.Ter(x, y);
        if (w.IsStructure(x, y) && t != T.River && !w.IsWater(x, y)) return; // don't carve through buildings
        if (w.IsWater(x, y))
        {
            // Bridge: stone if it was a river, wood planks over marsh fringe.
            w.SetTer(x, y, w.IsRiver(x, y) ? T.BridgeStone : T.BridgeWood);
            w.Unflag(x, y, 1);
            w.Flag(x, y, 2);
            if (rng.Chance(0.004f)) w.SetFeat(x, y, F.Troll); // classic
            return;
        }
        if (t == T.Mountain || t == T.Alpine || t == T.Scree || t == T.Hills)
            w.SetTer(x, y, T.StoneRoad);
        else
            w.SetTer(x, y, T.DirtRoad);
        w.Flag(x, y, 2);
        if (w.Feat(x, y) != F.None && w.Feat(x, y) != F.Gate) w.SetFeat(x, y, F.None);
    }

    private static void PutNear(World w, Rng rng, int cx, int cy, ushort f)
    {
        for (int k = 0; k < 8; k++)
        {
            int x = cx + rng.Range(-2, 3), y = cy + rng.Range(-2, 3);
            if (World.In(x, y) && !w.IsWater(x, y) && !w.IsRoad(x, y) && w.Feat(x, y) == F.None && !w.IsStructure(x, y))
            { w.SetFeat(x, y, f); return; }
        }
    }

    private static void RoadsideInn(World w, Rng rng, int cx, int cy)
    {
        int bx = cx + 2, by = cy + 2;
        if (!World.In(bx + 7, by + 6) || !LandClear(w, bx + 3, by + 3, 4)) return;
        Building(w, rng, bx, by, 7, 6, F.WallWood, T.FloorWood, 0, (x0, y0) =>
        {
            ScatterIn(w, rng, x0, y0, 7, 6, F.Table, 2);
            ScatterIn(w, rng, x0, y0, 7, 6, F.Bed, 3);
            ScatterIn(w, rng, x0, y0, 7, 6, F.Barrel, 2);
            PutIfEmpty(w, x0 + 3, y0 + 2, F.Villager);
        });
        w.SetFeat(bx - 1, by, F.Signpost);
        if (rng.Chance(0.6f)) PutIfEmpty(w, bx + 8, by + 2, F.Horse);
        w.Reserve(bx + 3, by + 3, 6);
        w.AddPoi("inn", $"The {Names.Adjective(rng)} {Names.Town(rng).Split(new[] { "ford", "ton", "ham" }, StringSplitOptions.None)[0]} Inn", bx + 3, by + 3, "Warm light, strong ale, and news of the road.");
    }
}
