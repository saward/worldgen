namespace WorldGen;

/// Magic of place, no backstory attached: sighting stones that align across
/// kilometres, a circle where it is always raining, a mirage that promises
/// water, stones the wind plays like pipes, and a hill that never learned
/// about winter.
public static partial class Gen
{
    public static void Anomalies(World w, Rng rng)
    {
        LeyLines(w, rng);
        RainCircles(w, rng);
        Mirages(w, rng);
        SingingStones(w, rng);
        WarmHills(w, rng);
    }

    /// Standing stones you can genuinely sight along: one straight line,
    /// stations tens of tiles apart, far ends marked in the POI list.
    private static void LeyLines(World w, Rng rng)
    {
        int lines = 0;
        for (int tries = 0; tries < 400 && lines < 2; tries++)
        {
            int x0 = rng.Range(100, W - 100), y0 = rng.Range(100, H - 100);
            if (w.IsWater(x0, y0)) continue;
            double a = rng.Double() * Math.PI;
            double ca = Math.Cos(a), sa = Math.Sin(a);
            int len = 320 + rng.Next(240);
            if (!World.In(x0 + (int)(ca * len), y0 + (int)(sa * len))) continue;

            var stones = new List<(int x, int y)>();
            int gap = 48 + rng.Next(22);
            for (int i = 0; i <= len; i += gap)
            {
                int x = x0 + (int)(ca * i), y = y0 + (int)(sa * i);
                // nudge to the nearest decent ground without leaving the line's width
                bool put = false;
                for (int r = 0; r <= 2 && !put; r++)
                    for (int dy = -r; dy <= r && !put; dy++)
                        for (int dx = -r; dx <= r && !put; dx++)
                        {
                            int sx = x + dx, sy = y + dy;
                            if (!World.In(sx, sy) || w.IsWater(sx, sy) || w.IsStructure(sx, sy)) continue;
                            if (w.IsReserved(sx, sy) || w.Feat(sx, sy) != F.None) continue;
                            byte t = w.Ter(sx, sy);
                            if (t == T.Lava || t == T.CaveFloor) continue;
                            w.SetFeat(sx, sy, F.StandingStone);
                            stones.Add((sx, sy));
                            put = true;
                        }
            }
            if (stones.Count < 5)
            {
                foreach (var (sx, sy) in stones) w.SetFeat(sx, sy, F.None); // undo a failed line
                continue;
            }
            var first = stones[0]; var last = stones[^1];
            w.Reserve(first.x, first.y, 2); w.Reserve(last.x, last.y, 2);
            string name = Names.Adjective(rng);
            string Dir(int dx, int dy)
            {
                string ns = dy < -Math.Abs(dx) / 2 ? "north" : dy > Math.Abs(dx) / 2 ? "south" : "";
                string ew = dx < -Math.Abs(dy) / 2 ? "west" : dx > Math.Abs(dy) / 2 ? "east" : "";
                return ns.Length > 0 && ew.Length > 0 ? $"{ns}-{ew}" : ns + ew;
            }
            string d1 = Dir(first.x - last.x, first.y - last.y), d2 = Dir(last.x - first.x, last.y - first.y);
            w.AddPoi("ley stone", $"the {name} Line ({d1} end)", first.x, first.y,
                $"A sighting stone. Put your eye to the notch: {stones.Count - 1} more stand in a dead-straight line {d2}ward.");
            w.AddPoi("ley stone", $"the {name} Line ({d2} end)", last.x, last.y,
                $"The far anchor of a line of {stones.Count} stones. Nobody has found what it points at. Both ends point at each other.");
            lines++;
        }
    }

    private static void RainCircles(World w, Rng rng)
    {
        int placed = 0;
        for (int tries = 0; tries < 12000 && placed < 2; tries++)
        {
            int cx = rng.Range(30, W - 30), cy = rng.Range(30, H - 30);
            byte t = w.Ter(cx, cy);
            if (t != T.Grass && t != T.Meadow && t != T.Forest) continue;
            if (!LandClear(w, cx, cy, 7)) continue;
            for (int dy = -5; dy <= 5; dy++)
                for (int dx = -5; dx <= 5; dx++)
                {
                    int x = cx + dx, y = cy + dy;
                    float d = MathF.Sqrt(dx * dx + dy * dy);
                    if (d > 4.2f + Rng.Hash((ulong)x, (ulong)(y + 97)) % 2) continue;
                    ulong h = Rng.Hash((ulong)(x * 3), (ulong)(y * 17));
                    if (h % 11 == 0) { w.SetTer(x, y, T.Lake); w.Flag(x, y, 1); w.SetFeat(x, y, F.None); }
                    else { w.SetTer(x, y, T.Marsh); w.SetFeat(x, y, h % 6 == 0 ? F.Mushroom : F.None); }
                }
            Sprinkle(w, rng, cx, cy, 4, F.Steam, 4);
            Sprinkle(w, rng, cx, cy, 4, F.Frog, 2);
            w.Reserve(cx, cy, 7);
            w.AddPoi("rain circle", $"the {Names.Adjective(rng)} Rain", cx, cy,
                "It is raining here, gently, out of a clear sky. It is always raining here. The frogs are philosophical about it.");
            placed++;
        }
    }

    private static void Mirages(World w, Rng rng)
    {
        int placed = 0;
        for (int tries = 0; tries < 12000 && placed < 2; tries++)
        {
            int cx = rng.Range(30, W - 30), cy = rng.Range(30, H - 30);
            if (w.Ter(cx, cy) != T.Sand || !LandClear(w, cx, cy, 7)) continue;
            // from a distance: a blue shimmer ringed in palms. up close: no.
            for (int dy = -3; dy <= 3; dy++)
                for (int dx = -3; dx <= 3; dx++)
                {
                    if (dx * dx + dy * dy > 8) continue;
                    w.SetTer(cx + dx, cy + dy, T.CrystalFld); w.SetFeat(cx + dx, cy + dy, F.None);
                }
            Ring(w, rng, cx, cy, 4.5f, F.Palm, 10, 0.3f);
            w.SetFeat(cx, cy, F.DeadTree);
            PutIfEmpty(w, cx + 1, cy, F.Bones);
            PutIfEmpty(w, cx - 1, cy + 1, F.Bones);
            PutIfEmpty(w, cx, cy - 2, F.Vulture);
            w.Reserve(cx, cy, 6);
            w.AddPoi("mirage", $"the {Names.Adjective(rng)} Promise", cx, cy,
                "From the dunes: palms and blue water. From here: a glittering pan of dead glass, old bones, and a very patient vulture.");
            placed++;
        }
    }

    private static void SingingStones(World w, Rng rng)
    {
        int placed = 0;
        for (int tries = 0; tries < 12000 && placed < 2; tries++)
        {
            int cx = rng.Range(30, W - 30), cy = rng.Range(30, H - 30);
            byte t = w.Ter(cx, cy);
            if (t != T.Hills && t != T.Scree && t != T.Shrubland && t != T.Savanna) continue;
            if (!LandClear(w, cx, cy, 6)) continue;
            Ring(w, rng, cx, cy, 3.6f, F.StandingStone, 6, 0.0f);
            w.SetFeat(cx, cy, F.Boulder);
            w.Reserve(cx, cy, 6);
            w.AddPoi("singing stones", $"the {Names.Adjective(rng)} Choir", cx, cy,
                "Six bored-through stones. When the wind moves, they sing — low, patient, and not quite in tune with each other.");
            placed++;
        }
    }

    private static void WarmHills(World w, Rng rng)
    {
        int placed = 0;
        for (int tries = 0; tries < 12000 && placed < 2; tries++)
        {
            int cx = rng.Range(30, W - 30), cy = rng.Range(30, H - 30);
            byte t = w.Ter(cx, cy);
            if (t != T.Snow && t != T.Tundra) continue;
            if (Mountainish(w, cx, cy) || !LandClear(w, cx, cy, 7)) continue;
            for (int dy = -5; dy <= 5; dy++)
                for (int dx = -5; dx <= 5; dx++)
                {
                    int x = cx + dx, y = cy + dy;
                    float d = MathF.Sqrt(dx * dx + dy * dy);
                    if (d > 4.3f + Rng.Hash((ulong)x, (ulong)(y + 53)) % 2) continue;
                    w.SetTer(x, y, T.Meadow);
                    ulong h = Rng.Hash((ulong)(x * 29), (ulong)(y * 31));
                    w.SetFeat(x, y, h % 7 == 0 ? F.Flowers : F.None);
                }
            Ring(w, rng, cx, cy, 5f, F.Steam, 8, 0.4f);
            Sprinkle(w, rng, cx, cy, 3, F.Rabbit, 3);
            PutIfEmpty(w, cx, cy, F.Deer);
            w.Reserve(cx, cy, 7);
            w.AddPoi("warm hill", $"the {Names.Adjective(rng)} Hearth", cx, cy,
                "Green grass in a white world. The ground is faintly warm underfoot, and the flowers never learned about winter.");
            placed++;
        }
    }
}
