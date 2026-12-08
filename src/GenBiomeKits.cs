namespace WorldGen;

/// Each biome gets its own way of being inhabited. Desert: qanat well-lines
/// marching to a green patch, salt works on the dry lakebeds. Swamp: boardwalks and stilt villages. Tundra: whalebone
/// camps, ice caves, aurora stones.
public static partial class Gen
{
    public static void BiomeKits(World w, Rng rng)
    {
        Qanats(w, rng);
        SaltWorks(w, rng);
        StiltVillages(w, rng);
        Boardwalks(w, rng);
        WhaleboneCamps(w, rng);
        IceCaves(w, rng);
        AuroraStones(w, rng);
    }

    private static bool Deserty(byte t) => t == T.Sand || t == T.RockyDesert || t == T.Badlands;
    private static bool Swampy(byte t) => t == T.Swamp || t == T.Marsh;
    private static bool Tundral(byte t) => t == T.Tundra || t == T.Snow;

    // ------------------------------------------------------------ the desert

    private static void Qanats(World w, Rng rng)
    {
        int placed = 0;
        for (int tries = 0; tries < 12000 && placed < 2; tries++)
        {
            int cx = rng.Range(40, W - 40), cy = rng.Range(40, H - 40);
            if (!Deserty(w.Ter(cx, cy)) || !LandClear(w, cx, cy, 5)) continue;
            double a = rng.Double() * Math.PI * 2;
            double ca = Math.Cos(a), sa = Math.Sin(a);
            int len = 30 + rng.Next(14);
            // the line must stay in desert and end clear
            int ex = cx + (int)(ca * len), ey = cy + (int)(sa * len);
            if (!World.In(ex - 4, ey - 4) || !World.In(ex + 4, ey + 4)) continue;
            if (!Deserty(w.Ter(ex, ey)) || !LandClear(w, ex, ey, 4)) continue;

            bool ok = true;
            for (int i = 0; i <= len && ok; i += 6)
            {
                int x = cx + (int)(ca * i), y = cy + (int)(sa * i);
                if (w.IsWater(x, y) || w.IsStructure(x, y) || w.IsReserved(x, y) || w.IsRoad(x, y)) ok = false;
            }
            if (!ok) continue;
            for (int i = 0; i <= len; i += 6)
            {
                int x = cx + (int)(ca * i), y = cy + (int)(sa * i);
                w.SetFeat(x, y, F.Well);
            }
            // the green it feeds
            for (int dy = -3; dy <= 3; dy++)
                for (int dx = -3; dx <= 3; dx++)
                {
                    int x = ex + dx, y = ey + dy;
                    if (dx * dx + dy * dy > 10 || w.Feat(x, y) != F.None) continue;
                    w.SetTer(x, y, T.Grass);
                    ulong h = Rng.Hash((ulong)x, (ulong)(y + 61));
                    if (h % 5 == 0) w.SetFeat(x, y, F.Palm);
                    else if (h % 7 == 0) w.SetFeat(x, y, F.Crops);
                }
            PutIfEmpty(w, ex, ey, F.Villager);
            w.Reserve(cx, cy, 3); w.Reserve(ex, ey, 5);
            w.AddPoi("qanat", $"the {Names.Town(rng)} Qanat", cx, cy,
                "A dead-straight line of well-mouths marching across the sand. Underneath, water walks to the garden at the far end.");
            placed++;
        }
    }

    private static void SaltWorks(World w, Rng rng)
    {
        int placed = 0;
        for (int tries = 0; tries < 12000 && placed < 2; tries++)
        {
            int cx = rng.Range(30, W - 30), cy = rng.Range(30, H - 30);
            if (!Deserty(w.Ter(cx, cy)) || !LandClear(w, cx, cy, 8)) continue;
            // the pan: blinding white flat
            for (int dy = -6; dy <= 6; dy++)
                for (int dx = -6; dx <= 6; dx++)
                {
                    int x = cx + dx, y = cy + dy;
                    float d = MathF.Sqrt(dx * dx + dy * dy);
                    if (d > 4.5f + Rng.Hash((ulong)x, (ulong)(y + 71)) % 3) continue;
                    w.SetTer(x, y, T.Beach); w.SetFeat(x, y, F.None);
                }
            for (int k = 0; k < 4; k++)
                PutIfEmpty(w, cx + rng.Range(-3, 4), cy + rng.Range(-3, 4), F.SaltPile);
            Sprinkle(w, rng, cx, cy, 4, F.Villager, 3);
            PutIfEmpty(w, cx + 5, cy, F.Cart);
            PutIfEmpty(w, cx - 5, cy + 1, F.Barrel);
            w.Reserve(cx, cy, 8);
            w.AddPoi("salt works", $"{Names.Town(rng)} Salt Pans", cx, cy,
                "A dried lake scraped into heaps of white gold. The diggers squint; everything here squints.");
            placed++;
        }
    }

    // ------------------------------------------------------------- the swamp

    private static void StiltVillages(World w, Rng rng)
    {
        // wet ground is rare on some seeds: gather it all up front
        var wetSpots = new List<(int x, int y)>();
        for (int y = 30; y < H - 30; y += 2)
            for (int x = 30; x < W - 30; x += 2)
            {
                byte t = w.Ter(x, y);
                if (Swampy(t) || t == T.Lake) wetSpots.Add((x, y));
            }
        for (int i = wetSpots.Count - 1; i > 0; i--)
        { int j = rng.Next(i + 1); (wetSpots[i], wetSpots[j]) = (wetSpots[j], wetSpots[i]); }
        int placed = 0;
        // two passes: picky, then taking what the seed offers
        for (int pass = 0; pass < 2 && placed < 2; pass++)
        foreach (var (cx, cy) in wetSpots)
        {
            if (placed >= 2) break;
            int need = pass == 0 ? 28 : 20;
            if (w.IsReserved(cx, cy)) continue;
            if (!FitsRegion(cx, cy, 12)) continue;
            int wet = 0; bool bad = false;
            for (int dy = -8; dy <= 8; dy += 2)
                for (int dx = -8; dx <= 8; dx += 2)
                {
                    byte tt = w.Ter(Math.Clamp(cx + dx, 0, W - 1), Math.Clamp(cy + dy, 0, H - 1));
                    if (tt == T.CaveFloor || tt == T.Ocean || tt == T.DeepOcean || Mountainish(w, Math.Clamp(cx + dx, 0, W - 1), Math.Clamp(cy + dy, 0, H - 1))) bad = true;
                    if (Swampy(tt) || w.IsWater(Math.Clamp(cx + dx, 0, W - 1), Math.Clamp(cy + dy, 0, H - 1))) wet++;
                }
            if (bad || wet < need) continue;
            bool busy = false;
            for (int dy = -9; dy <= 9 && !busy; dy += 3)
                for (int dx = -9; dx <= 9 && !busy; dx += 3)
                    if (w.IsStructure(cx + dx, cy + dy) || w.IsReserved(cx + dx, cy + dy)) busy = true;
            if (busy) continue;

            string name = Names.Town(rng);
            int huts = 5 + rng.Next(3);
            var pads = new List<(int x, int y)>();
            for (int k = 0; k < huts; k++)
            {
                double a = Math.PI * 2 * k / huts + rng.Double() * 0.5;
                int hx = cx + (int)(Math.Cos(a) * (4 + rng.Next(4))), hy = cy + (int)(Math.Sin(a) * (4 + rng.Next(3)));
                for (int y = hy - 1; y <= hy + 1; y++)
                    for (int x = hx - 1; x <= hx + 1; x++)
                    {
                        w.SetTer(x, y, T.FloorWood); w.Unflag(x, y, 1); w.Flag(x, y, 4);
                        bool edge = x != hx || y != hy;
                        w.SetFeat(x, y, edge && Rng.Hash((ulong)x, (ulong)(y + 83)) % 3 != 0 ? F.WallWood : F.None);
                    }
                w.SetFeat(hx, hy, F.Bed);
                pads.Add((hx, hy));
            }
            // boardwalks between pads, and a dock with boats
            foreach (var (hx, hy) in pads) Boardwalk(w, cx, cy, hx, hy);
            w.SetTer(cx, cy, T.FloorWood); w.Unflag(cx, cy, 1); w.Flag(cx, cy, 4); w.SetFeat(cx, cy, F.Campfire);
            PutIfEmpty(w, cx + 1, cy, F.Fisher);
            PutIfEmpty(w, cx - 1, cy + 1, F.Fisher);
            var (dx2, dy2) = pads[0];
            PutIfEmpty(w, dx2 + 2, dy2, F.Boat);
            Sprinkle(w, rng, cx, cy, 8, F.Frog, 3);
            w.Reserve(cx, cy, 11);
            w.AddPoi("stilt village", name, cx, cy,
                "Huts on poles over the wet, laced together with planks. Dry feet are a local obsession.");
            placed++;
        }
    }

    private static void Boardwalk(World w, int x0, int y0, int x1, int y1)
    {
        int steps = Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0));
        for (int i = 0; i <= steps; i++)
        {
            float t = steps == 0 ? 0 : i / (float)steps;
            int x = x0 + (int)MathF.Round((x1 - x0) * t), y = y0 + (int)MathF.Round((y1 - y0) * t);
            if (!World.In(x, y) || w.IsStructure(x, y)) continue;
            w.SetTer(x, y, T.FloorWood); w.Unflag(x, y, 1); w.SetFeat(x, y, F.None);
        }
    }

    private static void Boardwalks(World w, Rng rng)
    {
        // lone plank trails crossing bad ground between two dry shoulders
        int placed = 0;
        for (int tries = 0; tries < 12000 && placed < 3; tries++)
        {
            int cx = rng.Range(30, W - 30), cy = rng.Range(30, H - 30);
            if (!Swampy(w.Ter(cx, cy)) || w.IsReserved(cx, cy)) continue;
            double a = rng.Double() * Math.PI;
            double ca = Math.Cos(a), sa = Math.Sin(a);
            // walk both ways to dry land
            (int x, int y)? End(int dir)
            {
                for (int i = 1; i <= 26; i++)
                {
                    int x = cx + (int)(ca * i * dir), y = cy + (int)(sa * i * dir);
                    if (!World.In(x, y) || w.IsStructure(x, y) || w.IsReserved(x, y)) return null;
                    byte t = w.Ter(x, y);
                    if (!Swampy(t) && !w.IsWater(x, y)) return (x, y);
                }
                return null;
            }
            var e1 = End(1); var e2 = End(-1);
            if (e1 == null || e2 == null) continue;
            int span = Math.Abs(e1.Value.x - e2.Value.x) + Math.Abs(e1.Value.y - e2.Value.y);
            if (span < 14) continue;
            Boardwalk(w, e1.Value.x, e1.Value.y, e2.Value.x, e2.Value.y);
            PutIfEmpty(w, e1.Value.x, e1.Value.y, F.Signpost);
            placed++;
        }
    }

    // ------------------------------------------------------------ the tundra

    private static void WhaleboneCamps(World w, Rng rng)
    {
        int placed = 0;
        for (int tries = 0; tries < 12000 && placed < 3; tries++)
        {
            int cx = rng.Range(30, W - 30), cy = rng.Range(30, H - 30);
            if (!Tundral(w.Ter(cx, cy)) || !LandClear(w, cx, cy, 6)) continue;
            // near the sea: that's where whales are
            bool sea = false;
            for (int dy = -12; dy <= 12 && !sea; dy += 3)
                for (int dx = -12; dx <= 12 && !sea; dx += 3)
                {
                    byte t = w.Ter(Math.Clamp(cx + dx, 0, W - 1), Math.Clamp(cy + dy, 0, H - 1));
                    if (t == T.Ocean || t == T.Shallows) sea = true;
                }
            if (!sea) continue;

            // the arches: ribs of something enormous, raised as a hall's frame
            for (int k = 0; k < 4; k++)
            {
                w.SetFeat(cx - 3 + k * 2, cy - 1, F.WhaleBone);
                w.SetFeat(cx - 3 + k * 2, cy + 1, F.WhaleBone);
            }
            w.SetFeat(cx - 1, cy, F.Campfire);
            PutIfEmpty(w, cx + 4, cy - 2, F.Tent); PutIfEmpty(w, cx - 5, cy + 2, F.Tent);
            Sprinkle(w, rng, cx, cy, 5, F.Hunter, 2);
            Sprinkle(w, rng, cx, cy, 5, F.Bones, 3);
            PutIfEmpty(w, cx + 3, cy + 2, F.Boat);
            w.Reserve(cx, cy, 7);
            w.AddPoi("whalebone camp", $"{Names.Figure(rng)}'s Camp", cx, cy,
                "A hall framed in the ribs of something the sea gave up. The hunters wait for it to give up another.");
            placed++;
        }
    }

    private static void IceCaves(World w, Rng rng)
    {
        int placed = 0;
        for (int tries = 0; tries < 12000 && placed < 3; tries++)
        {
            int cx = rng.Range(30, W - 30), cy = rng.Range(30, H - 30);
            byte t = w.Ter(cx, cy);
            if (t != T.Snow && t != T.Ice) continue;
            if (!LandClear(w, cx, cy, 5)) continue;
            for (int dy = -3; dy <= 3; dy++)
                for (int dx = -3; dx <= 3; dx++)
                {
                    if (dx * dx + dy * dy > 9) continue;
                    w.SetTer(cx + dx, cy + dy, T.Ice); w.SetFeat(cx + dx, cy + dy, F.None);
                }
            w.SetFeat(cx, cy, F.CaveMouth);
            foreach (var (ox, oy) in new[] { (-2, -1), (2, 0), (0, 2), (-1, 2), (2, -2) })
                if (Rng.Hash((ulong)(cx + ox), (ulong)(cy + oy)) % 3 != 0) w.SetFeat(cx + ox, cy + oy, F.Crystal);
            w.Reserve(cx, cy, 5);
            w.AddPoi("ice cave", $"the {Names.Adjective(rng)} Throat", cx, cy,
                "A mouth in the blue ice, breathing cold. The light inside comes from the walls.");
            placed++;
        }
    }

    private static void AuroraStones(World w, Rng rng)
    {
        int placed = 0;
        for (int tries = 0; tries < 12000 && placed < 2; tries++)
        {
            int cx = rng.Range(30, W - 30), cy = rng.Range(30, H - 30);
            if (w.Ter(cx, cy) != T.Tundra || !LandClear(w, cx, cy, 6)) continue;
            Ring(w, rng, cx, cy, 4f, F.StandingStone, 9, 0.12f);
            w.SetFeat(cx, cy, F.Altar);
            Sprinkle(w, rng, cx, cy, 5, F.Wisp, 3);
            w.Reserve(cx, cy, 6);
            w.AddPoi("aurora stones", $"the {Names.Adjective(rng)} Lights", cx, cy,
                "A stone ring under a sky that won't hold still. The lights come down to look at themselves.");
            placed++;
        }
    }
}
