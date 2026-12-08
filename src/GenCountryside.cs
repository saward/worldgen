namespace WorldGen;

/// The worked landscape around settlements: hedgerow-divided fields,
/// orchards in rows, vineyards on the warm slopes, terraced hillsides, and
/// shepherds' bothies out on the high pasture. Civilization shouldn't end
/// at the wall.
public static partial class Gen
{
    public static void Countryside(World w, Rng rng)
    {
        foreach (var s in Settlements)
        {
            int r0 = s.Kind switch { "city" => 24, "town" => 18, _ => 13 };
            int plots = s.Kind switch { "city" => 6, "town" => 4, _ => 3 };
            float warm = w.Temp[World.Idx(s.X, s.Y)];
            for (int p = 0; p < plots; p++)
            {
                for (int attempt = 0; attempt < 24; attempt++)
                {
                    double a = rng.Double() * Math.PI * 2;
                    int d = r0 + rng.Next(16);
                    int fx = s.X + (int)(Math.Cos(a) * d), fy = s.Y + (int)(Math.Sin(a) * d);
                    int fw = 5 + rng.Next(5), fh = 4 + rng.Next(4);
                    if (!PlotClear(w, fx, fy, fw, fh)) continue;
                    float roll = rng.Float();
                    if (roll < 0.35f) HedgedField(w, rng, fx, fy, fw, fh);
                    else if (roll < 0.60f) Orchard(w, rng, fx, fy, fw, fh);
                    else if (roll < 0.78f && warm > 0.45f) Vineyard(w, rng, fx, fy, fw, fh);
                    else HerdPasture(w, rng, fx, fy, fw, fh);
                    break;
                }
            }
            // terraces where the ground rises
            if (s.Kind != "village" || rng.Chance(0.5f))
                for (int attempt = 0; attempt < 40; attempt++)
                {
                    double a = rng.Double() * Math.PI * 2;
                    int d = r0 + rng.Next(20);
                    int fx = s.X + (int)(Math.Cos(a) * d), fy = s.Y + (int)(Math.Sin(a) * d);
                    if (!World.In(fx - 4, fy - 3) || !World.In(fx + 4, fy + 3)) continue;
                    if (w.Ter(fx, fy) != T.Hills) continue;
                    if (Terraces(w, rng, fx, fy)) break;
                }
            // a bothy on the high ground past the fields
            if (s.Kind != "village" && rng.Chance(0.6f)) Bothy(w, rng, s.X, s.Y, r0 + 10);
        }
    }

    private static bool PlotClear(World w, int fx, int fy, int fw, int fh)
    {
        if (!World.In(fx - 1, fy - 1) || !World.In(fx + fw + 1, fy + fh + 1)) return false;
        if (!FitsRegion(fx + fw / 2, fy + fh / 2, Math.Max(fw, fh) / 2 + 2)) return false;
        for (int y = fy - 1; y <= fy + fh + 1; y++)
            for (int x = fx - 1; x <= fx + fw + 1; x++)
            {
                byte t = w.Ter(x, y);
                if (t != T.Grass && t != T.Meadow && t != T.Shrubland && t != T.Savanna) return false;
                if (w.IsWater(x, y) || w.IsRoad(x, y) || w.IsStructure(x, y) || w.IsReserved(x, y)) return false;
            }
        return true;
    }

    private static void HedgedField(World w, Rng rng, int fx, int fy, int fw, int fh)
    {
        int gate = rng.Next(fw);
        for (int y = fy; y < fy + fh; y++)
            for (int x = fx; x < fx + fw; x++)
            {
                bool edge = x == fx || y == fy || x == fx + fw - 1 || y == fy + fh - 1;
                w.SetTer(x, y, T.Farmland); w.SetFeat(x, y, F.None);
                if (edge && !(y == fy + fh - 1 && x == fx + gate)) w.SetFeat(x, y, F.Hedge);
                else if (!edge && (x - fx) % 2 == 1) w.SetFeat(x, y, F.Crops);
            }
        if (rng.Chance(0.4f)) PutIfEmpty(w, fx + fw / 2, fy + fh / 2, F.Villager);
    }

    private static void Orchard(World w, Rng rng, int fx, int fy, int fw, int fh)
    {
        for (int y = fy; y < fy + fh; y++)
            for (int x = fx; x < fx + fw; x++)
            {
                w.SetTer(x, y, T.Meadow); w.SetFeat(x, y, F.None);
                if ((x - fx) % 2 == 0 && (y - fy) % 2 == 0) w.SetFeat(x, y, F.FruitTree);
            }
        if (rng.Chance(0.5f)) PutIfEmpty(w, fx + 1, fy + 1 + rng.Next(fh - 1), F.Villager);
        if (rng.Chance(0.4f)) PutIfEmpty(w, fx + fw - 1, fy, F.Beehive);
    }

    private static void Vineyard(World w, Rng rng, int fx, int fy, int fw, int fh)
    {
        for (int y = fy; y < fy + fh; y++)
            for (int x = fx; x < fx + fw; x++)
            {
                w.SetTer(x, y, T.Farmland); w.SetFeat(x, y, F.None);
                if ((x - fx) % 2 == 0) w.SetFeat(x, y, F.Vines);
            }
        PutIfEmpty(w, fx + fw / 2, fy - 1, F.Barrel);
    }

    private static void HerdPasture(World w, Rng rng, int fx, int fy, int fw, int fh)
    {
        for (int y = fy; y < fy + fh; y++)
            for (int x = fx; x < fx + fw; x++)
            {
                bool edge = x == fx || y == fy || x == fx + fw - 1 || y == fy + fh - 1;
                w.SetTer(x, y, T.Pasture); w.SetFeat(x, y, F.None);
                if (edge && rng.Chance(0.75f)) w.SetFeat(x, y, F.Fence);
            }
        ushort beast = rng.Chance(0.5f) ? F.Sheep : F.Cow;
        for (int k = 0; k < 4 + rng.Next(3); k++)
            PutIfEmpty(w, fx + 1 + rng.Next(Math.Max(1, fw - 2)), fy + 1 + rng.Next(Math.Max(1, fh - 2)), beast);
        if (rng.Chance(0.5f)) PutIfEmpty(w, fx + fw / 2, fy + fh / 2, F.Villager);
    }

    private static bool Terraces(World w, Rng rng, int cx, int cy)
    {
        int hw = 4, hh = 3, hills = 0;
        for (int y = cy - hh; y <= cy + hh; y++)
            for (int x = cx - hw; x <= cx + hw; x++)
            {
                if (w.IsWater(x, y) || w.IsRoad(x, y) || w.IsStructure(x, y) || w.IsReserved(x, y)) return false;
                if (w.Ter(x, y) == T.Hills) hills++;
            }
        if (hills < (hw * 2 + 1) * (hh * 2 + 1) * 2 / 3) return false;
        if (!FitsRegion(cx, cy, hw + 1)) return false;
        for (int y = cy - hh; y <= cy + hh; y++)
            for (int x = cx - hw; x <= cx + hw; x++)
            {
                w.SetTer(x, y, T.Farmland); w.SetFeat(x, y, F.None);
                if ((y - (cy - hh)) % 3 == 2) w.SetFeat(x, y, F.WallStone);
                else if ((x - (cx - hw)) % 2 == 1) w.SetFeat(x, y, F.Crops);
            }
        return true;
    }

    private static void Bothy(World w, Rng rng, int sx, int sy, int rmin)
    {
        var (bx, by) = FindRing(w, rng, sx, sy, rmin, rmin + 18, (x, y) =>
        {
            byte t = w.Ter(x, y);
            return (t == T.Hills || t == T.Meadow || t == T.Grass) && LandClear(w, x, y, 4);
        });
        if (bx < 0) return;
        for (int y = by - 1; y <= by + 1; y++)
            for (int x = bx - 1; x <= bx + 1; x++)
            {
                w.SetTer(x, y, T.FloorStone); w.Flag(x, y, 4);
                bool edge = x != bx || y != by;
                w.SetFeat(x, y, edge ? F.WallStone : F.None);
            }
        w.SetFeat(bx, by + 1, F.Door);
        w.SetFeat(bx, by, F.Bed);
        PutIfEmpty(w, bx + 2, by + 1, F.Villager);
        ushort flock = rng.Chance(0.75f) ? F.Sheep : F.MtnGoat;
        Sprinkle(w, rng, bx, by, 4, flock, 4 + rng.Next(3));
        PutIfEmpty(w, bx - 2, by, F.Campfire);
        w.Reserve(bx, by, 4);
        w.AddPoi("bothy", $"{Names.Figure(rng)}'s Bothy", bx, by,
            "A one-room stone hut and a hillside of sheep. The dog saw you a mile back.");
    }
}
