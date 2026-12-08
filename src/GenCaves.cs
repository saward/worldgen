namespace WorldGen;

/// Cave systems: winding tunnel networks carved through the mountain masses,
/// entered at a marked mouth and worth following — chambers, underground
/// lakes, and at the deep end a discovery: natural wonders or things people
/// lost down there and never came back for. SolidRock() then fills the
/// mountain cores with impassable sheer rock, so the tunnels really are the
/// only way through.
public static partial class Gen
{
    private static bool Mountainish(World w, int x, int y)
    {
        byte t = w.Ter(x, y);
        return t == T.Mountain || t == T.Alpine
            || (t == T.Snow && w.Height[World.Idx(x, y)] - w.SeaLevel > w.MntLevel);
    }

    public static void Caves(World w, Rng rng)
    {
        var centers = new List<(int x, int y)>();
        int placed = 0;
        for (int tries = 0; tries < 30000 && placed < 12; tries++)
        {
            int cx = rng.Range(30, W - 30), cy = rng.Range(30, H - 30);
            if (!Mountainish(w, cx, cy) || w.IsReserved(cx, cy)) continue;
            int mnt = 0, tot = 0;
            for (int dy = -6; dy <= 6; dy += 2)
                for (int dx = -6; dx <= 6; dx += 2)
                { tot++; if (Mountainish(w, cx + dx, cy + dy)) mnt++; }
            if (mnt < tot * 3 / 4) continue;
            bool crowded = false;
            foreach (var c in centers)
                if (Math.Abs(c.x - cx) + Math.Abs(c.y - cy) < 130) { crowded = true; break; }
            if (crowded) continue;
            if (CarveSystem(w, rng, cx, cy)) { centers.Add((cx, cy)); placed++; }
        }
    }

    private static bool CarveSystem(World w, Rng rng, int cx, int cy)
    {
        // walk outward to find the mountain edge: that's the mouth
        int ex = -1, ey = -1;
        for (int attempt = 0; attempt < 8 && ex < 0; attempt++)
        {
            double a = rng.Double() * Math.PI * 2;
            float px = cx, py = cy;
            for (int i = 0; i < 70; i++)
            {
                px += (float)Math.Cos(a); py += (float)Math.Sin(a);
                int x = (int)px, y = (int)py;
                if (!World.In(x, y) || w.IsWater(x, y) || w.IsReserved(x, y)) break;
                if (!Mountainish(w, x, y)) { ex = x; ey = y; break; }
            }
        }
        if (ex < 0) return false;

        var cells = new List<(int x, int y)>();
        void Carve(int x, int y, int r)
        {
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    int xx = x + dx, yy = y + dy;
                    if (!World.In(xx, yy) || dx * dx + dy * dy > r * r) continue;
                    if (w.IsWater(xx, yy) || w.IsReserved(xx, yy) || w.IsStructure(xx, yy)) continue;
                    w.SetTer(xx, yy, T.CaveFloor);
                    w.SetFeat(xx, yy, F.None);
                    w.Flag(xx, yy, 4);
                    cells.Add((xx, yy));
                }
        }

        // main tunnel: from the mouth, bias inward past the heart of the mass
        double ang = Math.Atan2(cy - ey, cx - ex);
        float fx = ex, fy = ey;
        var spine = new List<(int x, int y)>();
        int len = 55 + rng.Next(40);
        for (int i = 0; i < len; i++)
        {
            ang += (rng.Double() - 0.5) * 0.6;
            // gentle pull back toward the deep so it doesn't double back out
            double pull = Math.Atan2(cy - fy, cx - fx);
            double diff = Math.IEEERemainder(pull - ang, Math.PI * 2);
            if (i < len / 2) ang += diff * 0.08;
            fx += (float)Math.Cos(ang); fy += (float)Math.Sin(ang);
            int x = (int)fx, y = (int)fy;
            if (!World.In(x, y) || w.IsWater(x, y) || w.IsReserved(x, y)) break;
            Carve(x, y, rng.Chance(0.35f) ? 2 : 1);
            spine.Add((x, y));
            if (i > 8 && !Mountainish(w, x + 3, y) && !Mountainish(w, x - 3, y) &&
                !Mountainish(w, x, y + 3) && !Mountainish(w, x, y - 3) && w.Ter(x, y) != T.CaveFloor) break;
            if (i % 14 == 9 && rng.Chance(0.6f)) Carve(x, y, 3 + rng.Next(2)); // a chamber
        }
        if (spine.Count < 25) return false;

        // branches off the spine
        int branches = 2 + rng.Next(3);
        for (int b = 0; b < branches; b++)
        {
            var (bx, by) = spine[rng.Range(spine.Count / 4, spine.Count)];
            double ba = rng.Double() * Math.PI * 2;
            float gx = bx, gy = by;
            int blen = 14 + rng.Next(20);
            for (int i = 0; i < blen; i++)
            {
                ba += (rng.Double() - 0.5) * 0.7;
                gx += (float)Math.Cos(ba); gy += (float)Math.Sin(ba);
                int x = (int)gx, y = (int)gy;
                if (!World.In(x, y) || w.IsWater(x, y) || w.IsReserved(x, y)) break;
                Carve(x, y, 1);
                if (i == blen - 1 && rng.Chance(0.5f)) Carve(x, y, 2 + rng.Next(2)); // dead-end pocket
            }
        }

        // the mouth, and a few steps of daylight
        w.SetFeat(ex, ey, F.CaveMouth);
        w.Reserve(ex, ey, 4);
        PutNear(w, rng, ex, ey, F.Bones);

        // dressing: stalagmites, mushrooms, bats in the mid-dark
        foreach (var (x, y) in cells)
        {
            ulong h = Rng.Hash((ulong)x * 193, (ulong)y * 71);
            if ((h & 31) == 0) PutIfEmpty(w, x, y, F.RockPile);
            else if ((h & 63) == 1) PutIfEmpty(w, x, y, F.Mushroom);
        }
        var mid = spine[spine.Count / 2];
        Sprinkle(w, rng, mid.x, mid.y, 4, F.Bat, 2 + rng.Next(3));

        // an underground lake, sometimes
        if (rng.Chance(0.5f))
        {
            var (lx, ly) = spine[rng.Range(spine.Count / 3, spine.Count * 2 / 3)];
            for (int dy = -2; dy <= 2; dy++)
                for (int dx = -3; dx <= 3; dx++)
                {
                    int x = lx + dx, y = ly + dy;
                    if (!World.In(x, y) || dx * dx + dy * dy > 6) continue;
                    if (w.Ter(x, y) != T.CaveFloor) continue;
                    w.SetTer(x, y, T.Lake); w.SetFeat(x, y, F.None); w.Flag(x, y, 1);
                }
            PutNear(w, rng, lx, ly, F.Crab);
        }

        // the deep end gets the treasure of the place
        var deep = spine[^1];
        string dName, dDesc;
        switch (rng.Next(9))
        {
            case 0: // crystal garden
                for (int dy = -3; dy <= 3; dy++)
                    for (int dx = -3; dx <= 3; dx++)
                        if (World.In(deep.x + dx, deep.y + dy) && dx * dx + dy * dy <= 9 && w.Ter(deep.x + dx, deep.y + dy) == T.CaveFloor)
                            w.SetTer(deep.x + dx, deep.y + dy, T.CrystalFld);
                Sprinkle(w, rng, deep.x, deep.y, 3, F.Crystal, 5);
                if (rng.Chance(0.35f)) PutNear(w, rng, deep.x, deep.y, F.Golem);
                dName = "The Crystal Court"; dDesc = "A chamber of living crystal, lit from inside. It chimes when you breathe.";
                break;
            case 1: // fungal grove
                for (int dy = -3; dy <= 3; dy++)
                    for (int dx = -3; dx <= 3; dx++)
                        if (World.In(deep.x + dx, deep.y + dy) && dx * dx + dy * dy <= 9 && w.Ter(deep.x + dx, deep.y + dy) == T.CaveFloor)
                            w.SetTer(deep.x + dx, deep.y + dy, T.MushSoil);
                Sprinkle(w, rng, deep.x, deep.y, 3, F.GlowShroom, 4);
                Sprinkle(w, rng, deep.x, deep.y, 3, F.Wisp, 1);
                dName = "The Glimmer Garden"; dDesc = "Towercaps glowing in the dark, far from any gardener.";
                break;
            case 2: // hot spring grotto
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -2; dx <= 2; dx++)
                        if (World.In(deep.x + dx, deep.y + dy) && w.Ter(deep.x + dx, deep.y + dy) == T.CaveFloor)
                        { w.SetTer(deep.x + dx, deep.y + dy, T.Lake); w.Flag(deep.x + dx, deep.y + dy, 1); }
                Sprinkle(w, rng, deep.x, deep.y, 3, F.Steam, 3);
                dName = "The Boiling Pool"; dDesc = "Steam off black water, warm as a hearth. The minerals paint the walls.";
                break;
            case 3: // bottomless shaft
                Ring(w, rng, deep.x, deep.y, 2f, F.RockPile, 8, 0.25f);
                w.SetFeat(deep.x, deep.y, F.CaveMouth);
                dName = "The Unfathomed Shaft"; dDesc = "A pit with no bottom anyone has found. Dropped stones never report back.";
                break;
            case 4: // dwarven outpost, lost
                for (int dy = -2; dy <= 2; dy++)
                    for (int dx = -3; dx <= 3; dx++)
                    {
                        int x = deep.x + dx, y = deep.y + dy;
                        if (!World.In(x, y)) continue;
                        w.SetTer(x, y, T.FloorStone); w.Flag(x, y, 4);
                        bool edge = Math.Abs(dx) == 3 || Math.Abs(dy) == 2;
                        w.SetFeat(x, y, edge && (Rng.Hash((ulong)x, (ulong)y) & 7) < 6 ? F.WallStone : F.None);
                    }
                w.SetFeat(deep.x, deep.y, F.Forge);
                PutIfEmpty(w, deep.x - 1, deep.y, F.Anvil);
                PutIfEmpty(w, deep.x + 1, deep.y + 1, F.Runestone);
                PutIfEmpty(w, deep.x + 1, deep.y - 1, F.Skeleton);
                PutIfEmpty(w, deep.x - 2, deep.y + 1, F.Treasure);
                dName = $"Last Forge of {Names.Dwarven(rng)}"; dDesc = "A dwarven outpost, tools downed mid-shift. The ledger's final entry is one word.";
                break;
            case 5: // forgotten tomb
                for (int k = 0; k < 5; k++) PutNear(w, rng, deep.x, deep.y, F.Gravestone);
                w.SetFeat(deep.x, deep.y, F.Altar);
                Sprinkle(w, rng, deep.x, deep.y, 3, F.Skeleton, 3);
                if (rng.Chance(0.4f)) PutNear(w, rng, deep.x, deep.y, F.Ghoul);
                PutNear(w, rng, deep.x, deep.y, F.Treasure);
                dName = $"Tomb of {Names.Figure(rng)}"; dDesc = "Graves cut long before the mountain had a name. One lid is pushed aside — from inside.";
                break;
            case 6: // sealed vault
                Ring(w, rng, deep.x, deep.y, 2.5f, F.AncientWall, 12, 0.1f);
                w.SetFeat(deep.x, deep.y + 2, F.Door);
                Sprinkle(w, rng, deep.x, deep.y, 1, F.Treasure, 2);
                PutIfEmpty(w, deep.x, deep.y - 1, F.Gem);
                if (rng.Chance(0.5f)) PutIfEmpty(w, deep.x + 1, deep.y, F.Golem);
                dName = "The Sealed Vault"; dDesc = "Cyclopean brick, one door, no hinges on your side. Someone wanted this kept.";
                break;
            case 7: // explorer's last camp
                w.SetFeat(deep.x, deep.y, F.Tent);
                PutIfEmpty(w, deep.x + 1, deep.y, F.Embers);
                PutIfEmpty(w, deep.x - 1, deep.y + 1, F.Skeleton);
                PutIfEmpty(w, deep.x + 1, deep.y + 1, F.Crate);
                PutIfEmpty(w, deep.x, deep.y - 1, F.Treasure);
                dName = "The Last Camp"; dDesc = "A tent, a cold fire, a pack never unpacked. The journal stops mid-sentence.";
                break;
            default: // buried shrine
                PutIfEmpty(w, deep.x - 2, deep.y, F.Column); PutIfEmpty(w, deep.x + 2, deep.y, F.Column);
                w.SetFeat(deep.x, deep.y, F.DarkAltar);
                PutIfEmpty(w, deep.x, deep.y + 1, F.Treasure);
                PutIfEmpty(w, deep.x - 1, deep.y - 1, F.Statue);
                dName = "The Buried Shrine"; dDesc = "An altar older than the tunnels around it. The offerings are still warm.";
                break;
        }
        w.Reserve(deep.x, deep.y, 5);

        // sometimes something has moved in between you and it
        if (rng.Chance(0.35f))
        {
            var guard = spine[spine.Count * 3 / 4];
            Sprinkle(w, rng, guard.x, guard.y, 3, F.Goblin, 3 + rng.Next(3));
            PutNear(w, rng, guard.x, guard.y, F.Campfire);
        }
        else if (rng.Chance(0.3f))
        {
            var guard = spine[spine.Count * 3 / 4];
            Sprinkle(w, rng, guard.x, guard.y, 3, F.Webs, 5);
            PutNear(w, rng, guard.x, guard.y, F.Spider);
        }

        string name = rng.Chance(0.5f) ? $"The {Names.Adjective(rng)} Delve" : $"Caverns of {Names.Figure(rng)}";
        w.AddPoi("cave system", name, ex, ey,
            "A true cave system: the dark goes in a long way, and the air moves.");
        w.AddPoi("deep discovery", dName, deep.x, deep.y, dDesc);
        return true;
    }

    /// No site may be sealed into the mountains. For every POI, measure the
    /// walking distance to genuinely open country (big connected lowland);
    /// anything cut off gets an access path carved before the rock fill: a
    /// windy goat trail for most sites, a dead-straight carved gallery road
    /// for the dwarves, who do not walk around things.
    public static void MountainAccess(World w, Rng rng)
    {
        // label open components (non-mountain land), note the big ones
        var comp = new int[W * H];
        Array.Fill(comp, -1);
        var sizes = new List<int>();
        var q = new Queue<int>();
        for (int i = 0; i < W * H; i++)
        {
            if (comp[i] >= 0) continue;
            int x0 = i % W, y0 = i / W;
            if (w.IsWater(x0, y0) || Mountainish(w, x0, y0)) continue;
            int id = sizes.Count, size = 0;
            comp[i] = id; q.Enqueue(i);
            while (q.Count > 0)
            {
                int c = q.Dequeue(); size++;
                int cx = c % W, cy = c / W;
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int x = cx + dx, y = cy + dy;
                    if (!World.In(x, y)) continue;
                    int n = y * W + x;
                    if (comp[n] >= 0 || w.IsWater(x, y) || Mountainish(w, x, y)) continue;
                    comp[n] = id; q.Enqueue(n);
                }
            }
            sizes.Add(size);
        }

        // distance to big-open across all dry land, rock included
        var dist = new int[W * H];
        Array.Fill(dist, -1);
        for (int i = 0; i < W * H; i++)
            if (comp[i] >= 0 && sizes[comp[i]] >= 2000) { dist[i] = 0; q.Enqueue(i); }
        while (q.Count > 0)
        {
            int c = q.Dequeue();
            int cx = c % W, cy = c / W;
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int x = cx + dx, y = cy + dy;
                if (!World.In(x, y) || w.IsWater(x, y)) continue;
                int n = y * W + x;
                if (dist[n] >= 0) continue;
                dist[n] = dist[c] + 1;
                q.Enqueue(n);
            }
        }

        int carved = 0;
        foreach (var p in w.Pois)
        {
            // these are meant to be reached another way (tunnels, causeways)
            if (p.Type is "deep discovery" or "yanel" or "ancient tower" or "landmark detail" or "mountain pass") continue;
            // water-centred POIs (springs, pools) start from their shore
            int i0 = p.Y * W + p.X;
            if (dist[i0] < 0)
            {
                for (int dy = -3; dy <= 3 && dist[i0] < 0; dy++)
                    for (int dx = -3; dx <= 3 && dist[i0] < 0; dx++)
                        if (World.In(p.X + dx, p.Y + dy) && dist[(p.Y + dy) * W + p.X + dx] >= 0)
                            i0 = (p.Y + dy) * W + p.X + dx;
            }
            int d0 = dist[i0];
            if (d0 <= 2) continue; // at or beside open country already

            // walk the distance field downhill to open ground
            var path = new List<int>();
            int cur = i0, guard = 0;
            while (dist[cur] > 0 && guard++ < 500)
            {
                int best = -1, bd = dist[cur];
                int cx = cur % W, cy = cur / W;
                foreach (var (dx, dy) in new[] { (1, 0), (0, 1), (-1, 0), (0, -1) })
                {
                    int x = cx + dx, y = cy + dy;
                    if (!World.In(x, y)) continue;
                    int n = y * W + x;
                    if (dist[n] >= 0 && dist[n] < bd) { bd = dist[n]; best = n; }
                }
                if (best < 0) break;
                cur = best;
                path.Add(cur);
            }
            if (path.Count == 0 || dist[cur] != 0) continue;

            bool dwarf = p.Type is "dwarven hold" or "sealed delving";
            if (dwarf && StraightClear(w, p.X, p.Y, cur % W, cur / W))
                CarveGallery(w, rng, p.X, p.Y, cur % W, cur / W);
            else
                CarveDefile(w, path);
            carved++;
        }
        Console.WriteLine($"[gen]   mountain access paths: {carved}");
    }

    /// The gradient-descent path reads as a surveyor's line; a mountain
    /// defile should wander. Perpendicular wobble (faded at both ends so it
    /// still meets the site and the exit), two-to-three tiles wide with
    /// ragged edges: scree floor, a worn trail line down the middle, and the
    /// odd widening where the walls step back.
    private static void CarveDefile(World w, List<int> path)
    {
        ulong seed = Rng.Hash((ulong)path[0], (ulong)path[^1]);
        float phase = seed % 628 / 100f;
        float wave = 13f + seed % 9;
        float amp = 1.8f + (seed >> 8) % 3;
        int prevOff = 0;
        for (int i = 0; i < path.Count; i++)
        {
            int cx = path[i] % W, cy = path[i] / W;
            // local direction, smoothed over a few steps
            int ia = Math.Max(0, i - 3), ib = Math.Min(path.Count - 1, i + 3);
            float dx = path[ib] % W - path[ia] % W, dy = path[ib] / W - path[ia] / W;
            float len = MathF.Sqrt(dx * dx + dy * dy);
            float px = len > 0.01f ? -dy / len : 0, py = len > 0.01f ? dx / len : 0;
            float fade = MathF.Min(1f, MathF.Min(i, path.Count - 1 - i) / 10f);
            int off = (int)MathF.Round(MathF.Sin(i / wave * MathF.PI * 2 + phase) * amp * fade);
            off = Math.Clamp(off, prevOff - 1, prevOff + 1);     // corridor stays connected
            prevOff = off;
            int ox = cx + (int)MathF.Round(px * off), oy = cy + (int)MathF.Round(py * off);
            if (!World.In(ox, oy) || w.IsWater(ox, oy)) { ox = cx; oy = cy; }

            for (int ddy = -1; ddy <= 1; ddy++)
                for (int ddx = -1; ddx <= 1; ddx++)
                {
                    if (ddx != 0 && ddy != 0 &&
                        Rng.Hash((ulong)(ox + ddx) * 31UL, (ulong)(oy + ddy) * 17UL) % 3 == 0) continue; // ragged corners
                    PaintAccess(w, ox + ddx, oy + ddy, ddx == 0 && ddy == 0);
                }
            // a scree bowl where the walls step back
            if (Rng.Hash((ulong)i * 977UL, seed) % 23 == 0)
                for (int ddy = -2; ddy <= 2; ddy++)
                    for (int ddx = -2; ddx <= 2; ddx++)
                        if (ddx * ddx + ddy * ddy <= 5) PaintAccess(w, ox + ddx, oy + ddy, false);
        }
    }

    private static void PaintAccess(World w, int x, int y, bool center = true)
    {
        if (!World.In(x, y) || w.IsWater(x, y) || w.IsStructure(x, y)) return;
        byte t = w.Ter(x, y);
        if (t == T.CaveFloor || t == T.Trail || t == T.DirtRoad || t == T.StoneRoad || t == T.FloorStone) return;
        ushort f = w.Feat(x, y);
        if (f != F.None && f != F.RockPile && f != F.Boulder)
        { if (center) w.SetTer(x, y, T.Trail); return; }   // pave under a kept feature only on the line itself
        w.SetTer(x, y, center ? T.Trail : T.Scree);
        if (f == F.RockPile || f == F.Boulder) w.SetFeat(x, y, F.None);
    }

    private static bool StraightClear(World w, int x0, int y0, int x1, int y1)
    {
        int steps = Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0));
        if (steps > 90) return false; // too long a bore even for dwarves
        for (int i = 0; i <= steps; i++)
        {
            int x = x0 + (int)MathF.Round((x1 - x0) * (i / (float)steps));
            int y = y0 + (int)MathF.Round((y1 - y0) * (i / (float)steps));
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    if (!World.In(x + dx, y + dy) || w.IsWater(x + dx, y + dy)) return false;
        }
        return true;
    }

    /// The dwarven answer to a mountain in the way: a straight, braced,
    /// runestone-lit gallery road, two tiles wide, right through it.
    private static void CarveGallery(World w, Rng rng, int x0, int y0, int x1, int y1)
    {
        int steps = Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0));
        if (steps == 0) return;
        bool horiz = Math.Abs(x1 - x0) >= Math.Abs(y1 - y0);
        for (int i = 0; i <= steps; i++)
        {
            int x = x0 + (int)MathF.Round((x1 - x0) * (i / (float)steps));
            int y = y0 + (int)MathF.Round((y1 - y0) * (i / (float)steps));
            for (int k = 0; k <= 1; k++)
            {
                int px = horiz ? x : x + k, py = horiz ? y + k : y;
                if (!World.In(px, py) || w.IsWater(px, py) || w.IsStructure(px, py)) continue;
                w.SetTer(px, py, T.FloorStone);
                w.SetFeat(px, py, F.None);
            }
            if (i % 9 == 4)
            {
                int rx = horiz ? x : x + 2, ry = horiz ? y + 2 : y;
                if (World.In(rx, ry) && !w.IsWater(rx, ry) && !w.IsStructure(rx, ry) && w.Feat(rx, ry) == F.None)
                    w.SetFeat(rx, ry, i % 18 == 4 ? F.Runestone : F.Brazier);
            }
        }
    }

    /// The cores of the mountain masses become sheer rock — visibly built-up,
    /// impassable walls — leaving the valleys, goat-trails and cave tunnels as
    /// the only ways through. Runs late so it fills around everything placed.
    public static void SolidRock(World w)
    {
        var dist = new int[W * H];
        Array.Fill(dist, -1);
        var queue = new Queue<int>();
        for (int i = 0; i < W * H; i++)
            if (!Mountainish(w, i % W, i / W)) { dist[i] = 0; queue.Enqueue(i); }
        while (queue.Count > 0)
        {
            int c = queue.Dequeue();
            int cx = c % W, cy = c / W;
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int x = cx + dx, y = cy + dy;
                if (!World.In(x, y)) continue;
                int n = y * W + x;
                if (dist[n] >= 0) continue;
                dist[n] = dist[c] + 1;
                queue.Enqueue(n);
            }
        }
        // Anything decor put here before the fill — loose rocks, trees,
        // creatures — would read as embedded in solid stone. It all yields;
        // only built things, ore seams and marked sites hold their ground.
        var yields = new HashSet<ushort> {
            F.RockPile, F.Boulder, F.Eagle, F.MtnGoat, F.SnowPine, F.Pine,
            F.Shrub, F.DeadTree, F.Wolf, F.Rabbit, F.Deer, F.Moose, F.Flowers,
        };
        for (int i = 0; i < W * H; i++)
        {
            if (dist[i] < 2) continue;
            int x = i % W, y = i / W;
            ushort f = w.Feature[i];
            if ((f != F.None && !yields.Contains(f)) || w.IsStructure(x, y)) continue;
            if ((w.Flags[i] & (1 | 2 | 16)) != 0) continue;
            w.SetFeat(x, y, F.RockWall);
            // and the ground under the fill is rock, not a snowfield
            w.SetTer(x, y, T.Mountain);
        }
    }
}
