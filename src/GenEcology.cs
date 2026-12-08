namespace WorldGen;

/// Fauna in relation: game trails worn from den to waterhole, herds with
/// wolves trailing them, bears fishing the plunge pools, and webs that
/// thicken as you get closer to the nest. Animals as ecology, not confetti.
public static partial class Gen
{
    public static void ScenesEcology(World w, Rng rng)
    {
        GameTrails(w, rng);
        Herds(w, rng);
        FishingBears(w, rng);
        WebGradients(w, rng);
    }

    // game trails: a worn line from a den to the nearest water
    private static void GameTrails(World w, Rng rng)
    {
        int done = 0;
        foreach (var p in w.Pois.ToList())
        {
            if (done >= 8) break;
            if (p.Type is not ("wolf den" or "beast den" or "cave")) continue;
            if (!rng.Chance(0.6f)) continue;
            // spiral out for water
            int wx = -1, wy = -1;
            for (int r = 4; r <= 40 && wx < 0; r += 2)
                for (int k = 0; k < 16 && wx < 0; k++)
                {
                    double a = Math.PI * 2 * k / 16 + r * 0.3;
                    int x = p.X + (int)(Math.Cos(a) * r), y = p.Y + (int)(Math.Sin(a) * r);
                    if (World.In(x, y) && w.IsWater(x, y) && w.Ter(x, y) != T.Ocean && w.Ter(x, y) != T.DeepOcean)
                    { wx = x; wy = y; }
                }
            if (wx < 0) continue;
            SceneTrail(w, p.X, p.Y, wx, wy, 0.35f);
            // tracks of the hunted and the leavings of the hunter
            int mx = (p.X + wx) / 2, my = (p.Y + wy) / 2;
            PutIfEmpty(w, mx + rng.Range(-1, 2), my + rng.Range(-1, 2), F.Bones);
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 1), (0, -1) })
                if (World.In(wx + dx, wy + dy) && !w.IsWater(wx + dx, wy + dy) && rng.Chance(0.6f))
                    PutIfEmpty(w, wx + dx, wy + dy, F.Deer);
            done++;
        }
    }

    // a herd on the move, and what moves with it
    private static void Herds(World w, Rng rng)
    {
        int placed = 0;
        for (int tries = 0; tries < 12000 && placed < 6; tries++)
        {
            int cx = rng.Range(30, W - 30), cy = rng.Range(30, H - 30);
            byte t = w.Ter(cx, cy);
            ushort beast;
            if (t == T.Grass || t == T.Meadow || t == T.Savanna) beast = F.Deer;
            else if (t == T.Tundra) beast = F.Moose;
            else if (t == T.Taiga) beast = F.Moose;
            else if (t == T.Forest) beast = F.Boar;
            else continue;
            if (!LandClear(w, cx, cy, 10)) continue;

            // the herd walks a direction; the wolves hold back along it
            double a = rng.Double() * Math.PI * 2;
            double ca = Math.Cos(a), sa = Math.Sin(a);
            int n = 6 + rng.Next(4);
            for (int k = 0; k < n; k++)
            {
                int along = rng.Range(-4, 5), aside = rng.Range(-2, 3);
                int x = cx + (int)(ca * along - sa * aside), y = cy + (int)(sa * along + ca * aside);
                if (World.In(x, y) && !w.IsWater(x, y)) PutIfEmpty(w, x, y, beast);
            }
            int wolves = 2 + rng.Next(2);
            for (int k = 0; k < wolves; k++)
            {
                int along = -7 - rng.Next(4), aside = rng.Range(-2, 3);
                int x = cx + (int)(ca * along - sa * aside), y = cy + (int)(sa * along + ca * aside);
                if (World.In(x, y) && !w.IsWater(x, y)) PutIfEmpty(w, x, y, F.Wolf);
            }
            SceneTrail(w, cx - (int)(ca * 12), cy - (int)(sa * 12), cx + (int)(ca * 8), cy + (int)(sa * 8), 0.3f);
            w.Reserve(cx, cy, 8);
            string kind = beast == F.Deer ? "deer" : beast == F.Moose ? "moose" : "boar";
            w.AddPoi("herd", $"a {kind} herd", cx, cy,
                "The herd grazes with its heads up. Follow the trampled line back and you'll see why.");
            placed++;
        }
    }

    // bears work the plunge pools
    private static void FishingBears(World w, Rng rng)
    {
        for (int i = 0; i < w.Pois.Count; i++)
        {
            var p = w.Pois[i];
            if (p.Type != "waterfall" || !rng.Chance(0.5f)) continue;
            // the pool is the low water next to the falls
            int bx = -1, by = -1;
            for (int dy = -2; dy <= 2 && bx < 0; dy++)
                for (int dx = -2; dx <= 2 && bx < 0; dx++)
                {
                    int x = p.X + dx, y = p.Y + dy;
                    if (!World.In(x, y) || w.IsWater(x, y) || w.Feat(x, y) != F.None) continue;
                    bool bank = w.IsWater(x + 1, y) || w.IsWater(x - 1, y) || w.IsWater(x, y + 1) || w.IsWater(x, y - 1);
                    if (bank) { bx = x; by = y; }
                }
            if (bx < 0) continue;
            w.SetFeat(bx, by, F.Bear);
            if (rng.Chance(0.5f)) PutIfEmpty(w, bx + 1, by + 1, F.Bear);
            PutIfEmpty(w, bx - 1, by, F.Bones);
            // the shoal queuing below
            for (int dy = -3; dy <= 3; dy++)
                for (int dx = -3; dx <= 3; dx++)
                {
                    int x = p.X + dx, y = p.Y + dy;
                    if (!World.In(x, y) || !w.IsWater(x, y) || w.Feat(x, y) != F.None) continue;
                    if (w.Height[World.Idx(x, y)] < w.Height[World.Idx(p.X, p.Y)] &&
                        Rng.Hash((ulong)x, (ulong)(y + 41)) % 5 == 0)
                        w.SetFeat(x, y, F.Fish);
                }
            w.Pois[i] = p with { Desc = p.Desc + " Bears work the pool below; the fish queue up to jump." };
        }
    }

    // webs thicken toward the nest
    private static void WebGradients(World w, Rng rng)
    {
        foreach (var p in w.Pois.ToList())
        {
            if (p.Type != "spider nest") continue;
            for (int dy = -12; dy <= 12; dy++)
                for (int dx = -12; dx <= 12; dx++)
                {
                    int x = p.X + dx, y = p.Y + dy;
                    if (!World.In(x, y) || w.IsWater(x, y) || w.Feat(x, y) != F.None || w.IsStructure(x, y)) continue;
                    float d = MathF.Sqrt(dx * dx + dy * dy);
                    if (d < 3 || d > 12) continue;
                    float chance = (1f - d / 13f) * 0.45f;
                    if ((Rng.Hash((ulong)(x + 7), (ulong)(y + 29)) & 1023) / 1024f < chance)
                        w.SetFeat(x, y, F.Webs);
                }
        }
    }
}
