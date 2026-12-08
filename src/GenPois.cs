namespace WorldGen;

/// Stage 5b: wilderness points of interest, then the anti-boring audit —
/// every land region must hold at least two things worth walking to.
public static partial class Gen
{
    private delegate bool PoiDrawer(World w, Rng rng, int x, int y);

    public static void WildPois(World w, Rng rng)
    {
        // A first scatter across the whole map, biome-appropriate.
        Scatter(w, rng, 40, GoblinCamp);
        Scatter(w, rng, 16, OrcFort);
        Scatter(w, rng, 28, BanditCamp);
        Scatter(w, rng, 64, CaveEntrance);
        Scatter(w, rng, 20, RuinedKeep);
        Scatter(w, rng, 20, MiniRuinPoi);
        Scatter(w, rng, 26, RuinedTower);
        Scatter(w, rng, 14, AncientTemple);
        Scatter(w, rng, 22, Barrow);
        Scatter(w, rng, 20, StoneCircle);
        Scatter(w, rng, 12, DruidGrove);
        Scatter(w, rng, 12, WitchHut);
        Scatter(w, rng, 9, WizardTower);
        Scatter(w, rng, 18, HermitCamp);
        Scatter(w, rng, 12, Battlefield);
        Scatter(w, rng, 24, WolfDen);
        Scatter(w, rng, 30, ForestDen);
        Scatter(w, rng, 18, SpiderNest);
        Scatter(w, rng, 8, DragonLair);
        Scatter(w, rng, 14, Oasis);
        Scatter(w, rng, 18, Shipwreck);
        Scatter(w, rng, 10, Lighthouse);
        Scatter(w, rng, 16, Mine);
        Scatter(w, rng, 14, PixieRing);
        Scatter(w, rng, 14, CrystalGrove);
        Scatter(w, rng, 14, Graveyard);
        Scatter(w, rng, 10, Obelisk);
        Scatter(w, rng, 26, CampsiteRuin);
        Scatter(w, rng, 22, TrapperCamp);
        Scatter(w, rng, 14, CharcoalCamp);
        Scatter(w, rng, 14, Watchtower);
        Scatter(w, rng, 16, FlowerField);
        Scatter(w, rng, 22, Pond);
        Scatter(w, rng, 12, RuinedVillage);
        Scatter(w, rng, 16, StandingStoneRow);
        Scatter(w, rng, 20, SwampRuin);
        Scatter(w, rng, 16, MarshLights);
        Scatter(w, rng, 14, HangingTree);
        Scatter(w, rng, 12, HotSpring);
        Scatter(w, rng, 14, FairyMound);
        Scatter(w, rng, 14, WildOrchard);
        Scatter(w, rng, 20, Wayshrine);
        Scatter(w, rng, 12, DesertRuin);
        Scatter(w, rng, 10, NomadCamp);
        Scatter(w, rng, 10, JungleIdol);
        Scatter(w, rng, 16, LakeBoat);
        Scatter(w, rng, 20, FishShoal);
        // anchors & danger zones
        Scatter(w, rng, 5, RuinedCity);
        Scatter(w, rng, 6, NecroTower);
        Scatter(w, rng, 10, CultistCircle);
        Scatter(w, rng, 10, HarpyRoost);
        Scatter(w, rng, 6, WyvernEyrie);
        Scatter(w, rng, 8, BasiliskRidge);
        Scatter(w, rng, 10, TarPit);
        Scatter(w, rng, 8, GiantSkeleton);
        Scatter(w, rng, 6, FallenStar);
        Scatter(w, rng, 8, PetrifiedForest);
        Scatter(w, rng, 10, AncientCauseway);
        // the worked world: resources & industry (settlement-game hooks)
        Scatter(w, rng, 30, OreVein);
        Scatter(w, rng, 10, Quarry);
        Scatter(w, rng, 14, LoggingCamp);
        Scatter(w, rng, 6, Monastery);
        Scatter(w, rng, 12, Apiary);
        Scatter(w, rng, 16, HerbPatch);
        Scatter(w, rng, 10, Windmill);
        Scatter(w, rng, 8, Watermill);
        Scatter(w, rng, 10, TollGate);
        Scatter(w, rng, 8, SlaverCaravan);
        Scatter(w, rng, 10, MercCamp);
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
    /// POIs, ocean regions to 1+ (wrecks, sightings, rich waters).
    public static void GuaranteeDensity(World w, Rng rng)
    {
        var counts = new int[World.RegionsX * World.RegionsY];
        foreach (var p in w.Pois)
            counts[(p.Y / World.RegionSize) * World.RegionsX + (p.X / World.RegionSize)]++;

        // Everything below fails fast on the wrong biome, so one big pool
        // works: whatever fits this region's ground will stick.
        var landFillers = new PoiDrawer[] {
            CaveEntrance, RuinedTower, Barrow, StoneCircle, GoblinCamp, BanditCamp,
            WolfDen, ForestDen, HermitCamp, CampsiteRuin, Graveyard, StandingStoneRow,
            Battlefield, TrapperCamp, CharcoalCamp, Watchtower, FlowerField, Pond,
            RuinedVillage, Mine, SpiderNest, WitchHut, PixieRing, CrystalGrove, Oasis,
            SwampRuin, MarshLights, HangingTree, HotSpring, FairyMound, WildOrchard,
            Wayshrine, DesertRuin, NomadCamp, JungleIdol, LakeBoat,
            CultistCircle, HarpyRoost, BasiliskRidge, TarPit, GiantSkeleton,
            FallenStar, PetrifiedForest, OreVein, Quarry, LoggingCamp, Apiary,
            HerbPatch, Windmill, MercCamp, MiniRuinPoi, FumaroleField, AshDiggers,
        };
        var seaFillers = new PoiDrawer[] { Shipwreck, Leviathan, FishShoal };

        for (int ry = 0; ry < World.RegionsY; ry++)
            for (int rx = 0; rx < World.RegionsX; rx++)
            {
                int ri = ry * World.RegionsX + rx;
                int x0 = rx * World.RegionSize, y0 = ry * World.RegionSize;

                int landTiles = 0, samples = 0;
                for (int sy = 0; sy < World.RegionSize; sy += 7)
                    for (int sx = 0; sx < World.RegionSize; sx += 7)
                    { samples++; if (!w.IsWater(x0 + sx, y0 + sy)) landTiles++; }
                float landFrac = landTiles / (float)samples;

                // Caves-of-Qud rule: wherever you stand, something is close.
                int want = landFrac > 0.5f ? 13 : landFrac > 0.15f ? 7 : 2;

                int guard = 0;
                while (counts[ri] < want && guard++ < 1100)
                {
                    int x = x0 + 8 + rng.Next(World.RegionSize - 16);
                    int y = y0 + 8 + rng.Next(World.RegionSize - 16);
                    if (w.IsReserved(x, y)) continue;
                    bool ok = (w.IsWater(x, y) ? rng.Pick(seaFillers) : rng.Pick(landFillers))(w, rng, x, y);
                    if (ok) counts[ri]++;
                }
            }
    }

    // ------------------------------------------------------------ helpers

    private static bool AshGround(World w, int x, int y)
    {
        byte t = w.Ter(x, y);
        return t == T.Ash || t == T.LavaRock || t == T.Scorched;
    }

    private static bool FumaroleField(World w, Rng rng, int x, int y)
    {
        if (!AshGround(w, x, y) || !LandClear(w, x, y, 5)) return false;
        for (int k = 0; k < 7; k++)
        {
            int fx = x + rng.Range(-4, 5), fy = y + rng.Range(-4, 5);
            if (!AshGround(w, fx, fy) || w.Feat(fx, fy) != F.None) continue;
            w.SetFeat(fx, fy, rng.Chance(0.7f) ? F.Steam : F.Embers);
        }
        PutIfEmpty(w, x, y, F.Steam);
        PutIfEmpty(w, x + 2, y + 1, F.Bones);
        w.Reserve(x, y, 5);
        w.AddPoi("fumaroles", $"the {Names.Adjective(rng)} Vents", x, y,
            "The ground breathes here, in whistling jets. Birds know better; the bones didn't.");
        return true;
    }

    private static bool AshDiggers(World w, Rng rng, int x, int y)
    {
        if (!AshGround(w, x, y) || !LandClear(w, x, y, 5)) return false;
        w.SetFeat(x, y, F.Tent);
        PutIfEmpty(w, x + 2, y, F.Cart);
        PutIfEmpty(w, x - 1, y + 1, F.Villager);
        PutIfEmpty(w, x + 1, y - 2, F.Villager);
        PutIfEmpty(w, x - 2, y - 1, F.Obsidian);
        PutIfEmpty(w, x + 2, y + 2, F.Obsidian);
        PutIfEmpty(w, x, y + 2, F.Campfire);
        w.Reserve(x, y, 5);
        w.AddPoi("obsidian diggers", $"{Names.Figure(rng)}'s Claim", x, y,
            "Prospectors prying volcanic glass out of the flow. Good money, bad air, short careers.");
        return true;
    }

    /// Discrete sites (camps, towns, ruins) must sit wholly inside one
    /// 128x128 region; only linear things (roads, trails, rivers, rifts,
    /// cave tunnels) may cross region borders.
    private static bool FitsRegion(int cx, int cy, int r)
        => (cx - r) / World.RegionSize == (cx + r) / World.RegionSize
        && (cy - r) / World.RegionSize == (cy + r) / World.RegionSize;

    private static bool LandClear(World w, int x, int y, int r)
    {
        if (!World.In(x - r, y - r) || !World.In(x + r, y + r)) return false;
        if (!FitsRegion(x, y, r)) return false;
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
        if (!FitsRegion(x, y, 4)) return false;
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
        if (!FitsRegion(x, y, 4)) return false;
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
        if (!LandClear(w, x, y, 8)) return false;
        byte t = w.Ter(x, y);
        if (w.IsWater(x, y) || t == T.Mountain) return false;
        Sprinkle(w, rng, x, y, 7, F.Bones, 14 + rng.Next(8));
        Sprinkle(w, rng, x, y, 7, F.Sword, 5 + rng.Next(4));
        Sprinkle(w, rng, x, y, 6, F.Raven, 3);
        Sprinkle(w, rng, x, y, 6, F.Banner, 1 + rng.Next(2));
        if (rng.Chance(0.6f)) Sprinkle(w, rng, x, y, 6, F.Cart, 1);
        if (rng.Chance(0.5f)) Sprinkle(w, rng, x, y, 5, F.Skeleton, 1 + rng.Next(3));
        if (rng.Chance(0.4f))                        // the mass graves, after
            for (int g = 0; g < 4 + rng.Next(3); g++)
                PutIfEmpty(w, x - 4 + g * 2, y + 6, F.Gravestone);
        if (rng.Chance(0.25f)) Sprinkle(w, rng, x, y, 4, F.Treasure, 1);
        w.Reserve(x, y, 10);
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
        if (!FitsRegion(x, y, 4)) return false;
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
        if (!FitsRegion(x, y, 5)) return false;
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
        if (!FitsRegion(x, y, 7)) return false;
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
        if (!FitsRegion(x, y, 6)) return false;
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

    // ------------------------------------------------------------ worked wilderness

    private static readonly ushort[] DenBeasts = { F.Bear, F.Boar, F.Wolf };

    /// A dangerous animal's den deep in the woods — no hills required.
    private static bool ForestDen(World w, Rng rng, int x, int y)
    {
        byte t = w.Ter(x, y);
        if (t != T.Forest && t != T.DenseForest && t != T.Taiga && t != T.Jungle) return false;
        if (w.IsReserved(x, y)) return false;
        ushort beast = rng.Pick(DenBeasts);
        w.SetFeat(x, y, F.Boulder);
        int n = beast == F.Bear ? 1 + rng.Next(2) : 3 + rng.Next(3);
        Sprinkle(w, rng, x, y, 3, beast, n);
        Sprinkle(w, rng, x, y, 3, F.Bones, 3 + rng.Next(3));
        w.Reserve(x, y, 5);
        string bn = F.All[beast].Name;
        w.AddPoi("beast den", $"{Names.Adjective(rng)} {char.ToUpper(bn[0])}{bn.Substring(1)} Den", x, y,
            $"Gnawed bones and churned earth. The {bn}s are close.");
        return true;
    }

    private static bool TrapperCamp(World w, Rng rng, int x, int y)
    {
        byte t = w.Ter(x, y);
        if (t != T.Forest && t != T.DenseForest && t != T.Taiga && t != T.Tundra && t != T.Snow) return false;
        if (!LandClear(w, x, y, 3)) return false;
        w.SetFeat(x, y, F.Tent);
        w.SetFeat(x + 1, y, F.Campfire);
        w.SetFeat(x, y + 1, F.Hunter);
        if (rng.Chance(0.6f)) w.SetFeat(x - 1, y, F.Crate);
        if (rng.Chance(0.5f)) w.SetFeat(x + 1, y + 1, F.Bones);
        w.Reserve(x, y, 4);
        w.AddPoi("trapper camp", $"{Names.Figure(rng)}'s Trapline", x, y, "Pelts stretched on frames; snares in the undergrowth.");
        return true;
    }

    private static bool CharcoalCamp(World w, Rng rng, int x, int y)
    {
        byte t = w.Ter(x, y);
        if (t != T.Forest && t != T.DenseForest) return false;
        if (!LandClear(w, x, y, 4)) return false;
        w.SetFeat(x, y, F.Embers);
        Sprinkle(w, rng, x, y, 2, F.WoodPile, 2 + rng.Next(2));
        w.SetFeat(x + 1, y + 1, F.Villager);
        if (rng.Chance(0.4f)) w.SetFeat(x - 1, y + 1, F.Tent);
        w.Reserve(x, y, 5);
        w.AddPoi("charcoal camp", "Charcoal Burner's Clearing", x, y, "Smouldering mounds tended day and night.");
        return true;
    }

    private static bool Watchtower(World w, Rng rng, int x, int y)
    {
        if (!LandClear(w, x, y, 4)) return false;
        Building(w, rng, x - 1, y - 1, 4, 4, F.WallStone, T.FloorStone, 2);
        w.SetFeat(x, y, F.Guard);
        PutIfEmpty(w, x + 1, y, F.Brazier);
        if (rng.Chance(0.4f)) PutIfEmpty(w, x + 3, y + 1, F.Horse);
        w.Reserve(x, y, 5);
        w.AddPoi("watchtower", $"{Names.Town(rng)} Watch", x, y, "A squat stone tower; a brazier ready to signal.");
        return true;
    }

    private static bool FlowerField(World w, Rng rng, int x, int y)
    {
        byte t = w.Ter(x, y);
        if (t != T.Grass && t != T.Meadow) return false;
        if (!LandClear(w, x, y, 6)) return false;
        Sprinkle(w, rng, x, y, 6, F.Flowers, 16 + rng.Next(10));
        Sprinkle(w, rng, x, y, 5, F.BerryBush, 3);
        if (rng.Chance(0.25f)) Sprinkle(w, rng, x, y, 4, F.Pixie, 1 + rng.Next(2));
        if (rng.Chance(0.4f)) Sprinkle(w, rng, x, y, 5, F.Rabbit, 2);
        w.Reserve(x, y, 8);
        w.AddPoi("flower field", $"The {Names.Adjective(rng)} Field", x, y, "A blaze of wildflowers loud with bees.");
        return true;
    }

    private static bool Pond(World w, Rng rng, int x, int y)
    {
        byte t = w.Ter(x, y);
        if (t != T.Grass && t != T.Meadow && t != T.Shrubland && t != T.Forest) return false;
        if (!LandClear(w, x, y, 6)) return false;
        int r = 2 + rng.Next(2);
        for (int dy = -r; dy <= r; dy++)
            for (int dx = -r; dx <= r; dx++)
                if (dx * dx + dy * dy <= r * r)
                { w.SetTer(x + dx, y + dy, T.Lake); w.Flag(x + dx, y + dy, 1); w.SetFeat(x + dx, y + dy, F.None); }
        for (int dy = -r - 1; dy <= r + 1; dy++)
            for (int dx = -r - 1; dx <= r + 1; dx++)
            {
                int dd = dx * dx + dy * dy;
                if (dd > r * r && dd <= (r + 1) * (r + 1) && World.In(x + dx, y + dy) && !w.IsWater(x + dx, y + dy) && rng.Chance(0.55f))
                    w.SetFeat(x + dx, y + dy, F.Reeds);
            }
        Sprinkle(w, rng, x, y, r, F.Lilypad, 2);
        PutIfEmpty(w, x + r + 1, y + 1, F.Frog);
        if (rng.Chance(0.4f)) PutIfEmpty(w, x - r - 1, y, F.Deer);
        w.Reserve(x, y, r + 4);
        w.AddPoi("pond", $"{Names.Adjective(rng)} Pond", x, y, "Still water, dragonflies, deep mud at the margin.");
        return true;
    }

    private static bool RuinedVillage(World w, Rng rng, int x, int y)
    {
        if (!LandClear(w, x, y, 9)) return false;
        byte t = w.Ter(x, y);
        if (t == T.Mountain || t == T.Sand) return false;
        int huts = 3 + rng.Next(3);
        for (int h = 0; h < huts; h++)
        {
            double ang = rng.Double() * Math.PI * 2;
            int hx = x + (int)(Math.Cos(ang) * (4 + rng.Next(4))) - 2;
            int hy = y + (int)(Math.Sin(ang) * (4 + rng.Next(4))) - 2;
            for (int yy = hy; yy < hy + 4; yy++)
                for (int xx = hx; xx < hx + 4; xx++)
                {
                    if (!World.In(xx, yy) || w.IsWater(xx, yy)) continue;
                    bool edge = xx == hx || yy == hy || xx == hx + 3 || yy == hy + 3;
                    w.Flag(xx, yy, 4);
                    if (edge && rng.Chance(0.5f)) w.SetFeat(xx, yy, F.WallRuin);
                    else if (rng.Chance(0.2f)) w.SetFeat(xx, yy, F.Rubble);
                }
        }
        PutIfEmpty(w, x, y, F.Well);
        Sprinkle(w, rng, x, y, 6, F.Rubble, 4);
        if (rng.Chance(0.5f)) Sprinkle(w, rng, x, y, 5, F.Skeleton, 1 + rng.Next(2));
        if (rng.Chance(0.3f)) Sprinkle(w, rng, x, y, 5, F.Ghoul, 1);
        w.Reserve(x, y, 11);
        w.AddPoi("ruined village", $"Old {Names.Town(rng)}", x, y, "Roofless cottages. Whatever emptied this place left the well.");
        return true;
    }

    // ------------------------------------------------------------ biome-native fillers

    /// Half-sunken masonry in the mire. Tolerates nearby water on purpose —
    /// swampy regions must be fillable too.
    private static bool SwampRuin(World w, Rng rng, int x, int y)
    {
        if (!FitsRegion(x, y, 6)) return false;
        byte t = w.Ter(x, y);
        if (t != T.Swamp && t != T.Marsh && t != T.MushSoil) return false;
        if (w.IsReserved(x, y) || w.IsWater(x, y)) return false;
        for (int k = 0; k < 14; k++)
        {
            int xx = x + rng.Range(-4, 5), yy = y + rng.Range(-4, 5);
            if (!World.In(xx, yy) || w.IsWater(xx, yy) || w.Feat(xx, yy) != F.None) continue;
            w.SetFeat(xx, yy, rng.Next(4) switch { 0 => F.WallRuin, 1 => F.Column, 2 => F.Rubble, _ => F.None });
        }
        PutIfEmpty(w, x, y, rng.Chance(0.4f) ? F.DarkAltar : F.Statue);
        if (rng.Chance(0.5f)) PutIfEmpty(w, x + 2, y + 1, F.Croc);
        if (rng.Chance(0.4f)) PutIfEmpty(w, x - 2, y, F.Skeleton);
        if (rng.Chance(0.3f)) PutIfEmpty(w, x + 1, y - 2, F.Treasure);
        w.Reserve(x, y, 7);
        w.AddPoi("sunken ruin", $"Sunken {rng.Pick(new[] { "Hall", "Temple", "Court", "Gate" })} of {Names.Figure(rng)}", x, y,
            "Green water laps at carved stone. Something watches from the reeds.");
        return true;
    }

    private static bool MarshLights(World w, Rng rng, int x, int y)
    {
        if (!FitsRegion(x, y, 5)) return false;
        byte t = w.Ter(x, y);
        if (t != T.Swamp && t != T.Marsh) return false;
        if (w.IsReserved(x, y)) return false;
        Sprinkle(w, rng, x, y, 4, F.Wisp, 3 + rng.Next(3));
        if (rng.Chance(0.3f)) PutIfEmpty(w, x, y, F.DarkAltar);
        if (rng.Chance(0.4f)) Sprinkle(w, rng, x, y, 3, F.Bones, 2);
        w.Reserve(x, y, 6);
        w.AddPoi("marsh lights", $"The {Names.Adjective(rng)} Lights", x, y,
            "Pale flames drift over the mire, always a little farther on.");
        return true;
    }

    private static bool HangingTree(World w, Rng rng, int x, int y)
    {
        byte t = w.Ter(x, y);
        if (w.IsWater(x, y) || w.IsReserved(x, y)) return false;
        if (t == T.Mountain || t == T.Sand || t == T.Snow) return false;
        w.SetFeat(x, y, F.DeadTree);
        PutIfEmpty(w, x + 1, y, F.Gallows);
        Sprinkle(w, rng, x, y, 2, F.Raven, 2);
        PutIfEmpty(w, x, y + 1, F.Bones);
        if (rng.Chance(0.3f)) PutIfEmpty(w, x - 1, y + 1, F.Skeleton);
        w.Reserve(x, y, 4);
        w.AddPoi("hanging tree", $"The {Names.Adjective(rng)} Tree", x, y,
            "Frayed rope creaks from a dead bough. The crows are well fed.");
        return true;
    }

    private static bool HotSpring(World w, Rng rng, int x, int y)
    {
        if (!FitsRegion(x, y, 5)) return false;
        byte t = w.Ter(x, y);
        if (t != T.Tundra && t != T.Snow && t != T.Taiga && t != T.Hills && t != T.Mountain && t != T.Scree) return false;
        if (w.IsReserved(x, y)) return false;
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                if (World.In(x + dx, y + dy) && dx * dx + dy * dy <= 2)
                { w.SetTer(x + dx, y + dy, T.Lake); w.Flag(x + dx, y + dy, 1); w.SetFeat(x + dx, y + dy, F.None); }
        Ring(w, rng, x, y, 2.4f, F.Steam, 6, 0.3f);
        if (rng.Chance(0.5f)) PutIfEmpty(w, x + 3, y, F.MtnGoat);
        if (rng.Chance(0.25f)) PutIfEmpty(w, x - 3, y + 1, F.Hermit);
        w.Reserve(x, y, 6);
        w.AddPoi("hot spring", $"{Names.Adjective(rng)} Springs", x, y,
            "Steam rises off blood-warm water; the snow melts in a ring.");
        return true;
    }

    private static bool FairyMound(World w, Rng rng, int x, int y)
    {
        byte t = w.Ter(x, y);
        if (t != T.Grass && t != T.Meadow && t != T.Forest && t != T.FeyGrass) return false;
        if (!LandClear(w, x, y, 4)) return false;
        for (int dy = -2; dy <= 2; dy++)
            for (int dx = -2; dx <= 2; dx++)
                if (World.In(x + dx, y + dy) && dx * dx + dy * dy <= 4)
                    w.SetTer(x + dx, y + dy, T.Hills);
        Ring(w, rng, x, y, 2.6f, F.Mushroom, 8, 0.15f);
        if (rng.Chance(0.5f)) PutIfEmpty(w, x, y, F.Pixie);
        if (rng.Chance(0.2f)) PutIfEmpty(w, x + 1, y, F.Treasure);
        w.Reserve(x, y, 5);
        w.AddPoi("fairy mound", $"{Names.Elvish(rng)} Knowe", x, y,
            "A too-round hillock. The grass on it grows the wrong way.");
        return true;
    }

    private static bool WildOrchard(World w, Rng rng, int x, int y)
    {
        byte t = w.Ter(x, y);
        if (t != T.Grass && t != T.Meadow) return false;
        if (!LandClear(w, x, y, 5)) return false;
        Sprinkle(w, rng, x, y, 4, F.FruitTree, 6 + rng.Next(5));
        if (rng.Chance(0.6f)) PutIfEmpty(w, x + 2, y + 2, rng.Chance(0.5f) ? F.Boar : F.Deer);
        if (rng.Chance(0.3f)) PutIfEmpty(w, x - 2, y, F.WallRuin);
        w.Reserve(x, y, 7);
        w.AddPoi("wild orchard", $"{Names.Figure(rng)}'s Orchard", x, y,
            "Fruit trees in rows gone feral. Someone planted these, once.");
        return true;
    }

    private static bool Wayshrine(World w, Rng rng, int x, int y)
    {
        if (w.IsWater(x, y) || w.IsReserved(x, y) || w.IsStructure(x, y)) return false;
        byte t = w.Ter(x, y);
        if (t == T.Mountain || t == T.Lava) return false;
        w.SetFeat(x, y, F.Shrine);
        Sprinkle(w, rng, x, y, 2, F.Flowers, 2);
        if (rng.Chance(0.3f)) PutIfEmpty(w, x + 1, y, F.Villager);
        if (rng.Chance(0.2f)) PutIfEmpty(w, x - 1, y + 1, F.Treasure);
        w.Reserve(x, y, 3);
        w.AddPoi("wayshrine", $"Shrine of {Names.Figure(rng)}", x, y,
            "Candle stubs and small offerings. Travellers still stop here.");
        return true;
    }

    private static bool DesertRuin(World w, Rng rng, int x, int y)
    {
        if (!FitsRegion(x, y, 6)) return false;
        byte t = w.Ter(x, y);
        if (t != T.Sand && t != T.RockyDesert && t != T.Badlands) return false;
        if (w.IsReserved(x, y)) return false;
        for (int c = -3; c <= 3; c += 2)
            if (rng.Chance(0.7f)) PutIfEmpty(w, x + c, y, F.Column);
        PutIfEmpty(w, x, y - 1, F.Statue);
        Sprinkle(w, rng, x, y, 3, F.Rubble, 4);
        if (rng.Chance(0.4f)) PutIfEmpty(w, x + 1, y + 1, F.Scorpion);
        if (rng.Chance(0.35f)) PutIfEmpty(w, x - 1, y + 1, F.Treasure);
        if (rng.Chance(0.3f)) PutIfEmpty(w, x, y + 2, F.Bones);
        w.Reserve(x, y, 6);
        w.AddPoi("buried ruin", $"Bones of {Names.Town(rng)}", x, y,
            "Columns half-swallowed by the dunes. The sand gives things back slowly.");
        return true;
    }

    private static bool NomadCamp(World w, Rng rng, int x, int y)
    {
        byte t = w.Ter(x, y);
        if (t != T.Sand && t != T.RockyDesert && t != T.Savanna) return false;
        if (!LandClear(w, x, y, 4)) return false;
        Sprinkle(w, rng, x, y, 3, F.Tent, 2 + rng.Next(2));
        w.SetFeat(x, y, F.Campfire);
        Sprinkle(w, rng, x, y, 3, F.Camel, 2);
        Sprinkle(w, rng, x, y, 3, F.Villager, 2);
        if (rng.Chance(0.4f)) PutIfEmpty(w, x + 2, y, F.Crate);
        w.Reserve(x, y, 6);
        w.AddPoi("nomad camp", $"{Names.Goblin(rng)} Caravanserai", x, y,
            "Low tents, patient camels, tea on the fire.");
        return true;
    }

    private static bool JungleIdol(World w, Rng rng, int x, int y)
    {
        byte t = w.Ter(x, y);
        if (t != T.Jungle) return false;
        if (w.IsReserved(x, y)) return false;
        w.SetFeat(x, y, F.Statue);
        PutIfEmpty(w, x, y + 1, F.DarkAltar);
        Sprinkle(w, rng, x, y, 3, F.Rubble, 2);
        if (rng.Chance(0.5f)) PutIfEmpty(w, x + 1, y, F.Snake);
        if (rng.Chance(0.4f)) PutIfEmpty(w, x - 1, y - 1, F.Treasure);
        if (rng.Chance(0.3f)) Sprinkle(w, rng, x, y, 3, F.Webs, 3);
        w.Reserve(x, y, 5);
        w.AddPoi("jungle idol", $"Idol of {Names.Goblin(rng)}", x, y,
            "A mossy god with empty eye-sockets. Offerings rot at its feet.");
        return true;
    }

    private static bool LakeBoat(World w, Rng rng, int x, int y)
    {
        byte t = w.Ter(x, y);
        if (t != T.Lake && t != T.River) return false;
        if (w.IsReserved(x, y) || w.Feat(x, y) != F.None) return false;
        w.SetFeat(x, y, F.Boat);
        // A fisherman on the nearest bank, if there is one.
        for (int r = 1; r <= 3; r++)
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                    if (World.In(x + dx, y + dy) && !w.IsWater(x + dx, y + dy) && w.Feat(x + dx, y + dy) == F.None)
                    { w.SetFeat(x + dx, y + dy, rng.Chance(0.6f) ? F.Fisher : F.Deer); goto done;
                    }
        done:
        PutIfEmpty(w, x + 1, y, F.Fish);
        w.Reserve(x, y, 4);
        w.AddPoi("moored boat", "A Quiet Mooring", x, y, "A rowboat rides at anchor. Lines in the water.");
        return true;
    }

    private static bool FishShoal(World w, Rng rng, int x, int y)
    {
        byte t = w.Ter(x, y);
        if (t != T.Ocean && t != T.DeepOcean && t != T.Shallows) return false;
        if (w.IsReserved(x, y)) return false;
        Sprinkle(w, rng, x, y, 3, F.Fish, 4 + rng.Next(3));
        if (rng.Chance(0.3f)) PutIfEmpty(w, x + 2, y, rng.Chance(0.6f) ? F.Seal : F.Whale);
        w.Reserve(x, y, 4);
        w.AddPoi("rich waters", $"The {Names.Adjective(rng)} Shoals", x, y,
            "The water boils with fish. Gulls wheel and scream overhead.");
        return true;
    }

    // ------------------------------------------------------------ anchors & danger zones

    /// A dead city: street grid gone to ruin, building shells, and whoever
    /// moved in after. The big landmark worth crossing a region for.
    private static bool RuinedCity(World w, Rng rng, int x, int y)
    {
        if (!LandClear(w, x, y, 18)) return false;
        int rw = 13 + rng.Next(5), rh = 13 + rng.Next(5);
        // broken street grid
        for (int sy = -rh; sy <= rh; sy += 5 + rng.Next(2))
            for (int sx = -rw; sx <= rw; sx++)
                if (rng.Chance(0.62f)) { w.SetTer(x + sx, y + sy, T.StoneRoad); w.Flag(x + sx, y + sy, 4); }
        for (int sx = -rw; sx <= rw; sx += 6 + rng.Next(2))
            for (int sy = -rh; sy <= rh; sy++)
                if (rng.Chance(0.62f)) { w.SetTer(x + sx, y + sy, T.StoneRoad); w.Flag(x + sx, y + sy, 4); }
        // building shells
        int shells = 9 + rng.Next(6);
        for (int b = 0; b < shells; b++)
        {
            int bw = 4 + rng.Next(4), bh = 4 + rng.Next(3);
            int bx = x + rng.Range(-rw + 1, rw - bw), by = y + rng.Range(-rh + 1, rh - bh);
            for (int yy = by; yy < by + bh; yy++)
                for (int xx = bx; xx < bx + bw; xx++)
                {
                    if (!World.In(xx, yy) || w.IsWater(xx, yy)) continue;
                    bool edge = xx == bx || yy == by || xx == bx + bw - 1 || yy == by + bh - 1;
                    w.Flag(xx, yy, 4);
                    if (rng.Chance(0.5f)) w.SetTer(xx, yy, T.FloorStone);
                    if (edge && rng.Chance(0.55f)) w.SetFeat(xx, yy, F.WallRuin);
                    else if (rng.Chance(0.12f)) w.SetFeat(xx, yy, F.Rubble);
                }
            if (rng.Chance(0.25f)) PutIfEmpty(w, bx + bw / 2, by + bh / 2, F.Treasure);
        }
        // the plaza
        PutIfEmpty(w, x, y, F.Statue);
        PutIfEmpty(w, x - 2, y, F.Column);
        PutIfEmpty(w, x + 2, y + 1, F.Column);
        PutIfEmpty(w, x + 1, y - 2, F.Fountain);
        // who lives here now?
        string name = Names.Town(rng), desc;
        switch (rng.Next(4))
        {
            case 0:
                Sprinkle(w, rng, x, y, rw - 2, F.Bandit, 4 + rng.Next(3));
                PutIfEmpty(w, x + 1, y + 1, F.Campfire);
                desc = "Street-grid of a dead city. Campfire smoke: squatters, armed."; break;
            case 1:
                Sprinkle(w, rng, x, y, rw - 2, F.Ghoul, 3 + rng.Next(3));
                Sprinkle(w, rng, x, y, rw - 2, F.Skeleton, 3);
                desc = "Street-grid of a dead city. The dead still keep the curfew."; break;
            case 2:
                Sprinkle(w, rng, x, y, rw - 2, F.Goblin, 5 + rng.Next(3));
                PutIfEmpty(w, x - 1, y + 2, F.Campfire);
                desc = "Street-grid of a dead city, now a goblin warren."; break;
            default:
                Sprinkle(w, rng, x, y, rw - 2, F.Wisp, 2);
                Sprinkle(w, rng, x, y, rw - 2, F.Raven, 3);
                desc = "Street-grid of a dead city. Utterly, wrongly quiet."; break;
        }
        Sprinkle(w, rng, x, y, rw, F.Rubble, 8);
        w.Reserve(x, y, Math.Max(rw, rh) + 4);
        w.AddPoi("ruined city", $"Ruins of {name}", x, y, desc);
        return true;
    }

    /// A necromancer's tower seeds a little territory of horrors around it —
    /// clustered placement reads as story, not scatter.
    private static bool NecroTower(World w, Rng rng, int x, int y)
    {
        if (!LandClear(w, x, y, 7)) return false;
        Building(w, rng, x - 2, y - 2, 5, 5, F.WallStone, T.FloorStone, 2, (bx, by) =>
        {
            w.SetFeat(bx + 2, by + 1, F.Necromancer);
            w.SetFeat(bx + 1, by + 2, F.DarkAltar);
            w.SetFeat(bx + 3, by + 2, F.Bookshelf);
        });
        for (int c = 0; c < 3; c++)
        {
            double ang = rng.Double() * Math.PI * 2;
            int gx = x + (int)(Math.Cos(ang) * (8 + rng.Next(10)));
            int gy = y + (int)(Math.Sin(ang) * (8 + rng.Next(10)));
            for (int g = 0; g < 4; g++)
                PutIfEmpty(w, gx - 2 + g * 2 - (g % 2), gy + rng.Next(2), F.Gravestone);
            PutIfEmpty(w, gx, gy + 1, rng.Chance(0.6f) ? F.Skeleton : F.Ghoul);
        }
        Sprinkle(w, rng, x, y, 6, F.Skeleton, 3);
        Sprinkle(w, rng, x, y, 6, F.Raven, 2);
        w.Reserve(x, y, 9);
        w.AddPoi("necromancer tower", $"Tower of {Names.Figure(rng)}", x, y,
            "Grave-dirt in rings around a lightless tower. The dead walk its grounds.");
        return true;
    }

    private static bool CultistCircle(World w, Rng rng, int x, int y)
    {
        if (!LandClear(w, x, y, 5)) return false;
        Ring(w, rng, x, y, 4f, F.StandingStone, 8, 0.1f);
        w.SetFeat(x, y, F.DarkAltar);
        Sprinkle(w, rng, x, y, 3, F.Cultist, 3 + rng.Next(3));
        PutIfEmpty(w, x + 1, y, F.Brazier);
        PutIfEmpty(w, x - 1, y, F.Brazier);
        PutIfEmpty(w, x, y + 2, F.Villager);  // the offering
        Sprinkle(w, rng, x, y, 3, F.Bones, 2);
        w.Reserve(x, y, 7);
        w.AddPoi("cultist circle", $"Circle of the {Names.Adjective(rng)} Hand", x, y,
            "Hooded figures around a black altar. Someone is tied to a post.");
        return true;
    }

    private static bool HarpyRoost(World w, Rng rng, int x, int y)
    {
        if (!FitsRegion(x, y, 5)) return false;
        byte t = w.Ter(x, y);
        if (t != T.Mountain && t != T.Scree && t != T.Hills && t != T.Alpine) return false;
        if (w.IsReserved(x, y)) return false;
        Sprinkle(w, rng, x, y, 3, F.Harpy, 3 + rng.Next(3));
        Sprinkle(w, rng, x, y, 4, F.Bones, 5);
        if (rng.Chance(0.4f)) PutIfEmpty(w, x, y, F.Treasure);  // shiny things stolen
        w.Reserve(x, y, 6);
        w.AddPoi("harpy roost", $"{Names.Adjective(rng)} Roost", x, y,
            "Filthy nests on the ledges. Snatches of song that almost make sense.");
        return true;
    }

    private static bool WyvernEyrie(World w, Rng rng, int x, int y)
    {
        if (!FitsRegion(x, y, 5)) return false;
        byte t = w.Ter(x, y);
        if (t != T.Mountain && t != T.Alpine && t != T.Snow) return false;
        if (w.IsReserved(x, y)) return false;
        w.SetFeat(x, y, F.Wyvern);
        Sprinkle(w, rng, x, y, 3, F.Bones, 6);
        if (rng.Chance(0.5f)) Sprinkle(w, rng, x, y, 3, F.Treasure, 1);
        w.Reserve(x, y, 6);
        w.AddPoi("wyvern eyrie", $"Eyrie of the {Names.Adjective(rng)} Wind", x, y,
            "Sheep bones a thousand feet from any pasture. Keep off the skyline.");
        return true;
    }

    private static bool BasiliskRidge(World w, Rng rng, int x, int y)
    {
        if (!FitsRegion(x, y, 6)) return false;
        byte t = w.Ter(x, y);
        if (t != T.Badlands && t != T.RockyDesert && t != T.Scree && t != T.Hills) return false;
        if (w.IsReserved(x, y)) return false;
        // the statues are the previous visitors
        Sprinkle(w, rng, x, y, 4, F.Statue, 3 + rng.Next(3));
        w.SetFeat(x, y, F.Basilisk);
        Sprinkle(w, rng, x, y, 3, F.Bones, 2);
        w.Reserve(x, y, 6);
        w.AddPoi("basilisk ridge", $"The {Names.Adjective(rng)} Gallery", x, y,
            "Statues in poses of flight, too lifelike. One is mid-scream. Don't meet its gaze.");
        return true;
    }

    private static bool TarPit(World w, Rng rng, int x, int y)
    {
        byte t = w.Ter(x, y);
        if (t != T.Badlands && t != T.RockyDesert && t != T.Savanna) return false;
        if (w.IsReserved(x, y)) return false;
        int r = 2 + rng.Next(2);
        for (int dy = -r; dy <= r; dy++)
            for (int dx = -r; dx <= r; dx++)
                if (World.In(x + dx, y + dy) && dx * dx + dy * dy <= r * r)
                { w.SetTer(x + dx, y + dy, T.Tar); w.Flag(x + dx, y + dy, 1); w.SetFeat(x + dx, y + dy, F.None); }
        Ring(w, rng, x, y, r + 1.2f, F.Bones, 7, 0.3f);
        if (rng.Chance(0.4f)) PutIfEmpty(w, x, y - r - 1, F.Moose);   // stuck fast
        if (rng.Chance(0.3f)) PutIfEmpty(w, x + r + 1, y, F.Vulture);
        w.Reserve(x, y, r + 4);
        w.AddPoi("tar pit", $"The {Names.Adjective(rng)} Seep", x, y,
            "Black tar under a skin of dust. The bones around it go down forever.");
        return true;
    }

    private static bool GiantSkeleton(World w, Rng rng, int x, int y)
    {
        byte t = w.Ter(x, y);
        if (t != T.Sand && t != T.Tundra && t != T.Beach && t != T.Grass && t != T.Savanna && t != T.Badlands) return false;
        if (!LandClear(w, x, y, 8)) return false;
        bool horiz = rng.Chance(0.5f);
        int len = 9 + rng.Next(5);
        for (int sp = 0; sp < len; sp++)
        {
            int sx = x + (horiz ? sp - len / 2 : 0), sy = y + (horiz ? 0 : sp - len / 2);
            if (World.In(sx, sy)) w.SetFeat(sx, sy, F.Bones);
            if (sp % 2 == 0 && sp > 1 && sp < len - 2)     // ribs
            {
                if (World.In(sx + (horiz ? 0 : 1), sy + (horiz ? 1 : 0))) w.SetFeat(sx + (horiz ? 0 : 1), sy + (horiz ? 1 : 0), F.Bones);
                if (World.In(sx - (horiz ? 0 : 1), sy - (horiz ? 1 : 0))) w.SetFeat(sx - (horiz ? 0 : 1), sy - (horiz ? 1 : 0), F.Bones);
            }
        }
        int hx = x + (horiz ? len / 2 + 1 : 0), hy = y + (horiz ? 0 : len / 2 + 1);
        if (World.In(hx, hy)) w.SetFeat(hx, hy, F.Boulder);            // the skull
        if (rng.Chance(0.4f)) PutIfEmpty(w, x + 2, y + 2, F.Treasure); // picked over, not emptied
        w.Reserve(x, y, len / 2 + 3);
        w.AddPoi("colossal remains", $"Bones of the {Names.Adjective(rng)} One", x, y,
            "A ribcage you could build a hall inside. Nothing alive is this big now.");
        return true;
    }

    private static bool FallenStar(World w, Rng rng, int x, int y)
    {
        if (!LandClear(w, x, y, 6)) return false;
        for (int dy = -4; dy <= 4; dy++)
            for (int dx = -4; dx <= 4; dx++)
            {
                int dd = dx * dx + dy * dy;
                if (!World.In(x + dx, y + dy) || dd > 16) continue;
                if (dd > 7) w.SetTer(x + dx, y + dy, T.Scorched);
                else w.SetTer(x + dx, y + dy, T.Ash);
            }
        Sprinkle(w, rng, x, y, 2, F.Crystal, 3 + rng.Next(3));
        if (rng.Chance(0.4f)) PutIfEmpty(w, x, y, F.Wisp);
        if (rng.Chance(0.25f)) PutIfEmpty(w, x + 1, y, F.Golem);
        w.Reserve(x, y, 7);
        w.AddPoi("starfall crater", $"Where the {Names.Adjective(rng)} Star Fell", x, y,
            "A burned ring around something that still glows faintly at night.");
        return true;
    }

    private static bool PetrifiedForest(World w, Rng rng, int x, int y)
    {
        if (!FitsRegion(x, y, 7)) return false;
        byte t = w.Ter(x, y);
        if (t != T.Badlands && t != T.RockyDesert && t != T.Tundra && t != T.Ash && t != T.Scorched) return false;
        if (w.IsReserved(x, y)) return false;
        Sprinkle(w, rng, x, y, 5, F.StoneTree, 9 + rng.Next(6));
        Sprinkle(w, rng, x, y, 4, F.RockPile, 3);
        w.Reserve(x, y, 7);
        w.AddPoi("petrified forest", $"The {Names.Adjective(rng)} Wood, Turned to Stone", x, y,
            "Trees of solid rock, bark and all. Whatever did this was fast.");
        return true;
    }

    /// A broken elevated causeway crossing the mire — swamp travel with a
    /// story: who built a road here, and why?
    private static bool AncientCauseway(World w, Rng rng, int x, int y)
    {
        byte t = w.Ter(x, y);
        if (t != T.Swamp && t != T.Marsh) return false;
        if (w.IsReserved(x, y)) return false;
        var dirs = new[] { (1, 0), (0, 1), (1, 1), (1, -1) };
        var (dx, dy) = dirs[rng.Next(dirs.Length)];
        int len = 30 + rng.Next(25);
        for (int st = 0; st < len; st++)
        {
            int px = x + dx * st, py = y + dy * st;
            if (!World.In(px, py) || w.IsStructure(px, py)) break;
            if (rng.Chance(0.72f))                                    // gaps where it fell
            {
                w.SetTer(px, py, w.IsWater(px, py) ? T.BridgeStone : T.FloorStone);
                w.Unflag(px, py, 1);
                w.Flag(px, py, 2);
            }
            if (st % 8 == 3) PutNear(w, rng, px, py, F.Column);
            if (rng.Chance(0.03f)) PutNear(w, rng, px, py, F.Skeleton);
        }
        w.Reserve(x + dx * len / 2, y + dy * len / 2, 5);
        w.AddPoi("causeway", $"The {Names.Adjective(rng)} Causeway", x + dx * len / 2, y + dy * len / 2,
            "A drowned road on stone piers, older than any kingdom that claims this fen.");
        return true;
    }

    // ------------------------------------------------------------ resources & industry

    private static readonly (string name, string desc)[] Ores =
    {
        ("Iron Lode", "Rust-red seams running through the rock. Good iron, easy digging."),
        ("Copper Lode", "Green-stained stone; copper near the surface."),
        ("Silver Lode", "Pale threads in the dark rock. Somebody will kill somebody over this."),
        ("Gold Lode", "A glitter in the scree that bends men's lives."),
    };

    private static bool OreRock(byte t)
        => t == T.Hills || t == T.Mountain || t == T.Alpine || t == T.Scree || t == T.Badlands || t == T.RockyDesert;

    /// A connected cluster of vein tiles, grown by random walk — ore reads as
    /// a seam in the rock, not confetti.
    private static int OreBlob(World w, Rng rng, int x, int y, ushort vein, int size)
    {
        var cells = new List<(int x, int y)>();
        bool Put(int px, int py)
        {
            if (!World.In(px, py) || w.IsWater(px, py) || w.IsStructure(px, py)) return false;
            byte t = w.Ter(px, py);
            if (t == T.Lava || t == T.CaveFloor) return false;
            ushort f = w.Feat(px, py);
            if (f != F.None && f != F.RockPile && f != F.Boulder) return false;
            w.SetFeat(px, py, vein);
            cells.Add((px, py));
            return true;
        }
        if (!Put(x, y)) return 0;
        for (int k = 0; k < size * 6 && cells.Count < size; k++)
        {
            var (bx, by) = cells[rng.Next(cells.Count)];
            int d = rng.Next(4);
            Put(bx + (d == 0 ? 1 : d == 1 ? -1 : 0), by + (d == 2 ? 1 : d == 3 ? -1 : 0));
        }
        return cells.Count;
    }

    private static bool OreVein(World w, Rng rng, int x, int y)
    {
        if (!OreRock(w.Ter(x, y)) || w.IsReserved(x, y)) return false;
        int kind = rng.Next(12);
        int ore = kind < 5 ? 0 : kind < 8 ? 1 : kind < 10 ? 2 : 3;
        ushort vein = ore switch { 0 => F.VeinIron, 1 => F.VeinCopper, 2 => F.VeinSilver, _ => F.VeinGold };
        int size = ore switch { 0 => 9 + rng.Next(6), 1 => 7 + rng.Next(5), 2 => 6 + rng.Next(4), _ => 5 + rng.Next(3) };
        if (OreBlob(w, rng, x, y, vein, size) < 4) return false;
        // half the time the seam surfaces again a little way off
        if (rng.Chance(0.5f))
            OreBlob(w, rng, x + rng.Range(-6, 7), y + rng.Range(-6, 7), vein, 3 + rng.Next(3));
        Sprinkle(w, rng, x, y, 3, F.RockPile, 2);
        if ((vein == F.VeinGold || vein == F.VeinSilver) && rng.Chance(0.5f))
            PutIfEmpty(w, x + 2, y + 1, F.Skeleton); // claim-jumpers
        w.Reserve(x, y, 5);
        w.AddPoi("ore vein", Ores[ore].name, x, y, Ores[ore].desc);
        return true;
    }

    /// Unmarked seams through the world's rock — the ore you stumble on,
    /// not the ore on the map.
    public static void OreSeams(World w, Rng rng)
    {
        int placed = 0;
        for (int tries = 0; tries < 40000 && placed < 70; tries++)
        {
            int x = rng.Range(12, W - 12), y = rng.Range(12, H - 12);
            if (!OreRock(w.Ter(x, y)) || w.IsReserved(x, y)) continue;
            int kind = rng.Next(12);
            ushort vein = kind < 6 ? F.VeinIron : kind < 9 ? F.VeinCopper : kind < 11 ? F.VeinSilver : F.VeinGold;
            if (OreBlob(w, rng, x, y, vein, 5 + rng.Next(7)) >= 3) placed++;
        }
    }

    private static bool Quarry(World w, Rng rng, int x, int y)
    {
        byte t = w.Ter(x, y);
        if (t != T.Hills && t != T.Scree && t != T.Badlands) return false;
        if (!LandClear(w, x, y, 5)) return false;
        for (int dy = -3; dy <= 3; dy++)
            for (int dx = -3; dx <= 3; dx++)
                if (World.In(x + dx, y + dy))
                { w.SetTer(x + dx, y + dy, T.FloorStone); w.Flag(x + dx, y + dy, 4); w.SetFeat(x + dx, y + dy, F.None); }
        Sprinkle(w, rng, x, y, 3, F.Boulder, 4);
        PutIfEmpty(w, x + 1, y + 1, F.Cart);
        bool worked = rng.Chance(0.5f);
        if (worked) Sprinkle(w, rng, x, y, 3, F.Villager, 2);
        else if (rng.Chance(0.4f)) PutIfEmpty(w, x, y, F.Skeleton);
        w.Reserve(x, y, 7);
        w.AddPoi("quarry", $"{Names.Town(rng)} Quarry", x, y,
            worked ? "Stepped stone faces ringing with chisel-blows." : "An abandoned quarry; rainwater pools on the cut floors.");
        return true;
    }

    private static bool LoggingCamp(World w, Rng rng, int x, int y)
    {
        if (!FitsRegion(x, y, 5)) return false;
        byte t = w.Ter(x, y);
        if (t != T.Forest && t != T.DenseForest && t != T.Taiga) return false;
        if (w.IsReserved(x, y)) return false;
        for (int dy = -4; dy <= 4; dy++)
            for (int dx = -4; dx <= 4; dx++)
                if (World.In(x + dx, y + dy) && dx * dx + dy * dy <= 16)
                    w.Flag(x + dx, y + dy, 4);   // keep the decor pass from replanting
        Sprinkle(w, rng, x, y, 4, F.Stump, 10 + rng.Next(6));
        Sprinkle(w, rng, x, y, 3, F.WoodPile, 2 + rng.Next(2));
        PutIfEmpty(w, x, y, F.Tent);
        PutIfEmpty(w, x + 1, y + 1, F.Villager);
        if (rng.Chance(0.4f)) PutIfEmpty(w, x - 1, y, F.Horse);
        w.Reserve(x, y, 6);
        w.AddPoi("logging camp", $"{Names.Town(rng)} Cut", x, y, "Fresh stumps and the smell of sap. The axes rest at noon.");
        return true;
    }

    private static bool Monastery(World w, Rng rng, int x, int y)
    {
        if (!LandClear(w, x, y, 9)) return false;
        Building(w, rng, x - 4, y - 3, 9, 7, F.WallStone, T.FloorStone, 2, (bx, by) =>
        {
            w.SetFeat(bx + 4, by + 2, F.Altar);
            w.SetFeat(bx + 2, by + 2, F.Priest);
            w.SetFeat(bx + 6, by + 3, F.Priest);
            w.SetFeat(bx + 2, by + 4, F.Bed);
            w.SetFeat(bx + 6, by + 4, F.Bed);
            w.SetFeat(bx + 1, by + 1, F.Bookshelf);
            w.SetFeat(bx + 7, by + 1, F.Bookshelf);
        });
        // vineyard terraces + a few brothers' graves
        for (int vy = 0; vy < 3; vy++)
            for (int vx = 0; vx < 6; vx++)
                if (World.In(x - 3 + vx, y + 5 + vy) && !w.IsWater(x - 3 + vx, y + 5 + vy) && (vx % 2 == 0))
                { w.SetTer(x - 3 + vx, y + 5 + vy, T.Farmland); PutIfEmpty(w, x - 3 + vx, y + 5 + vy, F.Crops); }
        for (int g = 0; g < 3; g++) PutIfEmpty(w, x + 6, y - 2 + g * 2, F.Gravestone);
        PutIfEmpty(w, x - 6, y, F.Well);
        w.Reserve(x, y, 11);
        w.AddPoi("monastery", $"Abbey of {Names.Figure(rng)}", x, y,
            "Bells at dawn, wine at dusk, and a library older than the road to it.");
        return true;
    }

    private static bool Apiary(World w, Rng rng, int x, int y)
    {
        byte t = w.Ter(x, y);
        if (t != T.Grass && t != T.Meadow) return false;
        if (!LandClear(w, x, y, 4)) return false;
        for (int h = 0; h < 4 + rng.Next(3); h++)
            PutIfEmpty(w, x - 3 + h * 2 - (h % 2), y + rng.Next(2), F.Beehive);
        Sprinkle(w, rng, x, y, 4, F.Flowers, 6);
        PutIfEmpty(w, x, y + 2, F.Villager);
        w.Reserve(x, y, 6);
        w.AddPoi("apiary", $"{Names.Town(rng)} Hives", x, y, "Rows of skeps in the clover; the hum carries fifty paces.");
        return true;
    }

    private static bool HerbPatch(World w, Rng rng, int x, int y)
    {
        byte t = w.Ter(x, y);
        if (t != T.Grass && t != T.Meadow && t != T.Forest && t != T.Marsh) return false;
        if (w.IsReserved(x, y)) return false;
        Sprinkle(w, rng, x, y, 3, F.Herbs, 7 + rng.Next(5));
        if (rng.Chance(0.2f)) PutIfEmpty(w, x + 1, y, F.Witch);  // gathering
        else if (rng.Chance(0.2f)) PutIfEmpty(w, x - 1, y, F.Deer);
        w.Reserve(x, y, 4);
        w.AddPoi("herb patch", $"{Names.Plant(rng)} Patch", x, y, "Medicinal herbs growing thick. A herbalist's secret, probably.");
        return true;
    }

    private static bool Windmill(World w, Rng rng, int x, int y)
    {
        byte t = w.Ter(x, y);
        if (t != T.Grass && t != T.Meadow && t != T.Hills) return false;
        if (!LandClear(w, x, y, 5)) return false;
        Building(w, rng, x - 1, y - 1, 4, 4, F.WallStone, T.FloorStone, 2);
        w.SetFeat(x, y - 1, F.Windmill);
        w.SetFeat(x, y, F.Villager);
        for (int f = 0; f < 2; f++)
            for (int fx = 0; fx < 5; fx++)
                if (World.In(x - 2 + fx, y + 3 + f) && !w.IsWater(x - 2 + fx, y + 3 + f))
                { w.SetTer(x - 2 + fx, y + 3 + f, T.Farmland); if (fx % 2 == 0) PutIfEmpty(w, x - 2 + fx, y + 3 + f, F.Crops); }
        w.Reserve(x, y, 7);
        w.AddPoi("windmill", $"{Names.Town(rng)} Mill", x, y, "Sails creaking on the hilltop; flour dust on everything.");
        return true;
    }

    private static bool Watermill(World w, Rng rng, int x, int y)
    {
        if (!FitsRegion(x, y, 5)) return false;
        // needs a river within reach
        int rx = -1, ry = -1;
        for (int dy = -5; dy <= 5 && rx < 0; dy++)
            for (int dx = -5; dx <= 5 && rx < 0; dx++)
                if (World.In(x + dx, y + dy) && w.IsRiver(x + dx, y + dy)) { rx = x + dx; ry = y + dy; }
        if (rx < 0 || w.IsReserved(x, y)) return false;
        // mill on the bank
        int bx = rx + (rx > x ? -4 : 2), by = ry + (ry > y ? -4 : 2);
        if (!World.In(bx, by) || !World.In(bx + 3, by + 3) || w.IsWater(bx + 1, by + 1) || w.IsStructure(bx + 1, by + 1)) return false;
        Building(w, rng, bx, by, 4, 4, F.WallWood, T.FloorWood, 2);
        w.SetFeat(rx, ry, F.Waterwheel);
        PutIfEmpty(w, bx + 1, by + 4, F.Crate);
        PutIfEmpty(w, bx - 1, by + 1, F.Villager);
        w.Reserve(rx, ry, 6);
        w.AddPoi("watermill", $"{Names.Town(rng)} Watermill", rx, ry, "The wheel turns day and night; the millstones never cool.");
        return true;
    }

    // ------------------------------------------------------------ the road has teeth

    private static bool TollGate(World w, Rng rng, int x, int y)
    {
        // find a road tile nearby
        int rx = -1, ry = -1;
        for (int dy = -6; dy <= 6 && rx < 0; dy++)
            for (int dx = -6; dx <= 6 && rx < 0; dx++)
                if (World.In(x + dx, y + dy) && w.IsRoad(x + dx, y + dy) && !w.IsStructure(x + dx, y + dy) && !w.IsReserved(x + dx, y + dy))
                { rx = x + dx; ry = y + dy; }
        if (rx < 0) return false;
        w.SetFeat(rx, ry, F.Gate);
        // barrier arms off the road
        foreach (var (fx, fy) in new[] { (rx + 1, ry), (rx - 1, ry), (rx, ry + 1), (rx, ry - 1) })
            if (World.In(fx, fy) && !w.IsRoad(fx, fy) && !w.IsWater(fx, fy)) PutIfEmpty(w, fx, fy, F.Fence);
        PutIfEmpty(w, rx + 1, ry + 1, F.Guard);
        PutIfEmpty(w, rx - 1, ry - 1, F.Guard);
        PutIfEmpty(w, rx + 1, ry - 1, F.Treasure);   // the strongbox
        w.Reserve(rx, ry, 4);
        w.AddPoi("toll gate", $"{Names.Town(rng)} Toll", rx, ry, "A bar across the road and two bored spears. Coin or detour.");
        return true;
    }

    private static bool SlaverCaravan(World w, Rng rng, int x, int y)
    {
        int rx = -1, ry = -1;
        for (int dy = -6; dy <= 6 && rx < 0; dy++)
            for (int dx = -6; dx <= 6 && rx < 0; dx++)
                if (World.In(x + dx, y + dy) && w.IsRoad(x + dx, y + dy) && !w.IsStructure(x + dx, y + dy) && !w.IsReserved(x + dx, y + dy))
                { rx = x + dx; ry = y + dy; }
        if (rx < 0) return false;
        PutIfEmpty(w, rx, ry + 1, F.Cart);
        PutIfEmpty(w, rx + 1, ry + 1, F.Horse);
        PutIfEmpty(w, rx - 1, ry, F.Cage);
        PutIfEmpty(w, rx - 2, ry, F.Villager);
        PutIfEmpty(w, rx - 1, ry - 1, F.Villager);
        for (int b = 0; b < 3; b++) PutIfEmpty(w, rx + rng.Range(-2, 3), ry + rng.Range(-2, 3), F.Bandit);
        w.Reserve(rx, ry, 5);
        w.AddPoi("slaver caravan", $"{Names.Goblin(rng)}'s Chain", rx, ry,
            "A cage-wagon resting on the verge. The cargo watches you pass.");
        return true;
    }

    private static bool MercCamp(World w, Rng rng, int x, int y)
    {
        if (!LandClear(w, x, y, 5)) return false;
        byte t = w.Ter(x, y);
        if (t == T.Snow || t == T.Sand) return false;
        w.SetFeat(x, y, F.Campfire);
        PutIfEmpty(w, x, y - 1, F.Banner);
        Sprinkle(w, rng, x, y, 3, F.Tent, 3);
        Sprinkle(w, rng, x, y, 3, F.Merc, 4 + rng.Next(3));
        PutIfEmpty(w, x + 2, y + 1, F.Horse);
        Sprinkle(w, rng, x, y, 3, F.Crate, 2);
        w.Reserve(x, y, 7);
        w.AddPoi("mercenary camp", $"The {Names.Adjective(rng)} Company", x, y,
            "Matching tents, posted sentries, a paymaster's strongbox. Professionals.");
        return true;
    }
}
