namespace WorldGen;

public sealed record Poi(string Type, string Name, int X, int Y, string Desc);

/// The generated world: a static moment in time. 20x20 regions of 128x128
/// tiles. Two visible layers (terrain + feature) plus the scalar fields the
/// generator worked from, kept for the inspector.
public sealed class World
{
    public const int RegionSize = 128;
    public const int RegionsX = 20;
    public const int RegionsY = 20;
    public const int W = RegionSize * RegionsX; // 2560
    public const int H = RegionSize * RegionsY; // 2560

    public readonly ulong Seed;
    public readonly byte[] Terrain = new byte[W * H];
    public readonly ushort[] Feature = new ushort[W * H];
    public readonly float[] Height = new float[W * H];
    public readonly float[] Temp = new float[W * H];
    public readonly float[] Moist = new float[W * H];

    // bit0: water  bit1: road  bit2: structure footprint (keep decor out)
    // bit3: POI exclusion zone  bit4: river
    public readonly byte[] Flags = new byte[W * H];

    public readonly List<Poi> Pois = new();
    public readonly string[] RegionNames = new string[RegionsX * RegionsY];
    public float SeaLevel;
    // elevation bands, set by Biomes as quantiles over land height
    public float HillLevel, MntLevel, PeakLevel;

    public World(ulong seed) { Seed = seed; }

    public static int Idx(int x, int y) => y * W + x;
    public static bool In(int x, int y) => x >= 0 && y >= 0 && x < W && y < H;

    public byte Ter(int x, int y) => Terrain[Idx(x, y)];
    public void SetTer(int x, int y, byte t) => Terrain[Idx(x, y)] = t;
    public ushort Feat(int x, int y) => Feature[Idx(x, y)];
    public void SetFeat(int x, int y, ushort f) => Feature[Idx(x, y)] = f;

    public bool IsWater(int x, int y) => (Flags[Idx(x, y)] & 1) != 0;
    public bool IsRoad(int x, int y) => (Flags[Idx(x, y)] & 2) != 0;
    public bool IsStructure(int x, int y) => (Flags[Idx(x, y)] & 4) != 0;
    public bool IsReserved(int x, int y) => (Flags[Idx(x, y)] & 8) != 0;
    public bool IsRiver(int x, int y) => (Flags[Idx(x, y)] & 16) != 0;
    public void Flag(int x, int y, byte bit) { Flags[Idx(x, y)] |= bit; }
    public void Unflag(int x, int y, byte bit) { Flags[Idx(x, y)] &= (byte)~bit; }

    /// Reserve a disc so later passes keep their hands off a POI's ground.
    public void Reserve(int cx, int cy, int r)
    {
        for (int y = Math.Max(0, cy - r); y <= Math.Min(H - 1, cy + r); y++)
            for (int x = Math.Max(0, cx - r); x <= Math.Min(W - 1, cx + r); x++)
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r)
                    Flag(x, y, 8);
    }

    public void AddPoi(string type, string name, int x, int y, string desc = "")
        => Pois.Add(new Poi(type, name, x, y, desc));
}
