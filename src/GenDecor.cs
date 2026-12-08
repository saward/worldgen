namespace WorldGen;

/// Stage 7: flora, fauna, unique plants, region names. This pass runs last on
/// ordinary ground and gives every biome its texture — clearings, thickets,
/// berry patches, grazing herds — so that even "nothing" tiles have grain.
public static partial class Gen
{
    public static void Decor(World w, Rng rngMaster, Noise density)
    {
        ulong seed = rngMaster.NextU64();
        Parallel.For(0, H, y =>
        {
            var rng = new Rng(Rng.Hash(seed, (ulong)y));
            for (int x = 0; x < W; x++)
            {
                int i = World.Idx(x, y);
                if (w.Feature[i] != F.None || (w.Flags[i] & (2 | 4 | 16)) != 0) continue;
                byte t = w.Terrain[i];
                // Density noise carves clearings in forests and thickets in plains.
                float d = density.Fbm(x / 38f, y / 38f, 3);
                float roll = rng.Float();

                if (t == T.Forest)
                {
                    if (roll < 0.28f + d * 0.25f) w.Feature[i] = rng.Chance(0.75f) ? F.Oak : F.Birch;
                    else if (roll < 0.33f) w.Feature[i] = rng.Pick(ForestUnder);
                }
                else if (t == T.DenseForest)
                {
                    if (roll < 0.52f + d * 0.2f) w.Feature[i] = rng.Chance(0.7f) ? F.Oak : F.Pine;
                    else if (roll < 0.58f) w.Feature[i] = rng.Pick(ForestUnder);
                }
                else if (t == T.Jungle)
                {
                    if (roll < 0.55f + d * 0.2f) w.Feature[i] = F.JungleTree;
                    else if (roll < 0.62f) w.Feature[i] = rng.Chance(0.5f) ? F.Fern : F.Flowers;
                    else if (roll < 0.625f) w.Feature[i] = rng.Chance(0.5f) ? F.Snake : F.Boar;
                }
                else if (t == T.Taiga)
                {
                    if (roll < 0.35f + d * 0.25f) w.Feature[i] = F.Pine;
                    else if (roll < 0.355f) w.Feature[i] = rng.Chance(0.6f) ? F.Deer : F.Moose;
                }
                else if (t == T.Snow)
                {
                    if (roll < 0.03f + Math.Max(0, d) * 0.08f) w.Feature[i] = F.SnowPine;
                    else if (roll < 0.0315f) w.Feature[i] = rng.Chance(0.6f) ? F.Wolf : F.Rabbit;
                }
                else if (t == T.Tundra)
                {
                    if (roll < 0.02f) w.Feature[i] = F.SnowPine;
                    else if (roll < 0.05f) w.Feature[i] = F.Boulder;
                    else if (roll < 0.052f) w.Feature[i] = rng.Chance(0.5f) ? F.Moose : F.Rabbit;
                }
                else if (t == T.Grass || t == T.Meadow)
                {
                    if (roll < 0.030f + d * 0.03f) w.Feature[i] = rng.Chance(0.8f) ? F.Oak : F.Birch;
                    else if (roll < 0.062f) w.Feature[i] = F.Shrub;
                    else if (roll < 0.088f && t == T.Meadow) w.Feature[i] = F.Flowers;
                    else if (roll < 0.095f) w.Feature[i] = F.BerryBush;
                    else if (roll < 0.100f) w.Feature[i] = F.Boulder;
                    else if (roll < 0.105f) w.Feature[i] = rng.Pick(PlainsFauna);
                }
                else if (t == T.Savanna)
                {
                    if (roll < 0.035f) w.Feature[i] = F.Shrub;
                    else if (roll < 0.045f) w.Feature[i] = F.Oak;
                    else if (roll < 0.052f) w.Feature[i] = F.DeadTree;
                    else if (roll < 0.057f) w.Feature[i] = rng.Chance(0.5f) ? F.Deer : F.Vulture;
                }
                else if (t == T.Shrubland)
                {
                    if (roll < 0.09f + d * 0.05f) w.Feature[i] = F.Shrub;
                    else if (roll < 0.095f) w.Feature[i] = F.BerryBush;
                    else if (roll < 0.097f) w.Feature[i] = rng.Chance(0.5f) ? F.Fox : F.Rabbit;
                }
                else if (t == T.Swamp || t == T.Marsh)
                {
                    if (roll < 0.10f) w.Feature[i] = F.Reeds;
                    else if (roll < 0.16f) w.Feature[i] = F.Mangrove;
                    else if (roll < 0.19f) w.Feature[i] = F.Mushroom;
                    else if (roll < 0.195f) w.Feature[i] = F.DeadTree;
                    else if (roll < 0.198f) w.Feature[i] = rng.Pick(SwampFauna);
                }
                else if (t == T.Sand)
                {
                    if (roll < 0.012f) w.Feature[i] = F.Cactus;
                    else if (roll < 0.016f) w.Feature[i] = F.Bones;
                    else if (roll < 0.018f) w.Feature[i] = rng.Chance(0.5f) ? F.Scorpion : F.Snake;
                }
                else if (t == T.RockyDesert || t == T.Badlands)
                {
                    if (roll < 0.03f) w.Feature[i] = F.Boulder;
                    else if (roll < 0.05f) w.Feature[i] = F.Cactus;
                    else if (roll < 0.055f) w.Feature[i] = F.DeadTree;
                    else if (roll < 0.057f) w.Feature[i] = rng.Chance(0.5f) ? F.Vulture : F.Snake;
                }
                else if (t == T.Hills || t == T.Scree)
                {
                    if (roll < 0.05f) w.Feature[i] = F.Boulder;
                    else if (roll < 0.08f) w.Feature[i] = F.RockPile;
                    else if (roll < 0.083f) w.Feature[i] = rng.Chance(0.6f) ? F.MtnGoat : F.Eagle;
                }
                else if (t == T.Mountain || t == T.Alpine)
                {
                    if (roll < 0.04f) w.Feature[i] = F.RockPile;
                    else if (roll < 0.042f) w.Feature[i] = rng.Chance(0.6f) ? F.MtnGoat : F.Eagle;
                }
                else if (t == T.Beach)
                {
                    if (roll < 0.01f) w.Feature[i] = F.Driftwood;
                    else if (roll < 0.014f) w.Feature[i] = F.Crab;
                    else if (roll < 0.016f && w.Temp[i] > 0.6f) w.Feature[i] = F.Palm;
                }
                else if (t == T.GravelShore)
                {
                    if (roll < 0.01f) w.Feature[i] = F.Driftwood;
                    else if (roll < 0.013f) w.Feature[i] = rng.Chance(0.6f) ? F.Seal : F.Penguin;
                }
                else if (t == T.FeyGrass)
                {
                    if (roll < 0.18f) w.Feature[i] = F.FeyTree;
                    else if (roll < 0.24f) w.Feature[i] = F.Flowers;
                    else if (roll < 0.26f) w.Feature[i] = F.Mushroom;
                    else if (roll < 0.268f) w.Feature[i] = rng.Pick(FeyFauna);
                }
                else if (t == T.MushSoil)
                {
                    if (roll < 0.20f) w.Feature[i] = F.GlowShroom;
                    else if (roll < 0.30f) w.Feature[i] = F.Mushroom;
                    else if (roll < 0.303f) w.Feature[i] = rng.Chance(0.6f) ? F.Frog : F.Bat;
                }
                else if (t == T.CrystalFld)
                {
                    if (roll < 0.12f) w.Feature[i] = F.Crystal;
                    else if (roll < 0.122f) w.Feature[i] = F.Golem;
                }
                else if (t == T.Blight)
                {
                    if (roll < 0.06f) w.Feature[i] = F.DeadTree;
                    else if (roll < 0.08f) w.Feature[i] = F.Bones;
                    else if (roll < 0.084f) w.Feature[i] = rng.Chance(0.6f) ? F.Ghoul : F.Raven;
                }
                else if (t == T.Ash || t == T.Scorched)
                {
                    if (roll < 0.05f) w.Feature[i] = F.BurntTree;
                    else if (roll < 0.07f) w.Feature[i] = F.Embers;
                    else if (roll < 0.072f && t == T.Ash) w.Feature[i] = F.Elemental;
                }
                else if (t == T.Shallows)
                {
                    if (roll < 0.008f) w.Feature[i] = F.Fish;
                    else if (roll < 0.009f && w.Temp[i] > 0.4f) w.Feature[i] = F.Lilypad;
                }
                else if (t == T.Ocean)
                {
                    if (roll < 0.0025f) w.Feature[i] = F.Fish;
                    else if (roll < 0.0027f) w.Feature[i] = F.Whale;
                }
                else if (t == T.Lake || t == T.River)
                {
                    if (roll < 0.01f) w.Feature[i] = F.Fish;
                    else if (roll < 0.013f && w.Temp[i] > 0.5f) w.Feature[i] = F.Lilypad;
                }
            }
        });
    }

    private static readonly ushort[] ForestUnder = { F.Fern, F.BerryBush, F.Mushroom, F.Shrub, F.Flowers };
    private static readonly ushort[] PlainsFauna = { F.Deer, F.Rabbit, F.Fox, F.Boar, F.Horse };
    private static readonly ushort[] SwampFauna = { F.Frog, F.Croc, F.Snake, F.Wisp };
    private static readonly ushort[] FeyFauna = { F.Pixie, F.Deer, F.Unicorn, F.Wisp };

    /// Each world grows a handful of species found nowhere else; finding one
    /// is its own reward. The legend is re-skinned per world.
    public static void UniqueFlora(World w, Rng rng)
    {
        string[] glyphs = { "❀", "Ψ", "ψ", "µ", "¥", "§", "♣", "τ" };
        string[] colors = { "#4ad8ff", "#ff6ad8", "#ffd84a", "#9dff4a", "#ff8c3a", "#c89dff", "#5affb4", "#ff5a5a" };
        var used = new HashSet<string>();
        for (int k = 0; k < F.UniquePlants.Length; k++)
        {
            string name = Names.Plant(rng);
            int guard = 0;
            while (used.Contains(name) && guard++ < 20) name = Names.Plant(rng);
            used.Add(name);
            F.Rename(F.UniquePlants[k], name, glyphs[rng.Next(glyphs.Length)], colors[k]);

            var (cx, cy) = FindSpot(w, rng, 6000, (x, y) => IsPlainLand(w, x, y) && !w.IsReserved(x, y) && !w.IsRoad(x, y));
            if (cx < 0) continue;
            int n = 6 + rng.Next(9);
            for (int p = 0; p < n * 4 && n > 0; p++)
            {
                int x = cx + rng.Range(-4, 5), y = cy + rng.Range(-4, 5);
                if (World.In(x, y) && !w.IsWater(x, y) && !w.IsStructure(x, y)) { w.SetFeat(x, y, F.UniquePlants[k]); n--; }
            }
            w.Reserve(cx, cy, 6);
            w.AddPoi("unique flora", $"Grove of {name}", cx, cy, $"The only place in the world where the {name} grows.");
        }
    }

    /// Name the 20x20 regions after their dominant character.
    public static void NameRegions(World w, Rng rng)
    {
        for (int ry = 0; ry < World.RegionsY; ry++)
            for (int rx = 0; rx < World.RegionsX; rx++)
            {
                var hist = new Dictionary<string, int>();
                for (int sy = 6; sy < World.RegionSize; sy += 13)
                    for (int sx = 6; sx < World.RegionSize; sx += 13)
                    {
                        byte t = w.Ter(rx * World.RegionSize + sx, ry * World.RegionSize + sy);
                        string k =
                            t == T.DeepOcean || t == T.Ocean || t == T.Shallows ? "ocean" :
                            t == T.Mountain || t == T.Alpine || t == T.Scree || t == T.Hills ? "mountain" :
                            t == T.Forest || t == T.DenseForest || t == T.Jungle || t == T.Taiga ? "forest" :
                            t == T.Sand || t == T.RockyDesert || t == T.Badlands ? "desert" :
                            t == T.Swamp || t == T.Marsh ? "swamp" :
                            t == T.Snow || t == T.Ice || t == T.Tundra ? "snow" :
                            t == T.Ash || t == T.Lava || t == T.LavaRock || t == T.Scorched ? "volcanic" :
                            "plains";
                        hist[k] = hist.GetValueOrDefault(k) + 1;
                    }
                string flavor = hist.OrderByDescending(p => p.Value).First().Key;
                int ri = ry * World.RegionsX + rx;
                w.RegionNames[ri] = CultureRegionNames.TryGetValue(ri, out var claimed) ? claimed : Names.Region(rng, flavor);
            }
    }
}
