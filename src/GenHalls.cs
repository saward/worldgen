namespace WorldGen;

/// Buried halls: architecture in the dark. Where cave systems are organic,
/// these are built — room-and-corridor complexes bored into the mountain
/// masses, entered through one carved doorway, with something worth the walk
/// in the room farthest from the light.
public static partial class Gen
{
    public static void BuriedHalls(World w, Rng rng)
    {
        var centers = new List<(int x, int y)>();
        int placed = 0;
        for (int tries = 0; tries < 30000 && placed < 5; tries++)
        {
            int cx = rng.Range(40, W - 40), cy = rng.Range(40, H - 40);
            if (!Mountainish(w, cx, cy) || w.IsReserved(cx, cy)) continue;
            bool crowded = false;
            foreach (var c in centers)
                if (Math.Abs(c.x - cx) + Math.Abs(c.y - cy) < 150) { crowded = true; break; }
            if (crowded) continue;
            if (CarveHall(w, rng, cx, cy)) { centers.Add((cx, cy)); placed++; }
        }
    }

    private static bool CarveHall(World w, Rng rng, int cx, int cy)
    {
        int hw = 12 + rng.Next(5), hh = 9 + rng.Next(4);
        if (!FitsRegion(cx, cy, Math.Max(hw, hh) + 2)) return false;
        if (!World.In(cx - hw - 2, cy - hh - 2) || !World.In(cx + hw + 2, cy + hh + 2)) return false;

        // the envelope must sit deep in solid mountain, clean of everything else
        int mnt = 0, tot = 0;
        for (int y = cy - hh - 2; y <= cy + hh + 2; y += 2)
            for (int x = cx - hw - 2; x <= cx + hw + 2; x += 2)
            {
                if (w.IsWater(x, y) || w.IsReserved(x, y) || w.IsStructure(x, y)) return false;
                tot++; if (Mountainish(w, x, y)) mnt++;
            }
        if (mnt * 100 < tot * 88) return false;

        // find the way out: from a side midpoint, straight to daylight
        Span<(int dx, int dy)> dirs = stackalloc[] { (0, 1), (0, -1), (1, 0), (-1, 0) };
        int doorX = -1, doorY = -1, mouthX = -1, mouthY = -1, ddx = 0, ddy = 0;
        for (int d = 0; d < 4 && mouthX < 0; d++)
        {
            var (dx, dy) = dirs[d];
            int sx = cx + dx * (hw + 1) * Math.Abs(dx) + 0, sy = cy + dy * (hh + 1);
            sx = cx + dx * (hw + 1); sy = cy + dy * (hh + 1);
            for (int i = 1; i <= 60; i++)
            {
                int x = sx + dx * i, y = sy + dy * i;
                if (!World.In(x, y) || w.IsWater(x, y) || w.IsReserved(x, y) || w.IsStructure(x, y)) break;
                if (!Mountainish(w, x, y)) { doorX = sx; doorY = sy; mouthX = x; mouthY = y; ddx = dx; ddy = dy; break; }
            }
        }
        if (mouthX < 0) return false;

        // -------- floorplan --------
        int pw = hw * 2 + 1, ph = hh * 2 + 1;
        var plan = new byte[pw * ph];
        for (int py = 0; py < ph; py++)
            for (int px = 0; px < pw; px++)
                plan[py * pw + px] = (px == 0 || py == 0 || px == pw - 1 || py == ph - 1) ? RP_WALL : RP_FLOOR;
        var leaves = new List<(int x0, int y0, int x1, int y1)>();
        SplitRooms(plan, pw, rng, 1, 1, pw - 2, ph - 2, leaves, 5);
        // breach the envelope wall where the exit corridor meets it
        int bpx = doorX - (cx - hw), bpy = doorY - (cy - hh);
        if (bpx >= 0 && bpy >= 0 && bpx < pw && bpy < ph) plan[bpy * pw + bpx] = RP_DOOR;

        int theme = rng.Next(4); // 0 vaults, 1 flooded, 2 fungal, 3 throne-halls
        string name = Names.Town(rng);

        // -------- stamp --------
        for (int py = 0; py < ph; py++)
            for (int px = 0; px < pw; px++)
            {
                int x = cx - hw + px, y = cy - hh + py;
                byte c = plan[py * pw + px];
                w.Flag(x, y, 4);
                w.SetFeat(x, y, F.None);
                ulong h = Rng.Hash((ulong)x * 73856093UL, (ulong)y * 19349663UL);
                float h1 = (h & 1023) / 1024f;
                switch (c)
                {
                    case RP_WALL:
                        w.SetTer(x, y, T.FloorStone);
                        w.SetFeat(x, y, h1 < 0.92f ? F.WallStone : F.WallRuin);
                        break;
                    case RP_DOOR:
                        w.SetTer(x, y, T.FloorStone);
                        if (h1 < 0.35f) w.SetFeat(x, y, F.Door);
                        break;
                    default:
                        w.SetTer(x, y, theme == 2 ? T.MushSoil : T.FloorStone);
                        break;
                }
            }

        // theme dressing per room; track the room farthest from the door
        (int x0, int y0, int x1, int y1) far = leaves[0];
        int bestD = -1;
        foreach (var L in leaves)
        {
            int lx = (L.x0 + L.x1) / 2, ly = (L.y0 + L.y1) / 2;
            int d = Math.Abs(lx - bpx) + Math.Abs(ly - bpy);
            if (d > bestD) { bestD = d; far = L; }
        }
        foreach (var L in leaves)
        {
            bool isFar = L == far;
            int wx0 = cx - hw + L.x0, wy0 = cy - hh + L.y0, wx1 = cx - hw + L.x1, wy1 = cy - hh + L.y1;
            int mx = (wx0 + wx1) / 2, my = (wy0 + wy1) / 2;
            if (isFar) continue; // centerpiece handled below
            switch (theme)
            {
                case 0: // sleeping vaults: stone beds in rows, not all of them empty
                    for (int y = wy0 + 1; y <= wy1 - 1; y += 2)
                        for (int x = wx0 + 1; x <= wx1 - 1; x += 3)
                            if (w.Feat(x, y) == F.None)
                                w.SetFeat(x, y, Rng.Hash((ulong)x, (ulong)(y + 3)) % 8 == 0 ? F.Skeleton : F.Bed);
                    break;
                case 1: // flooded galleries: some rooms knee-deep and dark
                    if (rng.Chance(0.45f))
                        for (int y = wy0; y <= wy1; y++)
                            for (int x = wx0; x <= wx1; x++)
                                if (w.Feat(x, y) == F.None)
                                { w.SetTer(x, y, T.Lake); w.Flag(x, y, 1);
                                  if (Rng.Hash((ulong)(x + 5), (ulong)y) % 14 == 0) w.SetFeat(x, y, F.Fish); }
                    break;
                case 2: // fungal warren
                    Sprinkle(w, rng, mx, my, Math.Max(1, (wx1 - wx0) / 2), F.Mushroom, 3);
                    if (rng.Chance(0.5f)) PutIfEmpty(w, mx, my, F.GlowShroom);
                    if (rng.Chance(0.3f)) PutIfEmpty(w, mx + 1, my, F.Bat);
                    break;
                case 3: // old halls: the furniture of a working house, stopped
                    if (rng.Chance(0.6f)) { PutIfEmpty(w, mx, my, F.Table); PutIfEmpty(w, mx + 1, my, F.Chair); }
                    if (rng.Chance(0.4f)) PutIfEmpty(w, wx0 + 1, wy0 + 1, F.Barrel);
                    if (rng.Chance(0.3f)) PutIfEmpty(w, wx1 - 1, wy0 + 1, F.Banner);
                    break;
            }
        }

        // the centerpiece, farthest from the light
        {
            int mx = cx - hw + (far.x0 + far.x1) / 2, my = cy - hh + (far.y0 + far.y1) / 2;
            if (w.IsWater(mx, my)) { w.SetTer(mx, my, T.FloorStone); w.Unflag(mx, my, 1); }
            switch (theme)
            {
                case 0: w.SetFeat(mx, my, F.Altar); PutIfEmpty(w, mx - 1, my, F.Treasure); PutIfEmpty(w, mx + 1, my, F.Skeleton); break;
                case 1: w.SetFeat(mx, my, F.Statue); PutIfEmpty(w, mx - 1, my, F.Treasure); PutIfEmpty(w, mx + 1, my, F.Gem); break;
                case 2: w.SetFeat(mx, my, F.DarkAltar); PutIfEmpty(w, mx - 1, my, F.GlowShroom); PutIfEmpty(w, mx + 1, my, F.GlowShroom); break;
                case 3: w.SetFeat(mx, my, F.Throne); PutIfEmpty(w, mx - 1, my, F.Treasure); PutIfEmpty(w, mx + 1, my, F.Banner);
                        PutIfEmpty(w, mx, my + 1, F.Skeleton); break;
            }
            PutIfEmpty(w, mx, my - 1, F.Brazier);
        }

        // squatters, sometimes
        float roll = rng.Float();
        ushort dweller = roll < 0.30f ? F.Ghoul : roll < 0.55f ? F.Goblin : F.None;
        if (dweller != F.None)
            foreach (var L in leaves)
                if (rng.Chance(0.35f))
                    PutIfEmpty(w, cx - hw + (L.x0 + L.x1) / 2 + rng.Range(-1, 2), cy - hh + (L.y0 + L.y1) / 2, dweller);

        // the exit corridor: carved straight, brazier-lit, bones near the door
        for (int i = 0; ; i++)
        {
            int x = doorX + ddx * i, y = doorY + ddy * i;
            if (x == mouthX && y == mouthY) break;
            w.SetTer(x, y, T.FloorStone); w.SetFeat(x, y, F.None); w.Flag(x, y, 4);
            // one tile of shoulder so the corridor reads as a passage, not a crack
            int px2 = x + ddy, py2 = y + ddx;
            if (World.In(px2, py2) && !w.IsWater(px2, py2) && !w.IsReserved(px2, py2))
            { w.SetTer(px2, py2, T.FloorStone); w.SetFeat(px2, py2, F.None); w.Flag(px2, py2, 4); }
            if (i % 7 == 3) PutIfEmpty(w, x - ddy, y - ddx, F.Brazier);
        }

        // the doorway into daylight
        w.SetTer(mouthX, mouthY, T.FloorStone); w.SetFeat(mouthX, mouthY, F.Door); w.Flag(mouthX, mouthY, 4);
        PutIfEmpty(w, mouthX + ddy, mouthY + ddx, F.WallStone);
        PutIfEmpty(w, mouthX - ddy, mouthY - ddx, F.WallStone);
        PutIfEmpty(w, mouthX + ddx, mouthY + ddy, F.Bones);
        w.Reserve(mouthX, mouthY, 4);

        string[] descs = {
            "Rows of stone beds in the dark under the mountain. Most are empty.",
            "Carved galleries, knee-deep where the water found a way in. Something glints in the far room.",
            "Worked stone gone soft with fungus. The towercaps light their own way.",
            "A roofed hall under the rock: tables set, banners hung, a throne at the far end, nobody home.",
        };
        string[] kinds = { "the Sleeping Vaults", "the Drowned Galleries", "the Spore Halls", "the Buried Hall" };
        w.AddPoi("buried halls", $"{kinds[theme]} of {name}", mouthX, mouthY, descs[theme]);
        return true;
    }
}
