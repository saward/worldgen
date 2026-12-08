namespace WorldGen;

/// Stage 5b: wilderness points of interest, then the anti-boring audit —
/// every land region must hold at least two things worth walking to.
public static partial class Gen
{
    private delegate bool PoiDrawer(World w, Rng rng, int x, int y);

    public static void WildPois(World w, Rng rng)
    {
        // A first scatter across the whole map, biome-appropriate.
        Scatter(w, rng, 26, GoblinCamp);
        Scatter(w, rng, 10, OrcFort);
        Scatter(w, rng, 16, BanditCamp);
        Scatter(w, rng, 34, CaveEntrance);
        Scatter(w, rng, 14, RuinedKeep);
        Scatter(w, rng, 16, RuinedTower);
        Scatter(w, rng, 10, AncientTemple);
        Scatter(w, rng, 14, Barrow);
        Scatter(w, rng, 14, StoneCircle);
        Scatter(w, rng, 8, DruidGrove);
        Scatter(w, rng, 8, WitchHut);
        Scatter(w, rng, 6, WizardTower);
        Scatter(w, rng, 10, HermitCamp);
        Scatter(w, rng, 8, Battlefield);
        Scatter(w, rng, 12, WolfDen);
        Scatter(w, rng, 10, SpiderNest);
        Scatter(w, rng, 6, DragonLair);
        Scatter(w, rng, 10, Oasis);
        Scatter(w, rng, 12, Shipwreck);
        Scatter(w, rng, 8, Lighthouse);
        Scatter(w, rng, 10, Mine);
        Scatter(w, rng, 8, PixieRing);
        Scatter(w, rng, 10, CrystalGrove);
        Scatter(w, rng, 10, Graveyard);
        Scatter(w, rng, 6, Obelisk);
        Scatter(w, rng, 14, CampsiteRuin);
    }

    private static void Scatter(World w, Rng rng, int count, PoiDrawer drawer)
    {
        int placed = 0, tries = 0;
        while (placed < count && tries++ < count * 300)
        {
            int x = rng.Range(12, W - 12), y = rng.Range(12, H - 12);
            if (w.IsReserved(x, y)) continue;
            if (drawer(w, rng, x, y)) placed++;
        }
    }

    /// The guarantee: audit all 400 regions; land regions get topped up to 2+
    /// POIs, ocean regions to 1+ (wrecks, islets, leviathans).
    public static void GuaranteeDensity(World w, Rng rng)
    {
        var counts = new int[World.RegionsX * World.RegionsY];
        foreach (var p in w.Pois)
            counts[(p.Y / World.RegionSize) * World.RegionsX + (p.X / World.RegionSize)]++;

        var landFillers = new PoiDrawer[] { CaveEntrance, RuinedTower, Barrow, StoneCircle, GoblinCamp, BanditCamp, WolfDen, HermitCamp, CampsiteRuin, Graveyard, StandingStoneRow, Battlefield };
        for (int ry = 0; ry < World.RegionsY; ry++)
            for (int rx = 0; rx < World.RegionsX; rx++)
            {
                int ri = ry * World.RegionsX + rx;
                int x0 = rx * World.RegionSize, y0 = ry * World.RegionSize;

                int landTiles = 0;
                for (int sy = 0; sy < World.RegionSize; sy += 7)
                    for (int sx = 0; sx < World.RegionSize; sx += 7)
                        if (!w.IsWater(x0 + sx, y0 + sy)) landTiles++;
                bool mostlyLand = landTiles > 60;
                int want = mostlyLand ? 2 : 1;

                int guard = 0;
                while (counts[ri] < want && guard++ < 300)
                {
                    int x = x0 + 10 + rng.Next(World.RegionSize - 20);
                    int y = y0 + 10 + rng.Next(World.RegionSize - 20);
                    if (w.IsReserved(x, y)) continue;
                    bool ok = mostlyLand
                        ? rng.Pick(landFillers)(w, rng, x, y)
                        : (Shipwreck(w, rng, x, y) || Islet(w, rng, x, y) || Leviathan(w, rng, x, y));
                    if (ok) counts[ri]++;
                }
            }
    }

    // ------------------------------------------------------------ helpers

    private static bool LandClear(World w, int x, int y, int r)
    {
        if (!World.In(x - r, y - r) || !World.In(x + r, y + r)) return false;
        for (int dy = -r; dy <= r; dy++)
            for (int dx = -r; dx <= r; dx++)
                if (w.IsWater(x + dx, y + dy) || w.IsStructure(x + dx, y + dy) || w.IsReserved(x + dx, y + dy)) return false;
        return true;
    }

    private static void Ring(World w, Rng rng, int cx, int cy, float r, ushort f, int n, float gapChance = 0f)
    {
        for (int k = 0; k < n; k++)
        {
            if (rng.Chance(gapChance)) continue;
            double a = Math.PI * 2 * k / n;
            int x = cx + (int)Math.Round(Math.Cos(a) * r), y = cy + (int)Math.Round(Math.Sin(a) * r);
            if (World.In(x, y) && !w.IsWater(x, y)) w.SetFeat(x, y, f);
        }
    }

    private static void Sprinkle(World w, Rng rng, int cx, int cy, int r, ushort f, int n)
    {
        for (int k = 0; k < n * 4 && n > 0; k++)
        {
            int x = cx + rng.Range(-r, r + 1), y = cy + rng.Range(-r, r + 1);
            if (World.In(x, y) && !w.IsWater(x, y) && w.Feat(x, y) == F.None) { w.SetFeat(x, y, f); n--; }
        }
    }

    // ------------------------------------------------------------ hostile camps

    private static bool GoblinCamp(World w, Rng rng, int x, int y)
    {
        if (!LandClear(w, x, y, 7)) return false;
        byte t = w.Ter(x, y);
        if (t == T.Snow || t == T.Ice || t == T.Lava) return false;
        for (int dy = -5; dy <= 5; dy++)
            for (int dx = -5; dx <= 5; dx++)
                if (dx * dx + dy * dy <= 25 && World.In(x + dx, y + dy))
                { w.SetTer(x + dx, y + dy, T.Courtyard); w.SetFeat(x + dx, y + dy, F.None); w.Flag(x + dx, y + dy, 4); }
        Ring(w, rng, x, y, 5.2f, F.Palisade, 22, 0.18f);
        w.SetFeat(x, y, F.Campfire);
        Sprinkle(w, rng, x, y, 4, F.Tent, 3 + rng.Next(3));
        Sprinkle(w, rng, x, y, 4, F.Goblin, 4 + rng.Next(4));
        w.SetFeat(x + 1, y, F.GoblinChief);
        Sprinkle(w, rng, x, y, 4, F.Bones, 2);
        if (rng.Chance(0.3f)) Sprinkle(w, rng, x, y, 3, F.Treasure, 1);
        w.Reserve(x, y, 10);
        w.AddPoi("goblin camp", $"Camp {Names.Goblin(rng)}", x, y, "Crooked tents behind a spiked palisade. Something is cooking.");
        return true;
    }

    private static bool OrcFort(World w, Rng rng, int x, int y)
    {
        if (!LandClear(w, x, y, 8)) return false;
        byte t = w.Ter(x, y);
        if (t == T.Snow || t == T.Ice) return false;
        for (int dy = -6; dy <= 6; dy++)
            for (int dx = -6; dx <= 6; dx++)
                if (World.In(x + dx, y + dy))
                { w.SetTer(x + dx, y + dy, T.Courtyard); w.SetFeat(x + dx, y + dy, F.None); w.Flag(x + dx, y + dy, 4); }
        for (int d = -6; d <= 6; d++)
        {
            w.SetFeat(x + d, y - 6, F.WallWood); w.SetFeat(x + d, y + 6, F.WallWood);
            w.SetFeat(x - 6, y + d, F.WallWood); w.SetFeat(x + 6, y + d, F.WallWood);
        }
        w.SetFeat(x, y + 6, F.Gate);
        w.SetFeat(x, y, F.Banner);
        w.SetFeat(x - 1, y - 1, F.Campfire);
        Sprinkle(w, rng, x, y, 4, F.Orc, 4 + rng.Next(3));
        w.SetFeat(x + 2, y - 2, F.OrcBrute);
        Sprinkle(w, rng, x, y, 4, F.Tent, 2);
        Sprinkle(w, rng, x, y, 5, F.Bones, 3);
        w.Reserve(x, y, 11);
        w.AddPoi("orc fort", $"Fort {Names.Goblin(rng)}", x, y, "A timber fort flying a crude banner. Drums within.");
        return true;
    }

    private static bool BanditCamp(World w, Rng rng, int x, int y)
    {
        if (!LandClear(w, x, y, 5)) return false;
        byte t = w.Ter(x, y);
        if (t != T.Forest && t != T.DenseForest && t != T.Shrubland && t != T.Hills && t != T.Grass) return false;
        w.SetFeat(x, y, F.Campfire);
        Sprinkle(w, rng, x, y, 3, F.Tent, 2 + rng.Next(2));
        Sprinkle(w, rng, x, y, 3, F.Bandit, 3 + rng.Next(3));
        Sprinkle(w, rng, x, y, 3, F.Crate, 1 + rng.Next(2));
        if (rng.Chance(0.4f)) Sprinkle(w, rng, x, y, 3, F.Treasure, 1);
        if (rng.Chance(0.25f)) w.SetFeat(x + 2, y + 2, F.Gallows);
        w.Reserve(x, y, 8);
        w.AddPoi("bandit camp", $"{Names.Adjective(rng)} Dagger Camp", x, y, "Stolen goods under guard; eyes on the road.");
        return true;
    }

    // ------------------------------------------------------------ caves & mines

    private static bool CaveEntrance(World w, Rng rng, int x, int y)
    {
        byte t = w.Ter(x, y);
        bool hilly = t == T.Hills || t == T.Mountain || t == T.Scree || t == T.Alpine || t == T.Badlands;
        if (!hilly || w.IsReserved(x, y) || w.IsStructure(x, y)) return false;
        for (int dy = -2; dy <= 2; dy++)
            for (int dx = -2; dx <= 2; dx++)
                if (World.In(x + dx, y + dy) && dx * dx + dy * dy <= 4 && !w.IsWater(x + dx, y + dy))
                { w.SetTer(x + dx, y + dy, T.CaveFloor); w.SetFeat(x + dx, y + dy, F.None); }
        w.SetFeat(x, y, F.CaveMouth);

        int kind = rng.Next(6);
        string name, desc;
        switch (kind)
        {
            case 0:
                w.SetFeat(x + 1, y + 1, F.Bear); Sprinkle(w, rng, x, y, 2, F.Bones, 2);
                name = $"{Names.Adjective(rng)} Bear Cave"; desc = "Claw-marks score the stone. Deep breathing inside."; break;
            case 1:
                Sprinkle(w, rng, x, y, 2, F.Goblin, 3); w.SetFeat(x - 1, y + 1, F.Campfire);
                name = $"Warren of {Names.Goblin(rng)}"; desc = "Goblin skulkers watch from the dark."; break;
            case 2:
                Sprinkle(w, rng, x, y, 2, F.Bat, 3);
                name = $"{Names.Adjective(rng)} Hollow"; desc = "The ceiling stirs with wings."; break;
            case 3:
                Sprinkle(w, rng, x, y, 2, F.Webs, 3); w.SetFeat(x + 1, y - 1, F.Spider);
                name = $"{Names.Adjective(rng)} Spinneret"; desc = "Webs thick as sailcloth."; break;
            case 4:
                Sprinkle(w, rng, x, y, 2, F.Crystal, 3); if (rng.Chance(0.3f)) w.SetFeat(x + 1, y + 1, F.Golem);
                name = $"{Names.Adjective(rng)} Geode"; desc = "Crystal light spills from the mouth."; break;
            default:
                Sprinkle(w, rng, x, y, 2, F.Mushroom, 2); if (rng.Chance(0.4f)) Sprinkle(w, rng, x, y, 2, F.Treasure, 1);
                name = $"{Names.Adjective(rng)} Cave"; desc = "Cold air flows out. It goes deep."; break;
        }
        w.Reserve(x, y, 6);
        w.AddPoi("cave", name, x, y, desc);
        return true;
    }

    private static bool Mine(World w, Rng rng, int x, int y)
    {
        byte t = w.Ter(x, y);
        if (t != T.Hills && t != T.Mountain && t != T.Scree && t != T.Badlands) return false;
        if (w.IsReserved(x, y)) return false;
        w.SetFeat(x, y, F.MineMouth);
        Sprinkle(w, rng, x, y, 3, F.RockPile, 3);
        w.SetFeat(x + 1, y + 1, F.Cart);
        bool abandoned = rng.Chance(0.5f);
        if (!abandoned) Sprinkle(w, rng, x, y, 3, F.Villager, 2);
        else if (rng.Chance(0.4f)) w.SetFeat(x - 1, y + 1, F.Skeleton);
        w.Reserve(x, y, 6);
        w.AddPoi("mine", $"{Names.Town(rng)} Mine", x, y, abandoned ? "Timbers rotted; the shaft yawns open." : "Pick-strokes echo up the shaft.");
        return true;
    }

    // ------------------------------------------------------------ ruins

    private static bool RuinedKeep(World w, Rng rng, int x, int y)
    {
        if (!LandClear(w, x, y, 9)) return false;
        int rw = 6 + rng.Next(3), rh = 5 + rng.Next(3);
        for (int yy = y - rh; yy <= y + rh; yy++)
            for (int xx = x - rw; xx <= x + rw; xx++)
            {
                if (!World.In(xx, yy)) continue;
                bool edge = Math.Abs(xx - x) == rw || Math.Abs(yy - y) == rh;
                w.SetTer(xx, yy, rng.Chance(0.6f) ? T.FloorStone : T.Grass);
                w.SetFeat(xx, yy, F.None);
                w.Flag(xx, yy, 4);
                if (edge) w.SetFeat(xx, yy, rng.Chance(0.55f) ? F.WallRuin : (rng.Chance(0.5f) ? F.Rubble : F.None));
            }
        // Inner broken hall
        for (int d = -2; d <= 2; d++)
        {
            if (rng.Chance(0.7f)) w.SetFeat(x + d, y - 2, F.WallRuin);
            if (rng.Chance(0.7f)) w.SetFeat(x + d, y + 2, F.WallRuin);
        }
        Sprinkle(w, rng, x, y, rw - 1, F.Rubble, 5);
        Sprinkle(w, rng, x, y, rw - 1, F.Skeleton, rng.Next(3));
        if (rng.Chance(0.35f)) { Sprinkle(w, rng, x, y, 3, F.Bandit, 3); w.SetFeat(x, y, F.Campfire); }
        if (rng.Chance(0.3f)) Sprinkle(w, rng, x, y, 3, F.Treasure, 1);
        w.Reserve(x, y, 12);
        w.AddPoi("ruined keep", $"Keep of {Names.Figure(rng)}", x, y, "Walls breached long ago; crows keep the battlements now.");
        return true;
    }

    private static bool RuinedTower(World w, Rng rng, int x, int y)
    {
        if (!LandClear(w, x, y, 4)) return false;
        for (int dy = -2; dy <= 2; dy++)
            for (int dx = -2; dx <= 2; dx++)
            {
                if (!World.In(x + dx, y + dy)) continue;
                bool edge = Math.Abs(dx) == 2 || Math.Abs(dy) == 2;
                w.SetTer(x + dx, y + dy, T.FloorStone);
                w.SetFeat(x + dx, y + dy, edge && rng.Chance(0.6f) ? F.WallRuin : F.None);
                w.Flag(x + dx, y + dy, 4);
            }
        Sprinkle(w, rng, x, y, 2, F.Rubble, 3);
        if (rng.Chance(0.3f)) w.SetFeat(x, y, F.Skeleton);
        if (rng.Chance(0.25f)) w.SetFeat(x + 1, y, F.Treasure);
        w.Reserve(x, y, 6);
        w.AddPoi("ruin", $"{Names.Adjective(rng)} Tower", x, y, "A snapped tooth of masonry against the sky.");
        return true;
    }

    private static bool AncientTemple(World w, Rng rng, int x, int y)
    {
        if (!LandClear(w, x, y, 7)) return false;
        for (int dy = -4; dy <= 4; dy++)
            for (int dx = -5; dx <= 5; dx++)
                if (World.In(x + dx, y + dy))
                { w.SetTer(x + dx, y + dy, T.FloorStone); w.SetFeat(x + dx, y + dy, F.None); w.Flag(x + dx, y + dy, 4); }
        for (int c = -4; c <= 4; c += 2)
        {
            w.SetFeat(x + c, y - 3, rng.Chance(0.75f) ? F.Column : F.Rubble);
            w.SetFeat(x + c, y + 3, rng.Chance(0.75f) ? F.Column : F.Rubble);
        }
        w.SetFeat(x, y, rng.Chance(0.3f) ? F.DarkAltar : F.Altar);
        w.SetFeat(x - 2, y, F.Statue);
        w.SetFeat(x + 2, y, rng.Chance(0.6f) ? F.Statue : F.Rubble);
        if (rng.Chance(0.3f)) w.SetFeat(x, y + 1, F.Skeleton);
        if (rng.Chance(0.3f)) w.SetFeat(x + 1, y - 1, F.Treasure);
        w.Reserve(x, y, 9);
        w.AddPoi("temple ruin", $"Temple of {Names.Figure(rng)}", x, y, "Fallen columns; an altar nothing has touched in centuries.");
        return true;
    }

    private static bool Barrow(World w, Rng rng, int x, int y)
    {
        if (!LandClear(w, x, y, 4)) return false;
        byte t = w.Ter(x, y);
        if (t == T.Sand || t == T.Jungle) return false;
        for (int dy = -3; dy <= 3; dy++)
            for (int dx = -3; dx <= 3; dx++)
                if (World.In(x + dx, y + dy) && dx * dx + dy * dy <= 9)
                { w.SetTer(x + dx, y + dy, T.Hills); w.SetFeat(x + dx, y + dy, F.None); w.Flag(x + dx, y + dy, 4); }
        w.SetFeat(x, y + 2, F.CaveMouth);
        Ring(w, rng, x, y, 3.2f, F.StandingStone, 7, 0.25f);
        if (rng.Chance(0.4f)) w.SetFeat(x, y + 3, F.Skeleton);
        w.Reserve(x, y, 6);
        w.AddPoi("barrow", $"Barrow of {Names.Figure(rng)}", x, y, "A grass-grown mound with a black doorway.");
        return true;
    }

    private static bool StoneCircle(World w, Rng rng, int x, int y)
    {
        if (!LandClear(w, x, y, 5)) return false;
        if (w.IsWater(x, y)) return false;
        Ring(w, rng, x, y, 4f, F.StandingStone, 8, 0.12f);
        w.SetFeat(x, y, rng.Chance(0.5f) ? F.Altar : F.None);
        if (rng.Chance(0.25f)) w.SetFeat(x + 1, y + 1, F.Wisp);
        w.Reserve(x, y, 7);
        w.AddPoi("stone circle", $"The {Names.Adjective(rng)} Stones", x, y, "Monoliths older than any kingdom, still counting the stars.");
        return true;
    }

    private static bool StandingStoneRow(World w, Rng rng, int x, int y)
    {
        if (!LandClear(w, x, y, 5)) return false;
        int dx = rng.Chance(0.5f) ? 1 : 0, dy = dx == 1 ? 0 : 1;
        for (int k = -3; k <= 3; k++)
            if (World.In(x + dx * k * 2, y + dy * k * 2) && rng.Chance(0.85f))
                w.SetFeat(x + dx * k * 2, y + dy * k * 2, F.StandingStone);
        w.Reserve(x, y, 7);
        w.AddPoi("stone row", $"The {Names.Adjective(rng)} Procession", x, y, "A line of stones marching toward something long gone.");
        return true;
    }

    private static bool Obelisk(World w, Rng rng, int x, int y)
    {
        if (!LandClear(w, x, y, 3)) return false;
        w.SetFeat(x, y, F.Obelisk);
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                if ((dx != 0 || dy != 0) && World.In(x + dx, y + dy))
                    w.SetTer(x + dx, y + dy, T.FloorStone);
        if (rng.Chance(0.3f)) w.SetFeat(x + 1, y + 1, F.Raven);
        w.Reserve(x, y, 4);
        w.AddPoi("obelisk", $"The {Names.Adjective(rng)} Needle", x, y, "Black stone carved in a script no one reads.");
        return true;
    }

    private static bool Graveyard(World w, Rng rng, int x, int y)
    {
        if (!LandClear(w, x, y, 5)) return false;
        byte t = w.Ter(x, y);
        if (t == T.Sand || t == T.Mountain) return false;
        for (int gy = -3; gy <= 3; gy += 2)
            for (int gx = -4; gx <= 4; gx += 2)
                if (World.In(x + gx, y + gy) && rng.Chance(0.75f))
                    w.SetFeat(x + gx, y + gy, F.Gravestone);
        if (rng.Chance(0.4f)) w.SetFeat(x, y, F.Ghoul);
        if (rng.Chance(0.3f)) w.SetFeat(x + 1, y, F.Raven);
        w.Reserve(x, y, 7);
        w.AddPoi("graveyard", $"{Names.Town(rng)} Graves", x, y, "Leaning stones. Some of the earth looks disturbed.");
        return true;
    }

    private static bool CampsiteRuin(World w, Rng rng, int x, int y)
    {
        if (!LandClear(w, x, y, 3)) return false;
        w.SetFeat(x, y, F.Embers);
        if (rng.Chance(0.6f)) w.SetFeat(x + 1, y, F.Tent);
        if (rng.Chance(0.5f)) w.SetFeat(x - 1, y + 1, F.Crate);
        if (rng.Chance(0.3f)) w.SetFeat(x, y + 1, F.Bones);
        w.Reserve(x, y, 4);
        w.AddPoi("abandoned camp", "Cold Campsite", x, y, "Someone left in a hurry — the fire is still warm.");
        return true;
    }

    private static bool Battlefield(World w, Rng rng, int x, int y)
    {
        if (!LandClear(w, x, y, 6)) return false;
        byte t = w.Ter(x, y);
        if (w.IsWater(x, y) || t == T.Mountain) return false;
        Sprinkle(w, rng, x, y, 5, F.Bones, 8 + rng.Next(6));
        Sprinkle(w, rng, x, y, 5, F.Sword, 3 + rng.Next(3));
        Sprinkle(w, rng, x, y, 5, F.Raven, 2);
        if (rng.Chance(0.5f)) w.SetFeat(x, y, F.Banner);
        if (rng.Chance(0.3f)) Sprinkle(w, rng, x, y, 4, F.Skeleton, 2);
        w.Reserve(x, y, 8);
        w.AddPoi("battlefield", $"Field of {Names.Figure(rng)}", x, y, "Bones and broken iron as far as the furrow runs.");
        return true;
    }

    // ------------------------------------------------------------ magical & fey

    private static bool DruidGrove(World w, Rng rng, int x, int y)
    {
        byte t = w.Ter(x, y);
        if (t != T.Forest && t != T.DenseForest && t != T.Meadow && t != T.FeyGrass) return false;
        if (!LandClear(w, x, y, 6)) return false;
        Ring(w, rng, x, y, 4.5f, F.Oak, 10, 0.1f);
        w.SetFeat(x, y, F.Altar);
        w.SetFeat(x + 1, y, F.Druid);
        if (rng.Chance(0.6f)) w.SetFeat(x - 2, y + 1, F.Deer);
        if (rng.Chance(0.4f)) w.SetFeat(x + 2, y - 2, F.Deer);
        Sprinkle(w, rng, x, y, 4, F.Flowers, 4);
        w.Reserve(x, y, 8);
        w.AddPoi("druid grove", $"Grove of {Names.Elvish(rng)}", x, y, "A hidden circle of oaks; the air tastes green.");
        return true;
    }

    private static bool PixieRing(World w, Rng rng, int x, int y)
    {
        byte t = w.Ter(x, y);
        if (t != T.FeyGrass && t != T.Meadow && t != T.Forest) return false;
        if (!LandClear(w, x, y, 4)) return false;
        Ring(w, rng, x, y, 2.5f, F.Mushroom, 8);
        Sprinkle(w, rng, x, y, 3, F.Pixie, 2 + rng.Next(3));
        if (rng.Chance(0.2f)) w.SetFeat(x, y, F.Unicorn);
        w.Reserve(x, y, 5);
        w.AddPoi("pixie ring", $"{Names.Elvish(rng)} Ring", x, y, "A circle of toadstools. Laughter with no source.");
        return true;
    }

    private static bool CrystalGrove(World w, Rng rng, int x, int y)
    {
        byte t = w.Ter(x, y);
        if (t != T.CrystalFld && t != T.Tundra && t != T.Alpine && t != T.Scree) return false;
        if (w.IsReserved(x, y)) return false;
        Sprinkle(w, rng, x, y, 3, F.Crystal, 5 + rng.Next(4));
        if (rng.Chance(0.4f)) w.SetFeat(x, y, F.Golem);
        w.Reserve(x, y, 5);
        w.AddPoi("crystal growth", $"The {Names.Adjective(rng)} Garden", x, y, "Shards of living crystal, singing in the wind.");
        return true;
    }

    private static bool WitchHut(World w, Rng rng, int x, int y)
    {
        byte t = w.Ter(x, y);
        if (t != T.Swamp && t != T.Marsh && t != T.MushSoil) return false;
        if (!LandClear(w, x, y, 4)) return false;
        Building(w, rng, x - 2, y - 2, 5, 5, F.WallWood, T.FloorWood, 2, (bx, by) =>
        {
            w.SetFeat(bx + 2, by + 2, F.Cauldron);
            w.SetFeat(bx + 1, by + 1, F.Witch);
            w.SetFeat(bx + 3, by + 1, F.Bookshelf);
        });
        Sprinkle(w, rng, x, y, 4, F.Mushroom, 3);
        if (rng.Chance(0.5f)) w.SetFeat(x + 3, y + 3, F.Raven);
        w.Reserve(x, y, 6);
        w.AddPoi("witch hut", $"{Names.Adjective(rng)} Hut", x, y, "A crooked hut on the mire. The chimney smoke moves against the wind.");
        return true;
    }

    private static bool WizardTower(World w, Rng rng, int x, int y)
    {
        if (!LandClear(w, x, y, 5)) return false;
        Building(w, rng, x - 2, y - 2, 5, 5, F.WallStone, T.FloorStone, 2, (bx, by) =>
        {
            w.SetFeat(bx + 2, by + 1, F.Wizard);
            w.SetFeat(bx + 1, by + 2, F.Bookshelf);
            w.SetFeat(bx + 3, by + 2, F.Bookshelf);
            w.SetFeat(bx + 2, by + 3, F.Lantern);
        });
        if (rng.Chance(0.5f)) w.SetFeat(x + 3, y, F.Statue);
        w.Reserve(x, y, 7);
        w.AddPoi("wizard tower", $"Tower of {Names.Elvish(rng)}", x, y, "A lone tower. Light in the top window at all hours.");
        return true;
    }

    private static bool HermitCamp(World w, Rng rng, int x, int y)
    {
        if (!LandClear(w, x, y, 3)) return false;
        w.SetFeat(x, y, F.Tent);
        w.SetFeat(x + 1, y, F.Hermit);
        w.SetFeat(x, y + 1, F.Campfire);
        if (rng.Chance(0.5f)) w.SetFeat(x - 1, y + 1, F.MtnGoat);
        w.Reserve(x, y, 4);
        w.AddPoi("hermitage", $"{Names.Figure(rng)}'s Rest", x, y, "One tent, one fire, one person who wants no visitors.");
        return true;
    }

    // ------------------------------------------------------------ lairs

    private static bool WolfDen(World w, Rng rng, int x, int y)
    {
        byte t = w.Ter(x, y);
        if (t == T.Sand || w.IsWater(x, y) || w.IsReserved(x, y)) return false;
        bool cold = w.Temp[World.Idx(x, y)] < 0.35f;
        w.SetFeat(x, y, F.Boulder);
        Sprinkle(w, rng, x, y, 3, cold ? F.Wolf : F.Wolf, 3 + rng.Next(3));
        Sprinkle(w, rng, x, y, 3, F.Bones, 3);
        w.Reserve(x, y, 5);
        w.AddPoi("wolf den", $"{Names.Adjective(rng)} Den", x, y, "Gnawed bones around a rock hollow.");
        return true;
    }

    private static bool SpiderNest(World w, Rng rng, int x, int y)
    {
        byte t = w.Ter(x, y);
        if (t != T.DenseForest && t != T.Forest && t != T.Jungle && t != T.MushSoil) return false;
        if (w.IsReserved(x, y)) return false;
        Sprinkle(w, rng, x, y, 4, F.Webs, 8 + rng.Next(5));
        Sprinkle(w, rng, x, y, 3, F.Spider, 2 + rng.Next(2));
        Sprinkle(w, rng, x, y, 3, F.Bones, 2);
        w.Reserve(x, y, 6);
        w.AddPoi("spider nest", $"The {Names.Adjective(rng)} Larder", x, y, "Cocooned shapes hang in the canopy. Some still move.");
        return true;
    }

    private static bool DragonLair(World w, Rng rng, int x, int y)
    {
        byte t = w.Ter(x, y);
        bool volcanic = t == T.Ash || t == T.LavaRock || t == T.Scorched;
        bool mountain = t == T.Mountain || t == T.Scree || t == T.Hills;
        if (!volcanic && !mountain) return false;
        if (w.IsReserved(x, y) && !volcanic) return false;
        for (int dy = -4; dy <= 4; dy++)
            for (int dx = -4; dx <= 4; dx++)
                if (World.In(x + dx, y + dy) && dx * dx + dy * dy <= 16 && !w.IsWater(x + dx, y + dy))
                { w.SetTer(x + dx, y + dy, T.Scorched); w.SetFeat(x + dx, y + dy, F.None); }
        w.SetFeat(x, y, F.Dragon);
        Sprinkle(w, rng, x, y, 3, F.Treasure, 3 + rng.Next(3));
        Sprinkle(w, rng, x, y, 3, F.Gem, 2);
        Sprinkle(w, rng, x, y, 4, F.Bones, 5);
        w.Reserve(x, y, 8);
        w.AddPoi("dragon lair", $"Lair of {Names.Goblin(rng)}the {Names.Adjective(rng)}", x, y, "Scorched earth, melted gold, and a vast sleeping shape.");
        return true;
    }

    // ------------------------------------------------------------ desert & coast

    private static bool Oasis(World w, Rng rng, int x, int y)
    {
        byte t = w.Ter(x, y);
        if (t != T.Sand && t != T.RockyDesert) return false;
        if (w.IsReserved(x, y)) return false;
        for (int dy = -2; dy <= 2; dy++)
            for (int dx = -2; dx <= 2; dx++)
                if (World.In(x + dx, y + dy) && dx * dx + dy * dy <= 4)
                { w.SetTer(x + dx, y + dy, T.Lake); w.Flag(x + dx, y + dy, 1); w.SetFeat(x + dx, y + dy, F.None); }
        Ring(w, rng, x, y, 3.4f, F.Palm, 7, 0.2f);
        if (rng.Chance(0.5f)) w.SetFeat(x + 4, y, F.Camel);
        if (rng.Chance(0.4f)) { w.SetFeat(x - 4, y + 1, F.Tent); w.SetFeat(x - 4, y + 2, F.Villager); }
        w.Reserve(x, y, 7);
        w.AddPoi("oasis", $"{Names.Adjective(rng)} Oasis", x, y, "Impossible green water ringed by palms.");
        return true;
    }

    private static bool Shipwreck(World w, Rng rng, int x, int y)
    {
        byte t = w.Ter(x, y);
        if (t != T.Shallows && t != T.Beach && t != T.Ocean) return false;
        if (w.IsReserved(x, y)) return false;
        w.SetFeat(x, y, F.Shipwreck);
        if (World.In(x + 1, y) && rng.Chance(0.6f)) w.SetFeat(x + 1, y, F.Crate);
        if (World.In(x - 1, y + 1) && rng.Chance(0.4f)) w.SetFeat(x - 1, y + 1, F.Barrel);
        if (World.In(x, y + 1) && rng.Chance(0.4f)) w.SetFeat(x, y + 1, F.Treasure);
        if (World.In(x + 1, y + 1) && rng.Chance(0.4f)) w.SetFeat(x + 1, y + 1, F.Crab);
        w.Reserve(x, y, 4);
        w.AddPoi("shipwreck", $"Wreck of the {Names.Adjective(rng)} {Names.Town(rng)}", x, y, "Ribs of a dead ship, picked over by gulls.");
        return true;
    }

    private static bool Lighthouse(World w, Rng rng, int x, int y)
    {
        if (w.IsWater(x, y) || w.IsReserved(x, y)) return false;
        int sea = 0;
        for (int dy = -3; dy <= 3; dy++)
            for (int dx = -3; dx <= 3; dx++)
                if (World.In(x + dx, y + dy) && (w.Ter(x + dx, y + dy) == T.Ocean || w.Ter(x + dx, y + dy) == T.Shallows)) sea++;
        if (sea < 14) return false;
        w.SetFeat(x, y, F.Lighthouse);
        if (World.In(x, y + 1)) w.SetFeat(x, y + 1, F.Door);
        if (rng.Chance(0.6f) && World.In(x + 1, y + 1)) w.SetFeat(x + 1, y + 1, F.Villager);
        w.Reserve(x, y, 5);
        w.AddPoi("lighthouse", $"{Names.Town(rng)} Light", x, y, "A white tower against the grey sea.");
        return true;
    }

    private static bool Islet(World w, Rng rng, int x, int y)
    {
        byte t = w.Ter(x, y);
        if (t != T.Ocean && t != T.DeepOcean) return false;
        int r = 2 + rng.Next(3);
        for (int dy = -r; dy <= r; dy++)
            for (int dx = -r; dx <= r; dx++)
            {
                if (!World.In(x + dx, y + dy) || dx * dx + dy * dy > r * r) continue;
                bool edge = dx * dx + dy * dy > (r - 1) * (r - 1);
                w.SetTer(x + dx, y + dy, edge ? T.Beach : T.Grass);
                w.Unflag(x + dx, y + dy, 1);
            }
        if (rng.Chance(0.7f)) w.SetFeat(x, y, F.Palm);
        switch (rng.Next(4))
        {
            case 0: w.SetFeat(x + 1, y, F.Treasure); break;
            case 1: w.SetFeat(x - 1, y, F.Skeleton); w.SetFeat(x + 1, y, F.Tent); break;
            case 2: w.SetFeat(x + 1, y, F.StandingStone); break;
            default: w.SetFeat(x - 1, y, F.Crab); break;
        }
        w.Reserve(x, y, r + 2);
        w.AddPoi("islet", $"{Names.Adjective(rng)} Islet", x, y, "A speck of land the charts forgot.");
        return true;
    }

    private static bool Leviathan(World w, Rng rng, int x, int y)
    {
        byte t = w.Ter(x, y);
        if (t != T.Ocean && t != T.DeepOcean) return false;
        bool serpent = rng.Chance(0.5f);
        w.SetFeat(x, y, serpent ? F.Serpent : F.Whale);
        w.Reserve(x, y, 3);
        w.AddPoi("sighting", serpent ? "Sea Serpent Sighting" : "Whale Pod", x, y,
            serpent ? "Coils broke the surface here. Sailors won't speak of it." : "Spouts on the horizon.");
        return true;
    }
}
