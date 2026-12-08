using System.Diagnostics;

namespace WorldGen;

/// The conductor. Every stage is deterministic from the seed.
public static partial class Gen
{
    public static World Generate(ulong seed)
    {
        var sw = Stopwatch.StartNew();
        var w = new World(seed);
        var rng = new Rng(seed);

        var nBase = new Noise(rng.NextU64());
        var nWarp1 = new Noise(rng.NextU64());
        var nWarp2 = new Noise(rng.NextU64());
        var nRidge = new Noise(rng.NextU64());
        var nMask = new Noise(rng.NextU64());
        var nIsle = new Noise(rng.NextU64());
        var nT = new Noise(rng.NextU64());
        var nM = new Noise(rng.NextU64());
        var nDither = new Noise(rng.NextU64());
        var nPatch = new Noise(rng.NextU64());
        var nMeander = new Noise(rng.NextU64());
        var nShape = new Noise(rng.NextU64());
        var nDensity = new Noise(rng.NextU64());
        var nMosaic = new Noise(rng.NextU64());
        var nTower = new Noise(rng.NextU64());

        void Log(string stage) => Console.WriteLine($"[gen] {stage,-18} {sw.ElapsedMilliseconds,6} ms");

        Heightmap(w, nBase, nWarp1, nWarp2, nRidge, nMask, nIsle); Log("heightmap");
        Climate(w, nT, nM); Log("climate");
        Rivers(w, rng.Fork(), nMeander); Log("rivers");
        Biomes(w, nDither, nPatch); Log("biomes");
        Mosaic(w, nMosaic); Log("mosaic");
        VolcanicProvinces(w, rng.Fork(), nShape); Log("volcanic provinces");
        TowerOfYanel(w, rng.Fork(), nTower); Log("tower of yanel");
        Landmarks(w, rng.Fork()); Log("landmarks");
        SpecialBiomes(w, rng.Fork(), nShape); Log("special biomes");
        Caves(w, rng.Fork()); Log("caves");
        OreSeams(w, rng.Fork()); Log("ore seams");
        BuriedHalls(w, rng.Fork()); Log("buried halls");
        RiverLife(w, rng.Fork()); Log("river life");
        CoastLife(w, rng.Fork()); Log("coast life");
        PlaceSettlements(w, rng.Fork()); Log("settlements");
        CityExtras(w, rng.Fork()); Log("city extras");
        Cultures(w, rng.Fork()); Log("cultures");
        MountainPasses(w, rng.Fork()); Log("mountain passes");
        WildPois(w, rng.Fork()); Log("wild pois");
        ScenesWild(w, rng.Fork()); Log("scenes");
        ScenesEcology(w, rng.Fork()); Log("ecology");
        Roads(w, rng.Fork()); Log("roads");
        ScenesRoads(w, rng.Fork()); Log("road scenes");
        Countryside(w, rng.Fork()); Log("countryside");
        BiomeKits(w, rng.Fork()); Log("biome kits");
        Anomalies(w, rng.Fork()); Log("anomalies");
        UniqueFlora(w, rng.Fork()); Log("unique flora");
        Decor(w, rng.Fork(), nDensity); Log("decor");
        GuaranteeDensity(w, rng.Fork()); Log("density audit");
        MountainAccess(w, rng.Fork()); Log("mountain access");
        SolidRock(w); Log("solid rock");
        NameRegions(w, rng.Fork()); Log("region names");

        Console.WriteLine($"[gen] world {World.W}x{World.H}, seed {seed}: {w.Pois.Count} points of interest, {sw.ElapsedMilliseconds} ms total");
        return w;
    }
}
