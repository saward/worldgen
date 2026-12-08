namespace WorldGen;

/// The centerpiece: the Tower of Yanel. A city-sized precinct of yanian stonework —
/// curtain walls, crossing avenues, and BSP-carved wings of square rooms and
/// wide corridors — destroyed by the volcano that rose beneath it. A vent and
/// a great fissure overlay every hall with a gradient of fates: molten,
/// basalt-choked, hollowed, or intact. Many areas, many problems, much gold.
/// One per world.
public static partial class Gen
{
    private enum Court { Rooms, Pillared, Courtyard, Garden, Archive, Crypt, Foundry, Cistern }

    public static void TowerOfYanel(World w, Rng rng, Noise shape)
    {
        // The precinct proper fits inside ONE region; the apron, fissure and
        // fallen causeways spill over its edges — the clue you see first.
        int w0 = 110 + rng.Next(11), h0 = 106 + rng.Next(11);
        int hw = w0 / 2, hh = h0 / 2;
        const int AP = 30;                                   // apron width
        int rgx = rng.Range(1, World.RegionsX - 1), rgy = rng.Range(1, World.RegionsY - 1);
        int jx = Math.Max(0, (World.RegionSize - w0) / 2 - 2), jy = Math.Max(0, (World.RegionSize - h0) / 2 - 2);
        int cx = rgx * World.RegionSize + World.RegionSize / 2 + (jx > 0 ? rng.Range(-jx, jx + 1) : 0);
        int cy = rgy * World.RegionSize + World.RegionSize / 2 + (jy > 0 ? rng.Range(-jy, jy + 1) : 0);
        bool atSea = w.IsWater(cx, cy);
        int x0 = cx - hw, y0 = cy - hh, x1 = cx + hw, y1 = cy + hh;

        // The vent sits inside one wing; the fissure runs through it across
        // the whole precinct and out the other side.
        int vx = cx + (rng.Chance(0.5f) ? -1 : 1) * (int)(w0 * (0.12f + rng.Float() * 0.18f));
        int vy = cy + (rng.Chance(0.5f) ? -1 : 1) * (int)(h0 * (0.12f + rng.Float() * 0.18f));

        // ---- fissure mask over the whole site ----
        int bx0 = x0 - AP, by0 = y0 - AP, bw = w0 + 2 * AP + 1, bh = h0 + 2 * AP + 1;
        var fiss = new byte[bw * bh];                        // 0 none, 1 basalt lip, 2 molten core
        void PaintFiss(float fx, float fy, int core)
        {
            int r = core == 2 ? 1 : 2;
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    int mx = (int)fx + dx - bx0, my = (int)fy + dy - by0;
                    if (mx < 0 || my < 0 || mx >= bw || my >= bh) continue;
                    int mi = my * bw + mx;
                    byte v = (byte)(dx * dx + dy * dy <= 1 ? core : 1);
                    if (v > fiss[mi]) fiss[mi] = v;
                }
        }
        float fAngle = (float)(rng.Double() * Math.PI);
        foreach (int dir in new[] { 1, -1 })
        {
            float fx = vx, fy = vy, th = fAngle + (dir < 0 ? MathF.PI : 0);
            for (int st = 0; st < w0 + AP; st++)
            {
                th += (rng.Float() - 0.5f) * 0.16f;
                fx += MathF.Cos(th); fy += MathF.Sin(th);
                if (fx < bx0 + 2 || fy < by0 + 2 || fx > bx0 + bw - 3 || fy > by0 + bh - 3) break;
                float heat = 1f - st / (float)(w0 + AP);
                PaintFiss(fx, fy, st < 34 || (heat > 0.35f && rng.Chance(0.55f)) ? 2 : 1);
            }
        }
        byte Fz(int gx, int gy)
        {
            int mx = gx - bx0, my = gy - by0;
            return mx < 0 || my < 0 || mx >= bw || my >= bh ? (byte)0 : fiss[my * bw + mx];
        }

        // ---- the apron: a thousand years of cooled eruption, rect-fitted ----
        for (int gy = y0 - AP; gy <= y1 + AP; gy++)
            for (int gx = x0 - AP; gx <= x1 + AP; gx++)
            {
                if (!World.In(gx, gy)) continue;
                float ddx = Math.Max(Math.Max(x0 - gx, gx - x1), 0);
                float ddy = Math.Max(Math.Max(y0 - gy, gy - y1), 0);
                float d = MathF.Sqrt(ddx * ddx + ddy * ddy);
                if (d <= 0) continue;                        // precinct painted later
                int i = World.Idx(gx, gy);
                float nn = shape.At(gx / 13f + 50f, gy / 13f);
                if (d <= 12)
                {
                    if ((w.Flags[i] & 1) != 0 || atSea)
                    {
                        w.Flags[i] &= unchecked((byte)~(1 | 16));
                        w.Terrain[i] = d > 9 ? T.LavaRock : T.Ash;
                    }
                    else
                    {
                        if (nn < 0.45f) w.Terrain[i] = T.Ash;
                        else w.Terrain[i] = T.Scorched;
                        w.Flags[i] &= unchecked((byte)~16);
                    }
                }
                else if ((w.Flags[i] & 1) != 0)
                {
                    if (d <= 20 && atSea) w.Terrain[i] = T.Shallows;
                }
                else
                {
                    float p = 1f - (d - 12) / (AP - 8f);
                    if (nn < p * 1.3f - 0.55f) w.Terrain[i] = T.Ash;
                    else if (nn < p * 1.5f - 0.1f) w.Terrain[i] = T.Scorched;
                }
                byte f = Fz(gx, gy);
                if (f == 2 && d < 22) { w.Terrain[i] = T.Lava; w.Flags[i] |= 1; }
                else if (f > 0 && d < 26) { w.Terrain[i] = T.LavaRock; w.Flags[i] &= unchecked((byte)~1); }
            }

        // ================= the plan: walls, avenues, wings =================
        // 0 open court · 1 room floor · 2 wall · 3 corridor · 4 pool · 5 garden
        // 6 donjon wall · 7 door gap
        var plan = new byte[(w0 + 1) * (h0 + 1)];
        byte P(int px, int py) => plan[py * (w0 + 1) + px];
        void SetP(int px, int py, byte v) { if (px >= 0 && py >= 0 && px <= w0 && py <= h0) plan[py * (w0 + 1) + px] = v; }

        // curtain wall, 2 thick, with square corner bastions
        for (int py = 0; py <= h0; py++)
            for (int px = 0; px <= w0; px++)
                if (px < 2 || py < 2 || px > w0 - 2 || py > h0 - 2) SetP(px, py, 2);
        foreach (var (tx, ty) in new[] { (0, 0), (w0 - 10, 0), (0, h0 - 10), (w0 - 10, h0 - 10) })
        {
            for (int py = ty; py <= ty + 10; py++)
                for (int px = tx; px <= tx + 10; px++)
                    SetP(px, py, (byte)(px == tx || py == ty || px == tx + 10 || py == ty + 10 ? 2 : 1));
        }

        // crossing avenues, 5 wide, meeting at the donjon
        for (int py = 2; py <= h0 - 2; py++)
            for (int a = -2; a <= 2; a++) SetP(hw + a, py, 3);
        for (int px = 2; px <= w0 - 2; px++)
            for (int a = -2; a <= 2; a++) SetP(px, hh + a, 3);

        // the four great gates: 3-wide openings through the curtain wall
        for (int a = -1; a <= 1; a++)
        {
            SetP(hw + a, 0, 3); SetP(hw + a, 1, 3); SetP(hw + a, h0, 3); SetP(hw + a, h0 - 1, 3);
            SetP(0, hh + a, 3); SetP(1, hh + a, 3); SetP(w0, hh + a, 3); SetP(w0 - 1, hh + a, 3);
        }

        // ---- BSP each quadrant into wings separated by 3-wide corridors ----
        var leaves = new List<(int rx, int ry, int rw, int rh, Court kind)>();
        void Split(int rx, int ry, int rw, int rh, int depth)
        {
            if ((rw <= 30 && rh <= 30) || depth >= 5 || rw < 14 || rh < 14)
            {
                if (rw >= 10 && rh >= 10)
                    leaves.Add((rx, ry, rw, rh, (Court)rng.Next(8)));
                return;
            }
            bool vert = rw >= rh;
            int cw = depth <= 1 ? 4 : 3;
            if (vert)
            {
                int sp = rx + rw / 3 + rng.Next(Math.Max(1, rw / 3));
                for (int py = ry; py < ry + rh; py++)
                    for (int a = 0; a < cw; a++) SetP(sp + a, py, 3);
                Split(rx, ry, sp - rx, rh, depth + 1);
                Split(sp + cw, ry, rx + rw - sp - cw, rh, depth + 1);
            }
            else
            {
                int sp = ry + rh / 3 + rng.Next(Math.Max(1, rh / 3));
                for (int px = rx; px < rx + rw; px++)
                    for (int a = 0; a < cw; a++) SetP(px, sp + a, 3);
                Split(rx, ry, rw, sp - ry, depth + 1);
                Split(rx, sp + cw, rw, ry + rh - sp - cw, depth + 1);
            }
        }
        Split(3, 3, hw - 2 - 3, hh - 2 - 3, 0);
        Split(hw + 3, 3, w0 - 2 - (hw + 3), hh - 2 - 3, 0);
        Split(3, hh + 3, hw - 2 - 3, h0 - 2 - (hh + 3), 0);
        Split(hw + 3, hh + 3, w0 - 2 - (hw + 3), h0 - 2 - (hh + 3), 0);

        // ---- furnish plans per wing; features deferred until zoning ----
        var deferred = new List<(int gx, int gy, ushort f, byte minZone)>();
        void Defer(int px, int py, ushort f, byte minZone = 3) => deferred.Add((x0 + px, y0 + py, f, minZone));

        foreach (var (rx, ry, rw, rh, kind) in leaves)
        {
            // perimeter wall + 2-3 doors onto surrounding corridors
            for (int px = rx; px < rx + rw; px++) { SetP(px, ry, 2); SetP(px, ry + rh - 1, 2); }
            for (int py = ry; py < ry + rh; py++) { SetP(rx, py, 2); SetP(rx + rw - 1, py, 2); }
            for (int d = 0; d < 3; d++)
            {
                bool horiz = rng.Chance(0.5f);
                int dx = horiz ? rx + 2 + rng.Next(rw - 4) : (rng.Chance(0.5f) ? rx : rx + rw - 1);
                int dy = horiz ? (rng.Chance(0.5f) ? ry : ry + rh - 1) : ry + 2 + rng.Next(rh - 4);
                SetP(dx, dy, 7);
                if (horiz) SetP(dx + 1, dy, 7); else SetP(dx, dy + 1, 7);
            }
            int ix = rx + 1, iy = ry + 1, iw = rw - 2, ih = rh - 2;   // interior
            switch (kind)
            {
                case Court.Rooms or Court.Archive:
                    // square rooms off a spine: wall grid every 6-8 with door gaps
                    for (int wx = ix + 6; wx < ix + iw - 3; wx += 7)
                    {
                        for (int py = iy; py < iy + ih; py++) SetP(wx, py, 2);
                        SetP(wx, iy + 1 + rng.Next(Math.Max(1, ih - 2)), 7);
                    }
                    for (int wy = iy + 6; wy < iy + ih - 3; wy += 7)
                    {
                        for (int px = ix; px < ix + iw; px++) if (P(px, wy) != 7) SetP(px, wy, 2);
                        SetP(ix + 1 + rng.Next(Math.Max(1, iw - 2)), wy, 7);
                    }
                    if (kind == Court.Archive)
                        for (int b = 0; b < iw * ih / 14; b++)
                            Defer(ix + rng.Next(iw), iy + rng.Next(ih), F.Bookshelf);
                    else
                        for (int b = 0; b < iw * ih / 20; b++)
                            Defer(ix + rng.Next(iw), iy + rng.Next(ih),
                                rng.Next(4) switch { 0 => F.Table, 1 => F.Bed, 2 => F.Barrel, _ => F.Statue });
                    break;
                case Court.Pillared:
                    for (int py = iy + 2; py < iy + ih - 1; py += 4)
                        for (int px = ix + 2; px < ix + iw - 1; px += 4)
                            Defer(px, py, F.YanianWall, 2);         // squat pillars survive
                    Defer(ix + iw / 2, iy + ih / 2, F.Altar);
                    break;
                case Court.Courtyard:
                    for (int py = iy; py < iy + ih; py++)
                        for (int px = ix; px < ix + iw; px++) SetP(px, py, 0);
                    Defer(ix + iw / 2, iy + ih / 2, F.Fountain);
                    Defer(ix + 1, iy + 1, F.Statue); Defer(ix + iw - 2, iy + ih - 2, F.Statue);
                    break;
                case Court.Garden:
                    for (int py = iy; py < iy + ih; py++)
                        for (int px = ix; px < ix + iw; px++) SetP(px, py, 5);
                    for (int t = 0; t < iw * ih / 8; t++)
                        Defer(ix + rng.Next(iw), iy + rng.Next(ih),
                            rng.Next(4) switch { 0 => F.Oak, 1 => F.Shrub, 2 => F.Flowers, _ => F.FruitTree });
                    break;
                case Court.Crypt:
                    for (int py = iy + 1; py < iy + ih - 1; py += 2)
                        for (int px = ix + 1; px < ix + iw - 1; px += 3)
                            Defer(px, py, F.Gravestone, 2);
                    Defer(ix + iw / 2, iy + ih / 2, F.DarkAltar, 2);
                    for (int s = 0; s < 3; s++) Defer(ix + rng.Next(iw), iy + rng.Next(ih), F.Skeleton, 2);
                    break;
                case Court.Foundry:
                    for (int py = iy + 2; py < iy + ih - 1; py += 4)
                    {
                        Defer(ix + 2, py, F.Anvil, 2); Defer(ix + 4, py, F.Forge);
                        if (iw > 9) { Defer(ix + iw - 3, py, F.Anvil, 2); Defer(ix + iw - 5, py, F.Forge); }
                    }
                    break;
                case Court.Cistern:
                    for (int py = iy + 2; py < iy + ih - 2; py++)
                        for (int px = ix + 2; px < ix + iw - 2; px++) SetP(px, py, 4);
                    break;
            }
        }

        // ---- the donjon stamped over the avenue crossing ----
        int dw = 17, dh = 15;                                 // half-extents
        for (int py = hh - dh; py <= hh + dh; py++)
            for (int px = hw - dw; px <= hw + dw; px++)
            {
                bool edge = px <= hw - dw + 2 || px >= hw + dw - 2 || py <= hh - dh + 2 || py >= hh + dh - 2;
                SetP(px, py, edge ? (byte)6 : (byte)1);
            }
        // inner sanctum
        for (int py = hh - 6; py <= hh + 6; py++)
            for (int px = hw - 7; px <= hw + 7; px++)
                if (px == hw - 7 || px == hw + 7 || py == hh - 6 || py == hh + 6) SetP(px, py, 6);
        // donjon gates where the avenues meet it, sanctum door south
        for (int a = -1; a <= 1; a++)
        {
            for (int t = 0; t < 3; t++)
            {
                SetP(hw + a, hh - dh + t, 7); SetP(hw + a, hh + dh - t, 7);
                SetP(hw - dw + t, hh + a, 7); SetP(hw + dw - t, hh + a, 7);
            }
        }
        SetP(hw, hh + 6, 7);

        // ================= zoning & paint =================
        var zones = new byte[(w0 + 1) * (h0 + 1)];
        for (int py = 0; py <= h0; py++)
            for (int px = 0; px <= w0; px++)
            {
                int gx = x0 + px, gy = y0 + py;
                if (!World.In(gx, gy)) continue;
                int i = World.Idx(gx, gy);
                w.Flags[i] |= 4;
                w.Flags[i] &= unchecked((byte)~(1 | 16));
                w.Feature[i] = F.None;

                float dv = MathF.Sqrt((gx - vx) * (gx - vx) + (gy - vy) * (gy - vy))
                           + shape.At(gx / 14f, gy / 14f) * 11f;
                byte f = Fz(gx, gy);
                byte z = (dv < 9 || f == 2) ? (byte)0
                       : (dv < 24 || f == 1) ? (byte)1
                       : dv < 40 ? (byte)2 : (byte)3;
                zones[py * (w0 + 1) + px] = z;

                byte cell = P(px, py);
                // floors by fate
                byte floor = z switch
                {
                    0 => T.Lava,
                    1 => T.LavaRock,
                    2 => T.CaveFloor,
                    _ => cell switch { 0 => T.Courtyard, 5 => T.Grass, 4 => T.Lake, _ => T.FloorStone },
                };
                w.Terrain[i] = floor;
                if (floor == T.Lava || floor == T.Lake) w.Flags[i] |= 1;

                if (cell == 2 || cell == 6)
                {
                    float keep = z == 1 ? 0.97f : z == 2 ? 0.88f : cell == 6 ? 0.94f : 0.8f;
                    if (z == 0) keep = 0.2f;
                    ulong hsh = Rng.Hash((ulong)gx * 73856093UL, (ulong)gy * 19349663UL);
                    if ((hsh & 1023) / 1024f < keep)
                    {
                        w.Feature[i] = F.YanianWall;
                        if (z == 0) { w.Terrain[i] = T.LavaRock; w.Flags[i] &= unchecked((byte)~1); }
                    }
                    else
                    {
                        if ((hsh >> 10 & 1) == 0) w.Feature[i] = F.Rubble;
                        if (z == 3 && w.Terrain[i] == T.Lava) { }
                        if (w.Terrain[i] == T.Lava) { w.Terrain[i] = T.LavaRock; w.Flags[i] &= unchecked((byte)~1); }
                        else if (z >= 2 && cell == 2) w.Terrain[i] = T.FloorStone;
                    }
                }
                else if (cell == 7 && z == 3 && rng.Chance(0.4f))
                    w.Feature[i] = F.Door;
            }

        // deferred furnishings — only where fate allows
        foreach (var (gx, gy, f, minZone) in deferred)
        {
            if (!World.In(gx, gy)) continue;
            int px = gx - x0, py = gy - y0;
            if (px < 0 || py < 0 || px > w0 || py > h0) continue;
            byte z = zones[py * (w0 + 1) + px];
            if (z < minZone) continue;
            int i = World.Idx(gx, gy);
            if (w.Feature[i] != F.None || (w.Flags[i] & 1) != 0) continue;
            if (w.Terrain[i] == T.Lake) continue;
            w.Feature[i] = f;
        }

        // ---- zone-flavoured scatter, scaled to the size ----
        byte ZoneAt(int gx, int gy)
        {
            int px = gx - x0, py = gy - y0;
            return px < 0 || py < 0 || px > w0 || py > h0 ? (byte)255 : zones[py * (w0 + 1) + px];
        }
        void ZScatter(byte zWanted, int count, Func<Rng, ushort> pick)
        {
            for (int t = 0; t < count * 16 && count > 0; t++)
            {
                int gx = x0 + rng.Next(w0 + 1), gy = y0 + rng.Next(h0 + 1);
                if (!World.In(gx, gy) || ZoneAt(gx, gy) != zWanted) continue;
                int i = World.Idx(gx, gy);
                if (w.Feature[i] != F.None || (w.Flags[i] & 1) != 0 || w.Terrain[i] == T.Lake) continue;
                w.Feature[i] = pick(rng);
                count--;
            }
        }
        ZScatter(1, 26, r => r.Chance(0.6f) ? F.Treasure : F.Gem);     // entombed in basalt
        ZScatter(2, 18, r => F.GlowShroom);
        ZScatter(2, 14, r => F.Mushroom);
        ZScatter(2, 12, r => r.Chance(0.5f) ? F.Bat : F.Spider);
        ZScatter(2, 12, r => F.Webs);
        ZScatter(2, 9, r => F.Golem);
        ZScatter(2, 12, r => r.Chance(0.5f) ? F.Skeleton : F.Bones);   // looters' high-water mark
        ZScatter(2, 10, r => r.Chance(0.6f) ? F.Treasure : F.Sword);
        ZScatter(2, 5, r => F.Wisp);
        ZScatter(3, 16, r => F.Skeleton);                              // the garrison
        ZScatter(3, 8, r => F.Golem);
        ZScatter(3, 18, r => r.Chance(0.6f) ? F.Treasure : F.Gem);
        ZScatter(3, 10, r => F.Rubble);
        ZScatter(3, 6, r => F.Brazier);
        for (int e = 0; e < 9; e++)
        {
            int gx = vx + rng.Range(-14, 15), gy = vy + rng.Range(-14, 15);
            if (World.In(gx, gy) && w.Feat(gx, gy) == F.None && !w.IsWater(gx, gy) && w.Ter(gx, gy) == T.LavaRock)
                w.SetFeat(gx, gy, F.Elemental);
        }

        // ---- the sanctum hoard & keeper ----
        for (int dy = -4; dy <= 4; dy++)
            for (int dx = -5; dx <= 5; dx++)
            {
                int gx = cx + dx, gy = cy + dy;
                if (!World.In(gx, gy) || (w.Flags[World.Idx(gx, gy)] & 1) != 0) continue;
                if (Math.Abs(dx) <= 1 && Math.Abs(dy) <= 1) continue;
                if (w.Feat(gx, gy) == F.None && rng.Chance(0.4f))
                    w.SetFeat(gx, gy, rng.Chance(0.65f) ? F.Treasure : F.Gem);
            }
        if (!w.IsWater(cx, cy))
        {
            w.SetFeat(cx, cy, rng.Chance(0.7f) ? F.Dragon : F.Golem);
            if (w.Feat(cx, cy - 3) == F.None) w.SetFeat(cx, cy - 3, F.Throne);
            if (w.Feat(cx + 3, cy) == F.None) w.SetFeat(cx + 3, cy, F.DarkAltar);
        }

        // ---- collapse: toppled colonnades, broken approach causeways, roosts ----
        for (int c = 0; c < 14; c++)
        {
            bool fromEW = rng.Chance(0.5f);
            int gx = fromEW ? (rng.Chance(0.5f) ? x0 - 1 : x1 + 1) : x0 + rng.Next(w0);
            int gy = fromEW ? y0 + rng.Next(h0) : (rng.Chance(0.5f) ? y0 - 1 : y1 + 1);
            float th = MathF.Atan2(gy - cy, gx - cx);
            float fx2 = gx, fy2 = gy;
            int len = 4 + rng.Next(6);
            for (int st = 0; st < len; st++)
            {
                fx2 += MathF.Cos(th); fy2 += MathF.Sin(th);
                int px2 = (int)fx2, py2 = (int)fy2;
                if (!World.In(px2, py2) || w.IsWater(px2, py2)) break;
                if (w.Feat(px2, py2) == F.None)
                    w.SetFeat(px2, py2, st == 0 || rng.Chance(0.4f) ? F.Rubble : F.Column);
            }
        }
        var gatePts = new (int gx, int gy, int dx, int dy, string name)[]
        {
            (cx, y0 - 1, 0, -1, "North"), (cx, y1 + 1, 0, 1, "South"),
            (x0 - 1, cy, -1, 0, "West"), (x1 + 1, cy, 1, 0, "East"),
        };
        foreach (var (gx, gy, ddx, ddy, _) in gatePts)
            for (int st = 0; st < 14; st++)
            {
                int px2 = gx + ddx * st, py2 = gy + ddy * st;
                if (!World.In(px2, py2) || w.IsWater(px2, py2)) break;
                for (int a = -1; a <= 1; a++)
                {
                    int qx = px2 + (ddy != 0 ? a : 0), qy = py2 + (ddx != 0 ? a : 0);
                    if (World.In(qx, qy) && !w.IsWater(qx, qy) && rng.Chance(0.55f))
                        w.SetTer(qx, qy, T.FloorStone);
                }
            }
        for (int r2 = 0; r2 < 4; r2++)
        {
            int gx = x0 + rng.Next(w0), gy = y0 + rng.Next(10);
            if (World.In(gx, gy) && w.Feat(gx, gy) == F.None && !w.IsWater(gx, gy))
                w.SetFeat(gx, gy, r2 == 0 ? F.Wyvern : F.Harpy);
        }

        int breached = rng.Next(4);
        for (int g = 0; g < 4; g++)
        {
            var (gx, gy, ddx, ddy, _) = gatePts[g];
            int ax3 = gx - ddx * 2, ay3 = gy - ddy * 2;
            if (!World.In(ax3, ay3)) continue;
            if (g == breached) PutNear(w, rng, ax3, ay3, F.Rubble);
            else if (w.Feat(ax3, ay3) == F.None && !w.IsWater(ax3, ay3)) w.SetFeat(ax3, ay3, F.Gate);
        }

        w.Reserve(cx, cy, Math.Max(hw, hh) + 20);

        // ---- waypoints: one per notable wing ----
        w.AddPoi("ancient tower", "The Tower of Yanel", cx, cy,
            "A city under one roof, once. The mountain came up through the floor.");
        var (bgx, bgy, _, _, bname) = gatePts[breached];
        w.AddPoi("yanel", $"Yanel: The Breached {bname} Gate", bgx, bgy,
            "The one way in that doesn't involve a pickaxe or a prayer.");
        w.AddPoi("yanel", "Yanel: The Molten Wing", vx, vy,
            "Where the vent came through. The floor glows; the treasures here are seen, not held.");
        int fex = vx + (int)(MathF.Cos(fAngle) * hw), fey = vy + (int)(MathF.Sin(fAngle) * hw);
        fex = Math.Clamp(fex, x0, x1); fey = Math.Clamp(fey, y0, y1);
        w.AddPoi("yanel", "Yanel: The Great Fissure", fex, fey,
            "A crack that crosses halls, walls, and anything else that was in the way.");
        w.AddPoi("yanel", "Yanel: The Sanctum", cx, cy,
            "The donjon's heart, ringed in gold and old heat. Its keeper is not dead enough.");
        var named = new HashSet<Court>();
        foreach (var (rx, ry, rw, rh, kind) in leaves)
        {
            if (named.Contains(kind)) continue;
            string nm = kind switch
            {
                Court.Archive => "The Sealed Archive",
                Court.Crypt => "The Sunken Crypt",
                Court.Garden => "The Overgrown Court",
                Court.Cistern => "The Black Cistern",
                Court.Foundry => "The Cold Foundry",
                Court.Pillared => "The Hall of Pillars",
                _ => null,
            };
            if (nm == null) continue;
            named.Add(kind);
            int lx = x0 + rx + rw / 2, ly = y0 + ry + rh / 2;
            byte lz = ZoneAt(lx, ly);
            string state = lz switch { 0 => "It runs molten now.", 1 => "Basalt took it whole.", 2 => "Hollowed, and not empty.", _ => "It still stands." };
            w.AddPoi("yanel", $"Yanel: {nm}", lx, ly, state);
        }
    }
}
