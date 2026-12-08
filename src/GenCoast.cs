namespace WorldGen;

/// The coast works for a living too: smuggler coves with hidden trails,
/// reef fields that wreck ships in visible clusters, sea stacks with nesting
/// harpies, tidal flats with clam-diggers, and sails out on the deep water.
public static partial class Gen
{
    public static void CoastLife(World w, Rng rng)
    {
        // the working set: beach tiles touching open water
        var beach = new List<(int x, int y)>();
        for (int y = 12; y < H - 12; y += 1)
            for (int x = 12; x < W - 12; x += 1)
            {
                byte t = w.Ter(x, y);
                if (t != T.Beach && t != T.GravelShore) continue;
                if (w.Ter(x + 1, y) == T.Shallows || w.Ter(x - 1, y) == T.Shallows ||
                    w.Ter(x, y + 1) == T.Shallows || w.Ter(x, y - 1) == T.Shallows)
                    beach.Add((x, y));
            }
        if (beach.Count < 50) return;

        SmugglerCoves(w, rng, beach);
        Reefs(w, rng, beach);
        SeaStacks(w, rng, beach);
        TidalFlats(w, rng, beach);

        // sails on the deep water
        int ships = 0;
        for (int tries = 0; tries < 20000 && ships < 8; tries++)
        {
            int x = rng.Range(20, W - 20), y = rng.Range(20, H - 20);
            byte t = w.Ter(x, y);
            if (t != T.Ocean && t != T.DeepOcean) continue;
            bool clear = true;
            for (int dy = -3; dy <= 3 && clear; dy++)
                for (int dx = -3; dx <= 3 && clear; dx++)
                    if (!w.IsWater(x + dx, y + dy) || w.Feat(x + dx, y + dy) != F.None) clear = false;
            if (!clear) continue;
            w.SetFeat(x, y, F.Ship);
            ships++;
        }
    }

    private static void SmugglerCoves(World w, Rng rng, List<(int x, int y)> beach)
    {
        int placed = 0;
        for (int tries = 0; tries < 8000 && placed < 4; tries++)
        {
            var (cx, cy) = beach[rng.Next(beach.Count)];
            if (w.IsReserved(cx, cy) || !FitsRegion(cx, cy, 8)) continue;
            // wants cover inland: hills or woods within 8
            bool cover = false;
            int ix = 0, iy = 0;
            for (int dy = -8; dy <= 8 && !cover; dy += 2)
                for (int dx = -8; dx <= 8 && !cover; dx += 2)
                {
                    byte t = w.Ter(Math.Clamp(cx + dx, 0, W - 1), Math.Clamp(cy + dy, 0, H - 1));
                    if (t == T.Hills || t == T.Forest || t == T.DenseForest || t == T.Mountain)
                    { cover = true; ix = cx + dx; iy = cy + dy; }
                }
            if (!cover) continue;
            bool busy = false;
            for (int dy = -6; dy <= 6 && !busy; dy += 2)
                for (int dx = -6; dx <= 6 && !busy; dx += 2)
                    if (w.IsStructure(cx + dx, cy + dy) || w.IsReserved(cx + dx, cy + dy)) busy = true;
            if (busy) continue;

            w.SetFeat(cx, cy, F.CaveMouth);
            PutNear(w, rng, cx, cy, F.Crate);
            PutNear(w, rng, cx, cy, F.Barrel);
            PutNear(w, rng, cx, cy, F.Lantern);
            // a boat pulled up on the sand, and a lookout's embers
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                if (w.Ter(cx + dx, cy + dy) == T.Shallows) { w.SetFeat(cx + dx, cy + dy, F.Boat); break; }
            if (rng.Chance(0.6f)) PutNear(w, rng, cx, cy, F.Embers);
            if (rng.Chance(0.5f)) PutNear(w, rng, cx, cy, F.Bandit);
            // the hidden way in, dotted toward cover
            SceneTrail(w, cx, cy, ix, iy, 0.4f);
            w.Reserve(cx, cy, 6);
            w.AddPoi("smuggler cove", $"{Names.Adjective(rng)} Cove", cx, cy,
                "Crates above the tideline and a lantern nobody lights twice. The path inland pretends not to exist.");
            placed++;
        }
    }

    private static void Reefs(World w, Rng rng, List<(int x, int y)> beach)
    {
        int placed = 0;
        for (int tries = 0; tries < 8000 && placed < 5; tries++)
        {
            var (bx, by) = beach[rng.Next(beach.Count)];
            // walk out to sea a little
            int cx = bx + rng.Range(-14, 15), cy = by + rng.Range(-14, 15);
            if (!World.In(cx, cy) || w.Ter(cx, cy) != T.Shallows || w.IsReserved(cx, cy)) continue;
            bool allWater = true;
            for (int dy = -4; dy <= 4 && allWater; dy += 2)
                for (int dx = -4; dx <= 4 && allWater; dx += 2)
                    if (!w.IsWater(cx + dx, cy + dy)) allWater = false;
            if (!allWater || !FitsRegion(cx, cy, 6)) continue;

            for (int dy = -4; dy <= 4; dy++)
                for (int dx = -4; dx <= 4; dx++)
                {
                    int x = cx + dx, y = cy + dy;
                    if (w.Ter(x, y) != T.Shallows || w.Feat(x, y) != F.None) continue;
                    ulong h = Rng.Hash((ulong)(x * 5), (ulong)(y * 11));
                    float d = MathF.Sqrt(dx * dx + dy * dy);
                    if (d < 4.2f && h % 5 < 2) w.SetFeat(x, y, F.RockPile);
                    else if (d < 3f && h % 17 == 0) w.SetFeat(x, y, F.Fish);
                }
            w.SetFeat(cx, cy, F.Shipwreck);
            var (wx, wy) = (cx + rng.Range(-3, 4), cy + rng.Range(-3, 4));
            if (w.Ter(wx, wy) == T.Shallows && w.Feat(wx, wy) == F.None && rng.Chance(0.6f))
                w.SetFeat(wx, wy, F.Shipwreck);
            w.Reserve(cx, cy, 5);
            w.AddPoi("reef", $"the {Names.Adjective(rng)} Teeth", cx, cy,
                "Rocks that barely break the surface, and the masts of ships that found them.");
            placed++;
        }
    }

    private static void SeaStacks(World w, Rng rng, List<(int x, int y)> beach)
    {
        int placed = 0;
        for (int tries = 0; tries < 8000 && placed < 5; tries++)
        {
            var (bx, by) = beach[rng.Next(beach.Count)];
            int cx = bx + rng.Range(-10, 11), cy = by + rng.Range(-10, 11);
            if (!World.In(cx, cy) || w.Ter(cx, cy) != T.Shallows || w.IsReserved(cx, cy) || !FitsRegion(cx, cy, 5)) continue;
            bool allWater = true;
            for (int dy = -3; dy <= 3 && allWater; dy++)
                for (int dx = -3; dx <= 3 && allWater; dx++)
                    if (!w.IsWater(cx + dx, cy + dy) || w.Feat(cx + dx, cy + dy) != F.None) allWater = false;
            if (!allWater) continue;

            int stacks = 3 + rng.Next(3);
            var spots = new List<(int x, int y)>();
            for (int k = 0; k < stacks * 3 && spots.Count < stacks; k++)
            {
                int x = cx + rng.Range(-3, 4), y = cy + rng.Range(-3, 4);
                if (w.Ter(x, y) != T.Shallows || w.Feat(x, y) != F.None) continue;
                bool apart = true;
                foreach (var s in spots) if (Math.Abs(s.x - x) <= 1 && Math.Abs(s.y - y) <= 1) apart = false;
                if (!apart) continue;
                w.SetTer(x, y, T.GravelShore); w.Unflag(x, y, 1);
                w.SetFeat(x, y, F.RockWall); w.Flag(x, y, 4);
                spots.Add((x, y));
            }
            if (spots.Count < 2) continue;
            // the harpy keeps the tallest one; gulls get the rest
            var (hx, hy) = spots[0];
            w.SetFeat(hx, hy, F.Harpy);
            if (spots.Count > 2) w.SetFeat(spots[1].x, spots[1].y, F.Eagle);
            PutNear(w, rng, hx, hy, F.Bones);
            w.Reserve(cx, cy, 5);
            w.AddPoi("sea stacks", $"the {Names.Adjective(rng)} Stacks", cx, cy,
                "Pillars of old coast the sea forgot to take. Something nests on the tallest and it is not a gull.");
            placed++;
        }
    }

    private static void TidalFlats(World w, Rng rng, List<(int x, int y)> beach)
    {
        int placed = 0;
        for (int tries = 0; tries < 8000 && placed < 4; tries++)
        {
            var (cx, cy) = beach[rng.Next(beach.Count)];
            if (w.IsReserved(cx, cy) || !FitsRegion(cx, cy, 8)) continue;
            // needs a broad gentle shore: lots of beach+shallows around
            int soft = 0, tot = 0;
            for (int dy = -6; dy <= 6; dy += 2)
                for (int dx = -6; dx <= 6; dx += 2)
                {
                    byte t = w.Ter(Math.Clamp(cx + dx, 0, W - 1), Math.Clamp(cy + dy, 0, H - 1));
                    tot++; if (t == T.Beach || t == T.Shallows || t == T.GravelShore) soft++;
                }
            if (soft < tot * 3 / 4) continue;
            bool busy = false;
            for (int dy = -6; dy <= 6 && !busy; dy += 3)
                for (int dx = -6; dx <= 6 && !busy; dx += 3)
                    if (w.IsStructure(cx + dx, cy + dy) || w.IsReserved(cx + dx, cy + dy)) busy = true;
            if (busy) continue;

            // the flats: wet gravel pocked with tide pools
            for (int dy = -6; dy <= 6; dy++)
                for (int dx = -6; dx <= 6; dx++)
                {
                    int x = cx + dx, y = cy + dy;
                    float d = MathF.Sqrt(dx * dx + dy * dy);
                    if (d > 5.5f + Rng.Hash((ulong)x, (ulong)(y + 31)) % 3) continue;
                    byte t = w.Ter(x, y);
                    if (t != T.Beach && t != T.Shallows) continue;
                    ulong h = Rng.Hash((ulong)(x * 13), (ulong)(y * 7));
                    if (t == T.Shallows && h % 4 != 0) continue;       // keep some channels
                    if (h % 9 == 0) { w.SetTer(x, y, T.Shallows); w.Flag(x, y, 1); w.SetFeat(x, y, F.None); }
                    else { w.SetTer(x, y, T.GravelShore); w.Unflag(x, y, 1); }
                }
            // the diggers, bent over their baskets
            int folk = 2 + rng.Next(2);
            for (int k = 0; k < folk * 4 && folk > 0; k++)
            {
                int x = cx + rng.Range(-4, 5), y = cy + rng.Range(-4, 5);
                if (w.IsWater(x, y) || w.Feat(x, y) != F.None) continue;
                w.SetFeat(x, y, F.Villager); folk--;
            }
            Sprinkle(w, rng, cx, cy, 5, F.Crab, 3);
            Sprinkle(w, rng, cx, cy, 5, F.Driftwood, 2);
            PutNear(w, rng, cx, cy, F.Barrel);
            w.Reserve(cx, cy, 7);
            w.AddPoi("tidal flats", $"{Names.Town(rng)} Flats", cx, cy,
                "The tide is out and the mud is full of dinner. Diggers work fast; the sea keeps its own hours.");
            placed++;
        }
    }
}
