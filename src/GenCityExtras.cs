namespace WorldGen;

/// Cities stop being the same city: each quarter gets a trade, and every
/// city gets one landmark building no other city has — an arena, a
/// bathhouse, a college of magi, a great library, a gallows square, a
/// menagerie.
public static partial class Gen
{
    // one-of-a-kind city buildings, shuffled per world so no two cities match
    private static readonly List<int> CityLandmarkPool = new();

    private static void ResetCityLandmarkPool(Rng rng)
    {
        CityLandmarkPool.Clear();
        CityLandmarkPool.AddRange(new[] { 0, 1, 2, 3, 4, 5 });
        for (int i = CityLandmarkPool.Count - 1; i > 0; i--)
        { int j = rng.Next(i + 1); (CityLandmarkPool[i], CityLandmarkPool[j]) = (CityLandmarkPool[j], CityLandmarkPool[i]); }
    }

    /// Called from DrawCity before row housing, while the ground is open.
    private static void TryCityLandmark(World w, Rng rng, string name, int x0, int y0, int x1, int y1)
    {
        for (int k = 0; k < CityLandmarkPool.Count; k++)
            if (PlaceCityLandmark(w, rng, name, CityLandmarkPool[k], x0, y0, x1, y1))
            { CityLandmarkPool.RemoveAt(k); return; }
    }

    public static void CityExtras(World w, Rng rng)
    {
        foreach (var s in Settlements)
        {
            if (s.Kind != "city") continue;
            var (x0, y0, x1, y1) = CityBounds(w, s.X, s.Y);
            if (x1 - x0 < 24 || y1 - y0 < 24) continue;
            DressQuarters(w, rng, x0, y0, x1, y1, s.X, s.Y);
        }
    }

    private static (int x0, int y0, int x1, int y1) CityBounds(World w, int cx, int cy)
    {
        int Scan(int dx, int dy)
        {
            for (int i = 3; i <= 32; i++)
            {
                int x = cx + dx * i, y = cy + dy * i;
                if (!World.In(x, y)) return i - 1;
                ushort f = w.Feat(x, y);
                if (f == F.WallStone || f == F.Gate) return i;
            }
            return 32;
        }
        return (cx - Scan(-1, 0), cy - Scan(0, -1), cx + Scan(1, 0), cy + Scan(0, 1));
    }

    private static void DressQuarters(World w, Rng rng, int x0, int y0, int x1, int y1, int cx, int cy)
    {
        var themes = new List<int> { 0, 1, 2, 3 }; // market, artisan, garden, poor
        for (int i = themes.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (themes[i], themes[j]) = (themes[j], themes[i]); }
        var quads = new[] { (x0 + 2, y0 + 2, cx - 1, cy - 1), (cx + 2, y0 + 2, x1 - 2, cy - 1),
                            (x0 + 2, cy + 2, cx - 1, y1 - 2), (cx + 2, cy + 2, x1 - 2, y1 - 2) };
        for (int q = 0; q < 4; q++)
        {
            var (qx0, qy0, qx1, qy1) = quads[q];
            if (qx1 <= qx0 + 2 || qy1 <= qy0 + 2) continue;
            int theme = themes[q];
            for (int k = 0; k < 16; k++)
            {
                int x = rng.Range(qx0, qx1 + 1), y = rng.Range(qy0, qy1 + 1);
                if (w.Ter(x, y) != T.Courtyard || w.Feat(x, y) != F.None) continue;
                switch (theme)
                {
                    case 0:
                        w.SetFeat(x, y, rng.Next(5) switch { 0 => F.Stall, 1 => F.Crate, 2 => F.Cart, 3 => F.Villager, _ => F.Barrel });
                        break;
                    case 1:
                        w.SetFeat(x, y, rng.Next(5) switch { 0 => F.WoodPile, 1 => F.Embers, 2 => F.Cart, 3 => F.Barrel, _ => F.Villager });
                        break;
                    case 2:
                        if (rng.Chance(0.5f)) { w.SetTer(x, y, T.Meadow); w.SetFeat(x, y, rng.Chance(0.4f) ? F.Flowers : F.None); }
                        else w.SetFeat(x, y, rng.Next(4) switch { 0 => F.Statue, 1 => F.FruitTree, 2 => F.Noble, _ => F.Fountain });
                        break;
                    default:
                        w.SetFeat(x, y, rng.Next(5) switch { 0 => F.Rubble, 1 => F.Chicken, 2 => F.Barrel, 3 => F.Villager, _ => F.Stump });
                        break;
                }
            }
        }
    }

    private static bool PlaceCityLandmark(World w, Rng rng, string cityName, int kind, int x0, int y0, int x1, int y1)
    {
        int bw = kind switch { 0 => 15, 1 => 9, 2 => 8, 3 => 9, 4 => 7, _ => 9 };
        int bh = kind switch { 0 => 11, 1 => 7, 2 => 8, 3 => 7, 4 => 7, _ => 7 };
        for (int attempt = 0; attempt < 80; attempt++)
        {
            int bx = rng.Range(x0 + 2, Math.Max(x0 + 3, x1 - bw - 2));
            int by = rng.Range(y0 + 2, Math.Max(y0 + 3, y1 - bh - 2));
            if (!AreaIsCourtyard(w, bx - 1, by - 1, bw + 2, bh + 2)) continue;
            int lx = bx + bw / 2, ly = by + bh / 2;
            string name, desc;
            switch (kind)
            {
                case 0: // the arena
                    for (int y = by; y < by + bh; y++)
                        for (int x = bx; x < bx + bw; x++)
                        {
                            float ex = (x - lx) / (bw / 2f), ey = (y - ly) / (bh / 2f);
                            float d = ex * ex + ey * ey;
                            if (d > 1f) continue;
                            w.SetTer(x, y, T.Sand); w.SetFeat(x, y, d > 0.68f ? F.WallStone : F.None);
                        }
                    w.SetFeat(bx + 1, ly, F.Gate); w.SetFeat(bx + bw - 2, ly, F.Gate);
                    w.SetFeat(lx - 1, ly, F.Merc); w.SetFeat(lx + 1, ly, F.Merc);
                    PutIfEmpty(w, lx, ly + 1, F.Bones);
                    PutIfEmpty(w, lx, by + 1, F.Guard);
                    name = "Arena"; desc = "Sand, seats, and two sellswords mid-circle. The crowd has picked a favourite.";
                    break;
                case 1: // the bathhouse
                    Building(w, rng, bx, by, bw, bh, F.WallStone, T.FloorStone, 2);
                    for (int y = by + 2; y <= by + 3; y++)
                        for (int x = bx + 2; x <= bx + 3; x++)
                        { w.SetTer(x, y, T.Lake); w.Flag(x, y, 1); w.SetFeat(x, y, F.None); }
                    w.SetFeat(bx + 2, by + 2, F.Steam);
                    w.SetFeat(bx + bw - 3, by + 2, F.Fountain);
                    PutIfEmpty(w, bx + bw - 3, by + bh - 3, F.Villager);
                    PutIfEmpty(w, bx + 4, by + bh - 2 - 1, F.Villager);
                    name = "Baths"; desc = "Hot water under a stone roof. Deals are closed here that the market never sees.";
                    break;
                case 2: // the college of magi
                    Building(w, rng, bx, by, bw, bh, F.WallStone, T.FloorStone, 0, (ax, ay) =>
                    {
                        w.SetFeat(ax + 2, ay + 2, F.Bookshelf);
                        w.SetFeat(ax + 2, ay + 4, F.Bookshelf);
                        w.SetFeat(ax + bw - 3, ay + 2, F.Crystal);
                        PutIfEmpty(w, ax + 3, ay + 3, F.Wizard);
                        PutIfEmpty(w, ax + bw - 3, ay + bh - 3, F.Cauldron);
                    });
                    PutIfEmpty(w, bx + bw / 2, by - 1, F.Obelisk);
                    name = "College of Magi"; desc = "A chartered school of wizardry. The chimneys vent colours smoke should not be.";
                    break;
                case 3: // the great library
                    Building(w, rng, bx, by, bw, bh, F.WallStone, T.FloorStone, 2, (ax, ay) =>
                    {
                        for (int y = ay + 2; y < ay + bh - 2; y += 2)
                            for (int x = ax + 2; x < ax + bw - 2; x++)
                                if (w.Feat(x, y) == F.None) w.SetFeat(x, y, F.Bookshelf);
                        PutIfEmpty(w, ax + bw / 2, ay + bh - 2 - 1, F.Priest);
                        PutIfEmpty(w, ax + 1, ay + 1, F.Lantern);
                    });
                    name = "Great Library"; desc = "Shelves to the roof and a silence with teeth. Ask the keeper before touching anything.";
                    break;
                case 4: // the gallows square
                    for (int y = by; y < by + bh; y++)
                        for (int x = bx; x < bx + bw; x++)
                            w.SetTer(x, y, T.FloorStone);
                    w.SetFeat(lx, ly, F.Gallows);
                    PutIfEmpty(w, lx + 1, ly, F.Raven);
                    PutIfEmpty(w, lx - 2, ly + 1, F.Guard); PutIfEmpty(w, lx + 2, ly + 1, F.Guard);
                    for (int k = 0; k < 5; k++) PutIfEmpty(w, bx + 1 + rng.Next(bw - 2), by + 1 + rng.Next(bh - 2), F.Villager);
                    w.SetFeat(bx, by, F.Signpost);
                    name = "Gallows Square"; desc = "Justice, as practised locally. The ravens keep office hours.";
                    break;
                default: // the menagerie
                    for (int y = by; y < by + bh; y++)
                        for (int x = bx; x < bx + bw; x++)
                        {
                            bool edge = x == bx || y == by || x == bx + bw - 1 || y == by + bh - 1;
                            w.SetTer(x, y, T.Courtyard);
                            w.SetFeat(x, y, edge ? F.Fence : F.None);
                        }
                    w.SetFeat(bx, ly, F.None); // gate gap
                    w.SetFeat(bx + 2, by + 2, F.Cage); PutIfEmpty(w, bx + 3, by + 2, F.Bear);
                    w.SetFeat(bx + bw - 3, by + 2, F.Cage); PutIfEmpty(w, bx + bw - 4, by + 2, F.Wolf);
                    w.SetFeat(bx + 2, by + bh - 3, F.Cage); PutIfEmpty(w, bx + 3, by + bh - 3, F.Basilisk);
                    PutIfEmpty(w, lx, ly, F.Villager);
                    name = "Menagerie"; desc = "Beasts from three biomes in iron cages. The basilisk's cage is draped, for everyone's sake.";
                    break;
            }
            w.AddPoi("city landmark", $"the {name} of {cityName}", lx, ly, desc);
            return true;
        }
        return false;
    }
}
