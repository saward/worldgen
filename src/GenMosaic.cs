namespace WorldGen;

/// Stage 4b: the open-country mosaic. Pure grassland is the enemy — this pass
/// breaks plains into copses, proper woods, and pocket ponds, so "grassland"
/// means a patchwork you pick your way through, not a green void.
public static partial class Gen
{
    public static void Mosaic(World w, Noise copse)
    {
        Parallel.For(0, H, y =>
        {
            for (int x = 0; x < W; x++)
            {
                int i = World.Idx(x, y);
                byte t = w.Terrain[i];
                if (t != T.Grass && t != T.Meadow && t != T.Shrubland && t != T.Savanna) continue;
                float n = copse.Fbm(x / 55f, y / 55f, 4)
                          + copse.At(x / 9f + 40f, y / 9f) * 0.14f;   // ragged edges
                if (t == T.Savanna)
                {
                    if (n > 0.46f) w.Terrain[i] = T.Forest;      // sparse dry woods
                }
                else if (n > 0.34f)
                {
                    w.Terrain[i] = n > 0.50f ? T.DenseForest : T.Forest;
                }
                else if (n < -0.60f)
                {
                    w.Terrain[i] = T.Lake;                        // pocket ponds
                    w.Flags[i] |= 1;
                }
            }
        });
    }
}
