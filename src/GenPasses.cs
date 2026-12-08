namespace WorldGen;

/// Stage 6b: mountain passes. Every sizeable mass of hills and peaks gets a
/// natural goat-trail threaded along its valleys, marked with cairns — rough
/// country becomes something you can travel *through*, with a route to find.
public static partial class Gen
{
    public static void MountainPasses(World w, Rng rng)
    {
        // Mountainous mask on the road grid.
        var mnt = new bool[GW * GH];
        for (int gy = 0; gy < GH; gy++)
            for (int gx = 0; gx < GW; gx++)
            {
                int x = gx * RS + RS / 2, y = gy * RS + RS / 2;
                byte t = w.Ter(x, y);
                mnt[gy * GW + gx] = t == T.Mountain || t == T.Alpine || t == T.Scree || t == T.Hills
                    || (t == T.Snow && w.Height[World.Idx(x, y)] - w.SeaLevel > w.MntLevel);
            }

        // Connected components, biggest first.
        var comp = new int[GW * GH];
        Array.Fill(comp, -1);
        var comps = new List<List<int>>();
        var queue = new Queue<int>();
        for (int i = 0; i < GW * GH; i++)
        {
            if (!mnt[i] || comp[i] >= 0) continue;
            var cells = new List<int>();
            comp[i] = comps.Count;
            queue.Enqueue(i);
            while (queue.Count > 0)
            {
                int c = queue.Dequeue();
                cells.Add(c);
                int cx = c % GW, cy = c / GW;
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int nx = cx + dx, ny = cy + dy;
                    if (nx < 0 || ny < 0 || nx >= GW || ny >= GH) continue;
                    int ni = ny * GW + nx;
                    if (mnt[ni] && comp[ni] < 0) { comp[ni] = comps.Count; queue.Enqueue(ni); }
                }
            }
            comps.Add(cells);
        }
        comps.Sort((a, b) => b.Count.CompareTo(a.Count));

        // Valley-hugging cost: height is pain.
        var cost = new float[GW * GH];
        for (int gy = 0; gy < GH; gy++)
            for (int gx = 0; gx < GW; gx++)
            {
                int x = gx * RS + RS / 2, y = gy * RS + RS / 2;
                float rel = Math.Max(0, w.Height[World.Idx(x, y)] - w.SeaLevel);
                cost[gy * GW + gx] = w.IsWater(x, y) ? 400f : 1f + rel * 9f;
            }

        int passes = 0;
        foreach (var cells in comps)
        {
            if (passes >= 18) break;
            if (cells.Count < 32) continue;
            // Approximate diameter: farthest-from-farthest within the component.
            int a = Farthest(cells[0], comp, comp[cells[0]]);
            int b = Farthest(a, comp, comp[a]);
            var path = AStar(cost, a % GW, a / GW, b % GW, b / GW);
            if (path == null || path.Count < 10) continue;
            DrawTrail(w, rng, path);
            passes++;
        }
    }

    private static int Farthest(int start, int[] comp, int id)
    {
        var dist = new Dictionary<int, int> { [start] = 0 };
        var q = new Queue<int>();
        q.Enqueue(start);
        int best = start, bestD = 0;
        while (q.Count > 0)
        {
            int c = q.Dequeue();
            int cx = c % GW, cy = c / GW, d = dist[c];
            if (d > bestD) { bestD = d; best = c; }
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int nx = cx + dx, ny = cy + dy;
                if (nx < 0 || ny < 0 || nx >= GW || ny >= GH) continue;
                int ni = ny * GW + nx;
                if (comp[ni] == id && !dist.ContainsKey(ni)) { dist[ni] = d + 1; q.Enqueue(ni); }
            }
        }
        return best;
    }

    private static void DrawTrail(World w, Rng rng, List<(int x, int y)> gridPath)
    {
        int cairn = 0, px = -1, py = -1;
        var mid = gridPath[gridPath.Count / 2];
        foreach (var (gx, gy) in gridPath)
        {
            int cx = gx * RS + RS / 2, cy = gy * RS + RS / 2;
            if (px < 0) { px = cx; py = cy; }
            int steps = Math.Max(Math.Abs(cx - px), Math.Abs(cy - py));
            for (int s = 0; s <= steps; s++)
            {
                int x = px + (cx - px) * s / Math.Max(1, steps);
                int y = py + (cy - py) * s / Math.Max(1, steps);
                if (!World.In(x, y) || w.IsWater(x, y) || w.IsStructure(x, y) || w.IsRoad(x, y)) continue;
                byte t = w.Ter(x, y);
                // The trail runs continuously: over rock AND through the wooded
                // valleys between ridges. Only special ground refuses it.
                bool ok = t == T.Mountain || t == T.Alpine || t == T.Scree || t == T.Hills || t == T.Snow
                       || t == T.Tundra || t == T.Forest || t == T.DenseForest || t == T.Taiga
                       || t == T.Grass || t == T.Meadow || t == T.Shrubland || t == T.Savanna;
                if (!ok) continue;
                w.SetTer(x, y, T.Trail);
                w.Flag(x, y, 2);
                if (w.Feat(x, y) != F.None) w.SetFeat(x, y, F.None);
                if (++cairn % 11 == 0) PutNear(w, rng, x, y, F.RockPile);
                else if (rng.Chance(0.012f)) w.SetFeat(x, y, rng.Chance(0.7f) ? F.MtnGoat : F.Eagle);
            }
            px = cx; py = cy;
        }
        int mx = mid.x * RS + RS / 2, my = mid.y * RS + RS / 2;
        w.AddPoi("mountain pass", Names.PassName(rng), mx, my, "A cairn-marked trail threading the high country.");
    }
}
