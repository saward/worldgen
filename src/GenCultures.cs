namespace WorldGen;

/// Regional cultures: parts of the map belong to someone. Each culture plants
/// a purpose-built settlement in the terrain that suits it, satellite POIs
/// around it, and renames its home region — so neighborhoods feel coherent
/// instead of uniformly random. All original-flavour folklore folk: dwarves,
/// high and wood elves, gnomes, lizardfolk.
public static partial class Gen
{
    /// Region-name overrides claimed by cultures; NameRegions consults this.
    public static readonly Dictionary<int, string> CultureRegionNames = new();

    public static void Cultures(World w, Rng rng)
    {
        CultureRegionNames.Clear();
        DwarvenHolds(w, rng.Fork(), 2);
        HighElfCity(w, rng.Fork());
        WoodElfWeald(w, rng.Fork());
        GnomeGlade(w, rng.Fork());
        LizardfolkCity(w, rng.Fork());
    }

    private static void Claim(World w, int x, int y, string name)
        => CultureRegionNames[(y / World.RegionSize) * World.RegionsX + (x / World.RegionSize)] = name;

    private static bool MountainAt(World w, int x, int y)
    {
        byte t = w.Ter(x, y);
        return t == T.Mountain || t == T.Alpine || t == T.Scree;
    }

    // ------------------------------------------------------------- dwarves

    /// A hold is a door, not a town: a carved terrace in the mountain face, a
    /// grand gate into the deep, forges going outside, runestones down the
    /// approach. The city itself is implied below.
    private static void DwarvenHolds(World w, Rng rng, int count)
    {
        int placed = 0;
        for (int tries = 0; tries < 20000 && placed < count; tries++)
        {
            int cx = rng.Range(40, W - 40), cy = rng.Range(40, H - 40);
            if (!MountainAt(w, cx, cy) || w.IsReserved(cx, cy) || !FitsRegion(cx, cy, 16)) continue;
            int mnt = 0, tot = 0;
            for (int dy = -8; dy <= 8; dy += 2)
                for (int dx = -8; dx <= 8; dx += 2)
                { tot++; if (MountainAt(w, cx + dx, cy + dy)) mnt++; }
            if (mnt < tot * 3 / 5) continue;

            string name = Names.Dwarven(rng);
            // terrace cut into the rock
            for (int y = cy - 5; y <= cy + 6; y++)
                for (int x = cx - 8; x <= cx + 8; x++)
                {
                    if (!World.In(x, y)) continue;
                    w.SetTer(x, y, T.FloorStone);
                    w.SetFeat(x, y, F.None);
                    w.Flag(x, y, 4);
                }
            // back facade: the gate into the deep
            for (int x = cx - 8; x <= cx + 8; x++) w.SetFeat(x, cy - 5, F.WallStone);
            w.SetFeat(cx, cy - 5, F.MineMouth);
            w.SetFeat(cx - 1, cy - 5, F.Statue); w.SetFeat(cx + 1, cy - 5, F.Statue);
            w.SetFeat(cx - 3, cy - 4, F.Brazier); w.SetFeat(cx + 3, cy - 4, F.Brazier);
            // front rampart, gate south
            for (int x = cx - 8; x <= cx + 8; x++) if (Math.Abs(x - cx) > 1) w.SetFeat(x, cy + 6, F.WallStone);
            w.SetFeat(cx - 8, cy + 6, F.WallStone); w.SetFeat(cx + 8, cy + 6, F.WallStone);
            // the work of the hold happens on the terrace
            w.SetFeat(cx - 5, cy, F.Forge); w.SetFeat(cx - 4, cy, F.Anvil); w.SetFeat(cx - 6, cy + 1, F.Anvil);
            w.SetFeat(cx + 5, cy - 1, F.WoodPile); w.SetFeat(cx + 4, cy + 1, F.Crate); w.SetFeat(cx + 6, cy, F.Barrel);
            w.SetFeat(cx - 2, cy + 2, F.Well);
            w.SetFeat(cx - 7, cy - 4, F.Runestone); w.SetFeat(cx + 7, cy - 4, F.Runestone);
            Sprinkle(w, rng, cx, cy, 6, F.Dwarf, 6 + rng.Next(3));
            // runestone-lined approach falling away south
            for (int k = 1; k <= 24; k++)
            {
                int x = cx + rng.Range(-1, 2), y = cy + 6 + k;
                if (!World.In(x, y) || w.IsWater(x, y)) break;
                if (!w.IsStructure(x, y)) w.SetTer(x, y, T.Trail);
                if (k % 6 == 0)
                {
                    PutIfEmpty(w, x - 2, y, F.Runestone);
                    PutIfEmpty(w, x + 2, y, F.Runestone);
                }
            }
            Sprinkle(w, rng, cx - 12, cy - 6, 4, F.VeinIron, 2);
            Sprinkle(w, rng, cx + 12, cy + 2, 4, F.VeinGold, 1);
            w.Reserve(cx, cy, 15);
            w.AddPoi("dwarven hold", $"{name}", cx, cy,
                "A gate cut into the living rock. Forges ring on the terrace; the city is below.");
            Claim(w, cx, cy, $"The Delvings of {name}");

            // satellite: a door the dwarves sealed from the outside
            var (sx, sy) = FindRing(w, rng, cx, cy, 18, 34, (ax, ay) => MountainAt(w, ax, ay) && !w.IsReserved(ax, ay));
            if (sx >= 0)
            {
                w.SetFeat(sx, sy, F.MineMouth);
                PutNear(w, rng, sx, sy, F.Obelisk);
                Sprinkle(w, rng, sx, sy, 2, F.Rubble, 3);
                Sprinkle(w, rng, sx, sy, 3, F.Bones, 2);
                w.Reserve(sx, sy, 5);
                w.AddPoi("sealed delving", $"The Shut Door of {name}", sx, sy,
                    "Dwarf-work, bricked up in haste — from the outside. The runes read: DO NOT.");
            }
            placed++;
        }
    }

    // ------------------------------------------------------------ high elves

    /// A garden city: white avenues, a central fountain, silverbough trees,
    /// slender towers at the compass points, a low ring wall more ornament
    /// than defence.
    private static void HighElfCity(World w, Rng rng)
    {
        for (int tries = 0; tries < 6000; tries++)
        {
            int cx = rng.Range(40, W - 40), cy = rng.Range(40, H - 40);
            byte t = w.Ter(cx, cy);
            if (t != T.Grass && t != T.Meadow && t != T.Forest) continue;
            float tc = w.Temp[World.Idx(cx, cy)];
            if (tc < 0.42f || tc > 0.68f) continue;
            if (!LandClear(w, cx, cy, 18) || !FitsRegion(cx, cy, 20)) continue;

            string name = Names.Elvish(rng);
            const int R = 15;
            for (int y = cy - R; y <= cy + R; y++)
                for (int x = cx - R; x <= cx + R; x++)
                {
                    if (!World.In(x, y)) continue;
                    int dx = x - cx, dy = y - cy;
                    if (dx * dx + dy * dy > R * R) continue;
                    w.Flag(x, y, 4);
                    w.SetFeat(x, y, F.None);
                    bool avenue = Math.Abs(dx) <= 1 || Math.Abs(dy) <= 1;
                    w.SetTer(x, y, avenue ? T.FloorStone : T.Meadow);
                }
            Ring(w, rng, cx, cy, R, F.WallStone, 96, 0.04f);
            foreach (var (gx, gy) in new[] { (cx - R, cy), (cx + R, cy), (cx, cy - R), (cx, cy + R) })
            { w.SetFeat(gx, gy, F.Gate); }
            w.SetFeat(cx, cy, F.Fountain);
            w.SetFeat(cx - 2, cy - 2, F.Statue); w.SetFeat(cx + 2, cy - 2, F.Statue);
            w.SetFeat(cx - 2, cy + 2, F.Statue); w.SetFeat(cx + 2, cy + 2, F.Statue);
            // four slender towers where the avenues meet the wall
            foreach (var (bx, by) in new[] { (cx - R + 2, cy - 2), (cx + R - 5, cy - 2), (cx - 2, cy - R + 2), (cx - 2, cy + R - 5) })
            {
                Building(w, rng, bx, by, 4, 4, F.WallStone, T.FloorStone, 2);
                PutIfEmpty(w, bx + 1, by - 1, F.Banner);
            }
            // garden quarters: silverboughs, flowers, lanterns
            for (int k = 0; k < 14; k++)
            {
                int x = cx + rng.Range(-R + 3, R - 2), y = cy + rng.Range(-R + 3, R - 2);
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) > (R - 3) * (R - 3)) continue;
                if (w.Ter(x, y) == T.Meadow) PutIfEmpty(w, x, y, k % 3 == 0 ? F.FeyTree : k % 3 == 1 ? F.Flowers : F.Lantern);
            }
            Sprinkle(w, rng, cx, cy, R - 3, F.HighElf, 11 + rng.Next(4));
            PutNear(w, rng, cx + 3, cy + 3, F.Wizard);
            w.Reserve(cx, cy, R + 5);
            w.AddPoi("elf city", name, cx, cy,
                "White avenues under silverbough trees. The wall is low; the watchers are not worried.");
            Claim(w, cx, cy, $"The Gardens of {name}");

            // satellite: a moon-well in the nearest woods
            var (mx, my) = FindRing(w, rng, cx, cy, 24, 44, (ax, ay) =>
            {
                byte tt = w.Ter(ax, ay);
                return (tt == T.Forest || tt == T.DenseForest) && LandClear(w, ax, ay, 4);
            });
            if (mx >= 0)
            {
                w.SetFeat(mx, my, F.Fountain);
                Ring(w, rng, mx, my, 3f, F.FeyTree, 7, 0.15f);
                Sprinkle(w, rng, mx, my, 3, F.Wisp, 2);
                w.Reserve(mx, my, 6);
                w.AddPoi("moon-well", $"Moon-well of {name}", mx, my,
                    "Still water that holds the moon's face even at noon.");
            }
            // two sentinel posts on the approaches
            for (int k = 0; k < 2; k++)
            {
                var (px, py) = FindRing(w, rng, cx, cy, 22, 34, (ax, ay) => LandClear(w, ax, ay, 3));
                if (px < 0) continue;
                Building(w, rng, px - 1, py - 1, 3, 3, F.WallStone, T.FloorStone, 2);
                PutIfEmpty(w, px, py - 2, F.Lantern);
                PutNear(w, rng, px, py, F.HighElf);
                w.Reserve(px, py, 4);
                w.AddPoi("sentinel post", $"{name} Outwatch", px, py, "An elf on a white platform, watching the road without blinking.");
            }
            return;
        }
    }

    // ------------------------------------------------------------- wood elves

    /// No clearing, no wall: homes up in the canopy, lanterns in the boughs,
    /// paths you'd miss unless you knew. Three linked villages in deep woods.
    private static void WoodElfWeald(World w, Rng rng)
    {
        for (int tries = 0; tries < 6000; tries++)
        {
            int cx = rng.Range(40, W - 40), cy = rng.Range(40, H - 40);
            int wood = 0, tot = 0;
            for (int dy = -10; dy <= 10; dy += 2)
                for (int dx = -10; dx <= 10; dx += 2)
                {
                    tot++;
                    byte t = w.Ter(cx + dx, cy + dy);
                    if (t == T.Forest || t == T.DenseForest) wood++;
                }
            if (wood < tot * 4 / 5 || w.IsReserved(cx, cy) || !FitsRegion(cx, cy, 10)) continue;

            string name = Names.Elvish(rng);
            var pts = new List<(int x, int y)>();
            void Village(int vx, int vy, bool first)
            {
                int homes = 0;
                for (int k = 0; k < 40 && homes < 6; k++)
                {
                    int x = vx + rng.Range(-6, 7), y = vy + rng.Range(-6, 7);
                    if (!World.In(x, y)) continue;
                    byte t = w.Ter(x, y);
                    if (t != T.Forest && t != T.DenseForest) continue;
                    w.SetFeat(x, y, F.TreeHome); homes++;
                    if (homes % 2 == 0) PutNear(w, rng, x, y, F.Lantern);
                }
                Sprinkle(w, rng, vx, vy, 5, F.WoodElf, 4 + rng.Next(3));
                PutNear(w, rng, vx, vy, F.Herbs);
                w.Reserve(vx, vy, 9);
                w.AddPoi("canopy village", first ? name : Names.Elvish(rng), vx, vy,
                    first ? "The heart of the weald: homes high in the boughs, a hundred eyes above."
                          : $"An outlying canopy village of {name}. The paths below are swept of tracks.");
                pts.Add((vx, vy));
            }
            Village(cx, cy, true);
            for (int k = 0; k < 2; k++)
            {
                var from = pts[rng.Next(pts.Count)];
                var (vx, vy) = FindRing(w, rng, from.x, from.y, 22, 36, (ax, ay) =>
                {
                    byte t = w.Ter(ax, ay);
                    return (t == T.Forest || t == T.DenseForest) && !w.IsReserved(ax, ay) && FitsRegion(ax, ay, 10);
                });
                if (vx < 0) continue;
                Village(vx, vy, false);
                SceneTrail(w, from.x, from.y, vx, vy, 0.3f);
            }
            // satellite: a hunting platform off in the dark trees
            var (hx, hy) = FindRing(w, rng, cx, cy, 18, 30, (ax, ay) =>
            {
                byte t = w.Ter(ax, ay);
                return (t == T.Forest || t == T.DenseForest) && !w.IsReserved(ax, ay);
            });
            if (hx >= 0)
            {
                w.SetFeat(hx, hy, F.TreeHome);
                PutNear(w, rng, hx, hy, F.WoodElf);
                PutNear(w, rng, hx, hy, F.Bones);
                w.Reserve(hx, hy, 4);
                w.AddPoi("hunting platform", $"{name} Stand", hx, hy, "A shooting platform over the deer-run. Fresh fletching on the ground.");
            }
            Claim(w, cx, cy, $"The Hidden Weald of {name}");
            return;
        }
    }

    // --------------------------------------------------------------- gnomes

    /// A hidden glade deep in the woods: the gnomes keep a thick belt of
    /// forest grown around a meadow clearing with a lily pond, burrow-mounds
    /// ringing the water, and exactly one dotted path out through the trees.
    private static void GnomeGlade(World w, Rng rng)
    {
        const int gladeR = 8, woodR = 18;
        for (int tries = 0; tries < 14000; tries++)
        {
            int cx = rng.Range(40, W - 40), cy = rng.Range(40, H - 40);
            byte t = w.Ter(cx, cy);
            if (t != T.Meadow && t != T.Grass && t != T.Forest && t != T.DenseForest) continue;
            if (!LandClear(w, cx, cy, gladeR + 2) || !FitsRegion(cx, cy, woodR + 2)) continue;
            // anchor in genuinely wooded country (demands soften if the seed is stingy)
            int wood = 0, tot = 0;
            for (int dy = -woodR; dy <= woodR; dy += 3)
                for (int dx = -woodR; dx <= woodR; dx += 3)
                {
                    byte tt = w.Ter(Math.Clamp(cx + dx, 0, W - 1), Math.Clamp(cy + dy, 0, H - 1));
                    tot++; if (tt == T.Forest || tt == T.DenseForest || tt == T.Taiga) wood++;
                }
            if (wood * 100 < tot * (tries < 9000 ? 35 : 12)) continue;

            string name = Names.Gnomish(rng);

            // the seclusion itself: a thick ragged belt of deep forest
            for (int y = cy - woodR - 2; y <= cy + woodR + 2; y++)
                for (int x = cx - woodR - 2; x <= cx + woodR + 2; x++)
                {
                    if (!World.In(x, y)) continue;
                    float d = MathF.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    float edge = woodR + Rng.Hash((ulong)x, (ulong)y) % 5 - 2f;   // ragged rim
                    if (d <= gladeR || d > edge) continue;
                    if (w.IsWater(x, y) || w.IsStructure(x, y) || w.IsReserved(x, y)) continue;
                    if ((w.Flags[y * W + x] & (2 | 16)) != 0) continue;           // roads, rivers
                    byte tt = w.Ter(x, y);
                    if (tt == T.Mountain || tt == T.Alpine || tt == T.Scree || tt == T.Sand || tt == T.Snow) continue;
                    w.SetTer(x, y, d < woodR - 4 ? T.DenseForest : T.Forest);
                }

            // the clearing: soft meadow with a ragged treeline
            for (int y = cy - gladeR; y <= cy + gladeR; y++)
                for (int x = cx - gladeR; x <= cx + gladeR; x++)
                {
                    float d = MathF.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    if (d > gladeR - Rng.Hash((ulong)x, (ulong)(y + 7)) % 3) continue;
                    w.SetTer(x, y, T.Meadow); w.SetFeat(x, y, F.None);
                }

            // a small pond, off-centre, fringed with reeds and lilypads
            int px = cx + 2, py = cy + 1;
            for (int y = py - 4; y <= py + 4; y++)
                for (int x = px - 4; x <= px + 4; x++)
                {
                    float d = MathF.Sqrt((x - px) * (x - px) + (y - py) * (y - py));
                    float r = 2.4f + Rng.Hash((ulong)(x * 3), (ulong)(y * 5)) % 10 * 0.12f;
                    if (d > r) continue;
                    w.SetTer(x, y, T.Lake); w.SetFeat(x, y, F.None); w.Flag(x, y, 1);
                }
            bool Shore(int x, int y) => w.IsWater(x + 1, y) || w.IsWater(x - 1, y) || w.IsWater(x, y + 1) || w.IsWater(x, y - 1);
            for (int y = py - 5; y <= py + 5; y++)
                for (int x = px - 5; x <= px + 5; x++)
                {
                    if (!World.In(x, y)) continue;
                    ulong h = Rng.Hash((ulong)(x + 11), (ulong)(y + 23));
                    if (w.IsWater(x, y)) { if (h % 7 == 0) w.SetFeat(x, y, F.Lilypad); }
                    else if (w.Feature[y * W + x] == F.None && Shore(x, y) && h % 3 == 0) w.SetFeat(x, y, F.Reeds);
                }
            if (!w.IsWater(px - 4, py)) w.SetFeat(px - 4, py, F.Dock);
            if (w.IsWater(px - 2, py)) w.SetFeat(px - 2, py, F.Boat);

            // burrow-mounds ring the pond, doors toward the water
            int mounds = 6 + rng.Next(3);
            for (int k = 0; k < mounds; k++)
            {
                double a = Math.PI * 2 * k / mounds + rng.Double() * 0.4;
                int mx = px + (int)(Math.Cos(a) * 6), my = py + (int)(Math.Sin(a) * 5);
                if (!World.In(mx - 1, my - 1) || !World.In(mx + 1, my + 1)) continue;
                for (int yy = my - 1; yy <= my; yy++)
                    for (int xx = mx - 1; xx <= mx + 1; xx++)
                        if (!w.IsWater(xx, yy))
                        { w.SetTer(xx, yy, T.Hills); w.SetFeat(xx, yy, F.None); w.Flag(xx, yy, 4); }
                int doorY = my < py ? my + 1 : my - 2;
                if (World.In(mx, doorY) && !w.IsWater(mx, doorY) && !w.IsStructure(mx, doorY))
                    w.SetFeat(mx, doorY, F.BurrowDoor);
                if (rng.Chance(0.5f)) w.SetFeat(mx, my - 1, F.Embers);
            }

            // the shared vegetable patch goes wherever the meadow stayed open
            for (int attempt = 0; attempt < 24; attempt++)
            {
                int ax = cx + rng.Range(-7, 2), ay = cy + rng.Range(-7, 2);
                bool open = true;
                for (int yy = ay; yy <= ay + 1 && open; yy++)
                    for (int xx = ax; xx <= ax + 2 && open; xx++)
                        if (!World.In(xx, yy) || w.Ter(xx, yy) != T.Meadow) open = false;
                if (!open) continue;
                for (int yy = ay; yy <= ay + 1; yy++)
                    for (int xx = ax; xx <= ax + 2; xx++)
                    { w.SetTer(xx, yy, T.Farmland); w.SetFeat(xx, yy, F.Crops); }
                PutNear(w, rng, ax - 1, ay + 1, F.Well);
                break;
            }

            // the clutter of small lives
            Sprinkle(w, rng, px, py, 6, F.Lantern, 4);
            Sprinkle(w, rng, cx, cy, 8, F.GlowShroom, 4);
            Sprinkle(w, rng, cx, cy, 8, F.Beehive, 2);
            Sprinkle(w, rng, cx, cy, 7, F.Gnome, 7 + rng.Next(3));
            Sprinkle(w, rng, cx, cy, 8, F.Rabbit, 5);
            Sprinkle(w, rng, cx, cy, 8, F.Flowers, 6);
            // and the quiet of the woods around them
            for (int k = 0; k < 6; k++)
            {
                var (ax, ay) = FindRing(w, rng, cx, cy, gladeR + 3, woodR - 2,
                    (qx, qy) => !w.IsWater(qx, qy) && !w.IsStructure(qx, qy) && w.Feature[qy * W + qx] == F.None);
                if (ax >= 0) w.SetFeat(ax, ay, k < 2 ? F.Deer : k < 4 ? F.BerryBush : F.GlowShroom);
            }

            // exactly one way in: a dotted footpath out through the trees
            double ta = rng.Double() * Math.PI * 2;
            SceneTrail(w, cx + (int)(Math.Cos(ta) * 3), cy + (int)(Math.Sin(ta) * 3),
                cx + (int)(Math.Cos(ta) * (woodR + 7)), cy + (int)(Math.Sin(ta) * (woodR + 7)), 0.55f);
            int lx = cx + (int)(Math.Cos(ta) * (gladeR + 1)), ly = cy + (int)(Math.Sin(ta) * (gladeR + 1));
            PutIfEmpty(w, lx, ly, F.Lantern);

            w.Reserve(cx, cy, woodR);
            w.AddPoi("gnome glade", $"{name} Glade", cx, cy,
                "A pond deep in close-grown woods, round doors in the hills around it. One path in, and the gnomes like it that way.");
            Claim(w, cx, cy, $"The {name} Dells");

            // satellite: the root cellar dug a bit too deep, hidden in the belt
            var (sx, sy) = FindRing(w, rng, cx, cy, gladeR + 3, woodR - 2,
                (qx, qy) => !w.IsWater(qx, qy) && !w.IsStructure(qx, qy) && w.Feature[qy * W + qx] == F.None);
            if (sx >= 0)
            {
                w.SetFeat(sx, sy, F.CaveMouth);
                PutNear(w, rng, sx, sy, F.Barrel);
                Sprinkle(w, rng, sx, sy, 2, F.Mushroom, 3);
                w.AddPoi("root cellar", $"{name} Deep-Cellar", sx, sy,
                    "A gnomish cellar under the trees. The shelves near the door are neat; the far dark is not discussed.");
            }
            return;
        }
    }

    // ------------------------------------------------------------ lizardfolk

    /// A sun-baked city by the water: adobe courts, a stepped ziggurat, carved
    /// totems, crocodile pens, and lizardfolk basking on the shore.
    private static void LizardfolkCity(World w, Rng rng)
    {
        for (int tries = 0; tries < 8000; tries++)
        {
            int cx = rng.Range(40, W - 40), cy = rng.Range(40, H - 40);
            byte t = w.Ter(cx, cy);
            if (t != T.Sand && t != T.RockyDesert && t != T.Badlands) continue;
            if (!LandClear(w, cx, cy, 10) || !FitsRegion(cx, cy, 17)) continue;
            bool nearWater = false;
            int wx = 0, wy = 0;
            for (int r = 4; r <= 16 && !nearWater; r += 2)
                for (int k = 0; k < 16 && !nearWater; k++)
                {
                    double a = Math.PI * 2 * k / 16;
                    int x = cx + (int)(Math.Cos(a) * r), y = cy + (int)(Math.Sin(a) * r);
                    if (World.In(x, y) && w.IsWater(x, y)) { nearWater = true; wx = x; wy = y; }
                }
            if (!nearWater) continue;

            string name = Names.Lizard(rng);
            const int R = 12;
            for (int y = cy - R; y <= cy + R; y++)
                for (int x = cx - R; x <= cx + R; x++)
                {
                    if (!World.In(x, y) || w.IsWater(x, y)) continue;
                    int dx = x - cx, dy = y - cy;
                    if (dx * dx + dy * dy > R * R) continue;
                    w.SetTer(x, y, T.Adobe);
                    w.SetFeat(x, y, F.None);
                    w.Flag(x, y, 4);
                }
            // stepped ziggurat, stair cut to the south
            for (int step = 0; step < 4; step++)
            {
                int half = 4 - step;
                for (int y = cy - half; y <= cy + half; y++)
                    for (int x = cx - half; x <= cx + half; x++)
                    {
                        if (!World.In(x, y)) continue;
                        bool edge = Math.Abs(x - cx) == half || Math.Abs(y - cy) == half;
                        w.SetTer(x, y, step % 2 == 0 ? T.FloorStone : T.Adobe);
                        w.SetFeat(x, y, edge && x != cx ? F.WallAdobe : F.None);
                    }
            }
            w.SetFeat(cx, cy, F.Altar);
            w.SetFeat(cx - 1, cy, F.Brazier); w.SetFeat(cx + 1, cy, F.Brazier);
            PutIfEmpty(w, cx, cy + 5, F.Lizardfolk);
            // adobe huts around the plaza
            for (int k = 0; k < 7; k++)
            {
                double a = Math.PI * 2 * k / 7 + 0.3;
                int bx = cx + (int)(Math.Cos(a) * 8) - 2, by = cy + (int)(Math.Sin(a) * 8) - 2;
                if (!World.In(bx, by) || w.IsWater(bx, by) || w.IsWater(bx + 4, by + 3)) continue;
                Building(w, rng, bx, by, 4 + rng.Next(2), 4, F.WallAdobe, T.Adobe, rng.Next(4));
            }
            Ring(w, rng, cx, cy, R, F.Totem, 9, 0.2f);
            // the pens and the shore
            var (fx, fy) = (cx + R - 3, cy - R + 3);
            if (LandClear(w, fx, fy, 2))
            {
                for (int d = -2; d <= 2; d++) { PutIfEmpty(w, fx + d, fy - 2, F.Fence); PutIfEmpty(w, fx + d, fy + 2, F.Fence); PutIfEmpty(w, fx - 2, fy + d, F.Fence); PutIfEmpty(w, fx + 2, fy + d, F.Fence); }
                PutIfEmpty(w, fx, fy, F.Croc); PutIfEmpty(w, fx + 1, fy, F.Croc);
            }
            Sprinkle(w, rng, cx, cy, R - 2, F.Lizardfolk, 10 + rng.Next(5));
            // baskers at the waterline
            for (int k = 0; k < 3; k++)
            {
                int bx = wx + rng.Range(-3, 4), by = wy + rng.Range(-3, 4);
                if (World.In(bx, by) && !w.IsWater(bx, by)) PutIfEmpty(w, bx, by, F.Lizardfolk);
            }
            Sprinkle(w, rng, wx, wy, 4, F.Reeds, 5);
            w.Reserve(cx, cy, R + 5);
            w.AddPoi("lizardfolk city", name, cx, cy,
                "Sun-baked courts around a stepped temple. The shore is lined with sleeping shapes that are not asleep.");
            Claim(w, cx, cy, $"The Sun-Courts of {name}");

            // satellites: a hunting totem out in the sand, a reed fishery
            var (sx, sy) = FindRing(w, rng, cx, cy, 20, 34, (ax, ay) =>
            {
                byte tt = w.Ter(ax, ay);
                return (tt == T.Sand || tt == T.RockyDesert || tt == T.Badlands) && LandClear(w, ax, ay, 3);
            });
            if (sx >= 0)
            {
                w.SetFeat(sx, sy, F.Totem);
                Sprinkle(w, rng, sx, sy, 3, F.Bones, 4);
                if (rng.Chance(0.5f)) PutNear(w, rng, sx, sy, F.Scorpion);
                w.Reserve(sx, sy, 4);
                w.AddPoi("hunting totem", $"Totem of {name}", sx, sy, "A kill-tally carved in a dead tree. The count is fresh.");
            }
            var (rx, ry) = FindRing(w, rng, cx, cy, 10, 26, (ax, ay) => !w.IsWater(ax, ay) && !w.IsReserved(ax, ay) &&
                World.In(ax + 1, ay) && w.IsWater(ax + 1, ay));
            if (rx >= 0)
            {
                Sprinkle(w, rng, rx, ry, 3, F.Reeds, 4);
                PutIfEmpty(w, rx, ry, F.Lizardfolk);
                if (World.In(rx + 1, ry)) w.SetFeat(rx + 1, ry, F.Boat);
                w.AddPoi("reed fishery", $"{name} Fishing Reeds", rx, ry, "Woven traps among the reeds, heavy with the morning's catch.");
            }
            return;
        }
    }
}
