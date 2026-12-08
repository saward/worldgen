namespace WorldGen;

/// Ensembles: 2-4 POIs placed in deliberate relation to each other, with
/// connecting trails and debris. Independent scatter gives variety; scenes
/// give implied stories — a tower built to watch a camp, a hunter stalking a
/// den, a wrecked caravan below a bandit lookout. No simulation, just
/// placement that LOOKS like something happened.
public static partial class Gen
{
    public static void ScenesWild(World w, Rng rng)
    {
        SceneScatter(w, rng, 9, SceneSiege);
        SceneScatter(w, rng, 11, SceneHunterQuarry);
        SceneScatter(w, rng, 7, SceneWarTribe);
        SceneScatter(w, rng, 6, ScenePilgrimTrail);
    }

    private static void SceneScatter(World w, Rng rng, int count, PoiDrawer drawer)
    {
        int placed = 0, tries = 0;
        while (placed < count && tries++ < count * 400)
        {
            int x = rng.Range(30, W - 30), y = rng.Range(30, H - 30);
            if (w.IsReserved(x, y)) continue;
            if (drawer(w, rng, x, y)) placed++;
        }
    }

    // ---------------------------------------------------------------- scenes

    /// A garrisoned watchtower eyeing a hostile camp, arrows and bones in the
    /// no-man's-land between.
    private static bool SceneSiege(World w, Rng rng, int x, int y)
    {
        bool orc = rng.Chance(0.4f);
        if (!(orc ? OrcFort(w, rng, x, y) : GoblinCamp(w, rng, x, y))) return false;
        string campName = w.Pois[^1].Name;

        var (tx, ty) = FindRing(w, rng, x, y, 20, 30, (ax, ay) => LandClear(w, ax, ay, 5));
        if (tx < 0 || !Watchtower(w, rng, tx, ty)) return true; // camp stands alone; still a POI
        var tower = w.Pois[^1];
        w.Pois[^1] = tower with { Desc = $"Built to watch {campName}. The brazier is kept lit." };

        // no-man's-land: spent arrows, old bones, a fallen banner
        for (int k = 0; k < 7; k++)
        {
            float t = 0.3f + rng.Float() * 0.4f;
            int mx = x + (int)((tx - x) * t) + rng.Range(-2, 3);
            int my = y + (int)((ty - y) * t) + rng.Range(-2, 3);
            if (!World.In(mx, my) || w.IsWater(mx, my) || w.IsStructure(mx, my)) continue;
            PutIfEmpty(w, mx, my, rng.Chance(0.5f) ? F.Bones : rng.Chance(0.5f) ? F.Sword : F.Banner);
        }
        return true;
    }

    /// A dangerous den, and someone paid to do something about it — a blind
    /// at a respectful distance, drag-marks of old kills between.
    private static bool SceneHunterQuarry(World w, Rng rng, int x, int y)
    {
        bool placedLair = rng.Next(3) switch
        {
            0 => WolfDen(w, rng, x, y),
            1 => SpiderNest(w, rng, x, y),
            _ => ForestDen(w, rng, x, y),
        };
        if (!placedLair) return false;
        string lairName = w.Pois[^1].Name;

        var (hx, hy) = FindRing(w, rng, x, y, 13, 20, (ax, ay) => LandClear(w, ax, ay, 3));
        if (hx < 0) return true;
        w.SetFeat(hx, hy, F.Tent);
        PutIfEmpty(w, hx + 1, hy, F.Hunter);
        PutIfEmpty(w, hx, hy + 1, F.Campfire);
        PutIfEmpty(w, hx - 1, hy, F.Crate);
        PutIfEmpty(w, hx + 1, hy + 1, F.Bones);
        w.Reserve(hx, hy, 4);
        w.AddPoi("hunter's blind", $"{Names.Figure(rng)}'s Blind", hx, hy,
            $"Snares, a cold fire, and a clear view of {lairName}. The hunt is patient.");
        for (int k = 0; k < 3; k++)
        {
            float t = 0.3f + rng.Float() * 0.4f;
            int mx = x + (int)((hx - x) * t) + rng.Range(-1, 2);
            int my = y + (int)((hy - y) * t) + rng.Range(-1, 2);
            if (World.In(mx, my) && !w.IsWater(mx, my)) PutIfEmpty(w, mx, my, F.Bones);
        }
        return true;
    }

    /// A tribe, not a camp: a great-camp with satellite camps, war totems at
    /// the midpoints, patrol trails worn between them.
    private static bool SceneWarTribe(World w, Rng rng, int x, int y)
    {
        if (!GoblinCamp(w, rng, x, y)) return false;
        string tribe = Names.Goblin(rng);
        w.Pois[^1] = w.Pois[^1] with { Desc = $"The great-camp of the {tribe} tribe. Drums at all hours." };

        var pts = new List<(int x, int y)> { (x, y) };
        int wantCamps = 1 + rng.Next(3);
        for (int k = 0; k < wantCamps; k++)
        {
            var from = pts[rng.Next(pts.Count)];
            var (sx, sy) = FindRing(w, rng, from.x, from.y, 22, 34, (ax, ay) => LandClear(w, ax, ay, 8));
            if (sx < 0 || !GoblinCamp(w, rng, sx, sy)) continue;
            w.Pois[^1] = w.Pois[^1] with { Desc = $"An out-camp of the {tribe} tribe, watching the approaches." };

            SceneTrail(w, from.x, from.y, sx, sy, 0.55f);
            int mx = (from.x + sx) / 2 + rng.Range(-2, 3), my = (from.y + sy) / 2 + rng.Range(-2, 3);
            if (World.In(mx, my) && !w.IsWater(mx, my))
            {
                PutIfEmpty(w, mx, my, F.Banner);
                PutIfEmpty(w, mx + 1, my, F.Bones);
            }
            pts.Add((sx, sy));
        }
        return pts.Count > 1;
    }

    /// A ruined temple at the end of a shrine-marked pilgrim path. The
    /// stations survive; the destination did not.
    private static bool ScenePilgrimTrail(World w, Rng rng, int x, int y)
    {
        if (!MiniRuin(w, rng, x, y, forcedKind: 2)) return false;
        string temple = w.Pois[^1].Name;

        double ang = rng.Double() * Math.PI * 2;
        int px = x, py = y;
        int stations = 0;
        for (int k = 1; k <= 3; k++)
        {
            int sx = x + (int)(Math.Cos(ang) * (16 + k * 15)) + rng.Range(-4, 5);
            int sy = y + (int)(Math.Sin(ang) * (16 + k * 15)) + rng.Range(-4, 5);
            if (!World.In(sx, sy) || !Wayshrine(w, rng, sx, sy)) continue;
            w.Pois[^1] = w.Pois[^1] with { Desc = $"A pilgrims' station. The worn path leads on toward {temple}." };
            SceneTrail(w, px, py, sx, sy, 0.7f);
            px = sx; py = sy; stations++;
        }
        return stations > 0;
    }

    /// Post-roads: a ransacked caravan on the highway, and the lookout the
    /// ambushers watch it from.
    public static void ScenesRoads(World w, Rng rng)
    {
        var road = new List<int>();
        for (int i = 0; i < W * H; i++)
            if ((w.Flags[i] & 2) != 0 && (w.Terrain[i] == T.DirtRoad || w.Terrain[i] == T.StoneRoad))
                road.Add(i);
        if (road.Count == 0) return;

        var placedAt = new List<(int x, int y)>();
        int placed = 0, tries = 0;
        while (placed < 10 && tries++ < 400)
        {
            int i = road[rng.Next(road.Count)];
            int x = i % W, y = i / W;
            if (w.IsReserved(x, y)) continue;
            bool crowded = false;
            foreach (var p in placedAt)
                if (Math.Abs(p.x - x) + Math.Abs(p.y - y) < 90) { crowded = true; break; }
            if (crowded) continue;

            // wreck strewn along the road's direction
            int dx = w.IsRoad(Math.Min(W - 1, x + 1), y) ? 1 : 0;
            int dy = dx == 0 ? 1 : 0;
            w.SetFeat(x, y, F.Cart);
            PutIfEmpty(w, x + dx * 2, y + dy * 2, F.Cart);
            PutIfEmpty(w, x - dx + dy, y - dy + dx, F.Crate);
            PutIfEmpty(w, x + dx + dy, y + dy + dx, F.Barrel);
            PutIfEmpty(w, x - dx - dy, y - dy - dx, F.Bones);
            PutIfEmpty(w, x + dx * 3, y + dy * 3, F.Bones);
            PutIfEmpty(w, x - dx * 2, y - dy * 2, F.Sword);
            if (rng.Chance(0.4f)) PutIfEmpty(w, x + dy, y + dx, F.Embers);
            w.Reserve(x, y, 5);
            w.AddPoi("ransacked caravan", "Ransacked Caravan", x, y,
                "Splintered carts and spilled cargo. The draft horses were cut loose — or taken.");

            var (lx, ly) = FindRing(w, rng, x, y, 10, 17, (ax, ay) => LandClear(w, ax, ay, 3) && !w.IsRoad(ax, ay));
            if (lx >= 0)
            {
                w.SetFeat(lx, ly, F.Campfire);
                Sprinkle(w, rng, lx, ly, 2, F.Bandit, 2 + rng.Next(3));
                PutIfEmpty(w, lx + 1, ly, F.Crate);
                if (rng.Chance(0.5f)) PutIfEmpty(w, lx - 1, ly + 1, F.Treasure);
                w.Reserve(lx, ly, 4);
                w.AddPoi("bandit lookout", $"{Names.Adjective(rng)} Eye", lx, ly,
                    "A cold camp with a clear view of the road below. They are still here.");
                SceneTrail(w, lx, ly, x, y, 0.45f);
            }
            placedAt.Add((x, y));
            placed++;
        }
    }

    // ---------------------------------------------------------------- tools

    private static (int x, int y) FindRing(World w, Rng rng, int cx, int cy, int rmin, int rmax, Func<int, int, bool> ok)
    {
        for (int k = 0; k < 60; k++)
        {
            double a = rng.Double() * Math.PI * 2;
            int r = rng.Range(rmin, rmax + 1);
            int x = cx + (int)Math.Round(Math.Cos(a) * r);
            int y = cy + (int)Math.Round(Math.Sin(a) * r);
            if (World.In(x, y) && ok(x, y)) return (x, y);
        }
        return (-1, -1);
    }

    /// A worn footpath: dotted, slightly wandering, breaks at water and keeps
    /// out of buildings. Density < 1 reads as "trodden", not "built".
    private static void SceneTrail(World w, int x0, int y0, int x1, int y1, float density)
    {
        int steps = Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0));
        if (steps == 0) return;
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            ulong h = Rng.Hash((ulong)(x0 * 31 + i), (ulong)(y0 * 57 + x1));
            int jx = (int)(h % 3) - 1, jy = (int)((h >> 8) % 3) - 1;
            int x = x0 + (int)MathF.Round((x1 - x0) * t) + jx;
            int y = y0 + (int)MathF.Round((y1 - y0) * t) + jy;
            if (!World.In(x, y) || w.IsWater(x, y) || w.IsRoad(x, y) || w.IsStructure(x, y)) continue;
            byte ter = w.Ter(x, y);
            if (ter == T.Lava || ter == T.Ice) continue;
            if ((h >> 16) % 1000 < (ulong)(density * 1000)) w.SetTer(x, y, T.Trail);
        }
    }
}
