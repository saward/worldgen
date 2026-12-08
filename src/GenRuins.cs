namespace WorldGen;

/// Reusable mini-ruin generator: real multi-room floorplans at 20-34 tile
/// scale, not single-blob rubble. A ruin is a building KIND (keep, monastery,
/// temple, mead-hall) crossed with a FATE (abandoned, overgrown, beast den,
/// bandit-occupied, flooded), so the same floorplan machinery yields very
/// different walks. Also called by the ensemble system with a forced fate.
public static partial class Gen
{
    private enum RuinFate { Abandoned, Overgrown, Beasts, Bandits, Flooded }

    // plan codes
    private const byte RP_OUT = 0, RP_FLOOR = 1, RP_WALL = 2, RP_DOOR = 3, RP_COURT = 4;

    private static bool MiniRuinPoi(World w, Rng rng, int x, int y) => MiniRuin(w, rng, x, y);

    private static bool MiniRuin(World w, Rng rng, int cx, int cy, int forcedFate = -1, int forcedKind = -1)
    {
        byte t0 = w.Ter(cx, cy);
        if (t0 == T.Lava || t0 == T.LavaRock || t0 == T.Ash || t0 == T.Ice) return false;

        int kind = forcedKind >= 0 ? forcedKind : rng.Next(4); // 0 keep, 1 monastery, 2 temple, 3 mead-hall
        int hw = kind == 3 ? 13 + rng.Next(4) : 10 + rng.Next(6);
        int hh = kind == 3 ? 6 + rng.Next(3) : 9 + rng.Next(5);
        if (!LandClear(w, cx, cy, Math.Max(hw, hh) + 2)) return false;

        // -------- fate --------
        bool wet = t0 == T.Swamp || t0 == T.Marsh || t0 == T.Jungle;
        bool cold = t0 == T.Snow || t0 == T.Tundra || t0 == T.Taiga;
        RuinFate fate;
        if (forcedFate >= 0) fate = (RuinFate)forcedFate;
        else
        {
            float roll = rng.Float();
            fate = roll < 0.28f ? RuinFate.Abandoned
                 : roll < 0.52f ? RuinFate.Overgrown
                 : roll < 0.74f ? RuinFate.Beasts
                 : roll < 0.90f ? RuinFate.Bandits : RuinFate.Flooded;
        }
        if (fate == RuinFate.Flooded && !wet) fate = RuinFate.Overgrown;
        if (fate == RuinFate.Overgrown && cold) fate = RuinFate.Abandoned;

        // -------- floorplan --------
        int pw = hw * 2 + 1, ph = hh * 2 + 1;
        var plan = new byte[pw * ph];
        for (int py = 0; py < ph; py++)
            for (int px = 0; px < pw; px++)
                plan[py * pw + px] = (px == 0 || py == 0 || px == pw - 1 || py == ph - 1) ? RP_WALL : RP_FLOOR;

        var leaves = new List<(int x0, int y0, int x1, int y1)>();
        SplitRooms(plan, pw, rng, 1, 1, pw - 2, ph - 2, leaves, kind == 3 ? 2 : 5);

        // gate through the curtain wall, roughly mid-south
        int gx = pw / 2 + rng.Range(-3, 4);
        plan[(ph - 1) * pw + gx] = RP_DOOR;
        if (kind == 0) plan[0 * pw + (pw / 2 + rng.Range(-3, 4))] = RP_DOOR; // keeps get a postern

        // keeps: one leaf becomes an open courtyard; corner turrets
        if (kind == 0 && leaves.Count > 1)
        {
            var court = leaves[rng.Next(leaves.Count)];
            for (int py = court.y0; py <= court.y1; py++)
                for (int px = court.x0; px <= court.x1; px++)
                    plan[py * pw + px] = RP_COURT;
            foreach (var (tx, ty) in new[] { (0, 0), (pw - 5, 0), (0, ph - 5), (pw - 5, ph - 5) })
                for (int py = ty; py < ty + 5; py++)
                    for (int px = tx; px < tx + 5; px++)
                        plan[py * pw + px] = (px == tx || py == ty || px == tx + 4 || py == ty + 4) ? RP_WALL : RP_FLOOR;
        }
        // monasteries: a cloister garden leaf
        if (kind == 1 && leaves.Count > 1)
        {
            var garden = leaves[rng.Next(leaves.Count)];
            for (int py = garden.y0; py <= garden.y1; py++)
                for (int px = garden.x0; px <= garden.x1; px++)
                    plan[py * pw + px] = RP_COURT;
        }

        // -------- stamp, with ruin --------
        // Wall survival varies by fate: squatters shore walls up, roots pull
        // them down. Hash keeps it stable regardless of visit order.
        float keep = fate switch
        {
            RuinFate.Bandits => 0.80f,
            RuinFate.Abandoned => 0.66f,
            RuinFate.Beasts => 0.60f,
            _ => 0.52f,
        };
        int x0 = cx - hw, y0 = cy - hh;
        for (int py = 0; py < ph; py++)
            for (int px = 0; px < pw; px++)
            {
                int x = x0 + px, y = y0 + py;
                if (!World.In(x, y)) continue;
                byte c = plan[py * pw + px];
                if (c == RP_OUT) continue;
                w.Flag(x, y, 4);
                w.SetFeat(x, y, F.None);
                float h1 = (Rng.Hash((ulong)x * 73856093UL, (ulong)y * 19349663UL) & 1023) / 1024f;
                float h2 = (Rng.Hash((ulong)y * 83492791UL, (ulong)x * 2654435761UL) & 1023) / 1024f;
                switch (c)
                {
                    case RP_FLOOR:
                        if (fate == RuinFate.Flooded) w.SetTer(x, y, h1 < 0.75f ? T.Marsh : T.FloorStone);
                        else if (fate == RuinFate.Overgrown) w.SetTer(x, y, h1 < 0.45f ? T.FloorStone : (h1 < 0.8f ? T.Grass : T.Forest));
                        else w.SetTer(x, y, h1 < 0.72f ? T.FloorStone : t0);
                        break;
                    case RP_COURT:
                        w.SetTer(x, y, kind == 1 ? T.Meadow : T.Courtyard);
                        break;
                    case RP_WALL:
                        w.SetTer(x, y, T.FloorStone);
                        if (h1 < keep) w.SetFeat(x, y, h2 < 0.6f ? F.WallStone : F.WallRuin);
                        else if (h2 < 0.45f) w.SetFeat(x, y, F.Rubble);
                        break;
                    case RP_DOOR:
                        w.SetTer(x, y, T.FloorStone);
                        if (h1 < 0.2f) w.SetFeat(x, y, F.Door);
                        break;
                }
            }

        // -------- kind furniture (pre-ruin identity, half-wrecked) --------
        var inner = leaves.Count > 0 ? leaves[rng.Next(leaves.Count)] : (1, 1, pw - 2, ph - 2);
        int icx = x0 + (inner.Item1 + inner.Item3) / 2, icy = y0 + (inner.Item2 + inner.Item4) / 2;
        switch (kind)
        {
            case 1: // monastery: chapel altar, a few gravestones outside the wall
                PutIfEmpty(w, icx, icy, F.Altar);
                PutIfEmpty(w, icx - 1, icy + 1, F.Bookshelf);
                for (int k = 0; k < 5; k++)
                    PutIfEmpty(w, cx - hw + 2 + k * 2, cy + hh + 2, F.Gravestone);
                break;
            case 2: // temple: twin colonnades flanking the gate axis, idol at the head
                for (int py = 3; py < ph - 3; py += 3)
                {
                    if (plan[py * pw + gx - 2] == RP_FLOOR) PutIfEmpty(w, x0 + gx - 2, y0 + py, F.Column);
                    if (plan[py * pw + gx + 2] == RP_FLOOR) PutIfEmpty(w, x0 + gx + 2, y0 + py, F.Column);
                }
                PutIfEmpty(w, x0 + gx, y0 + 2, F.Statue);
                PutIfEmpty(w, x0 + gx, y0 + 3, F.Altar);
                break;
            case 3: // mead-hall: long tables, cold hearth
                for (int k = -4; k <= 4; k += 2) PutIfEmpty(w, cx + k, cy - 1, F.Table);
                PutIfEmpty(w, cx, cy + 1, F.Campfire);
                PutIfEmpty(w, cx - hw + 3, cy, F.Throne);
                break;
        }

        // -------- fate dressing --------
        Sprinkle(w, rng, cx, cy, Math.Min(hw, hh) - 1, F.Rubble, 5 + rng.Next(4));
        string denizen = "", desc;
        switch (fate)
        {
            case RuinFate.Abandoned:
                Sprinkle(w, rng, cx, cy, hw - 2, F.Skeleton, rng.Next(3));
                Sprinkle(w, rng, cx, cy, hw - 2, F.Raven, 1 + rng.Next(2));
                if (rng.Chance(0.35f)) Sprinkle(w, rng, cx, cy, 4, F.Treasure, 1);
                desc = "Dust and fallen stone. Nothing has lived here for a long time.";
                break;
            case RuinFate.Overgrown:
                Sprinkle(w, rng, cx, cy, hw - 2, F.Fern, 6);
                Sprinkle(w, rng, cx, cy, hw - 2, F.Shrub, 5);
                Sprinkle(w, rng, cx, cy, hw - 2, F.Oak, 2 + rng.Next(3));
                Sprinkle(w, rng, cx, cy, hw - 2, F.Flowers, 3);
                if (rng.Chance(0.25f)) Sprinkle(w, rng, cx, cy, 4, F.Pixie, 2);
                else if (rng.Chance(0.4f)) Sprinkle(w, rng, cx, cy, 5, F.Deer, 2);
                if (rng.Chance(0.3f)) Sprinkle(w, rng, cx, cy, 4, F.Treasure, 1);
                desc = "The forest has come in through the broken roof.";
                break;
            case RuinFate.Beasts:
                switch (rng.Next(4))
                {
                    case 0: PutNear(w, rng, icx, icy, F.Bear); denizen = "A bear"; break;
                    case 1: Sprinkle(w, rng, cx, cy, hw - 3, F.Wolf, 3 + rng.Next(3)); denizen = "A wolf pack"; break;
                    case 2:
                        Sprinkle(w, rng, cx, cy, hw - 3, F.Webs, 6 + rng.Next(4));
                        PutNear(w, rng, icx, icy, F.Spider); denizen = "Spiders"; break;
                    default: Sprinkle(w, rng, cx, cy, hw - 3, F.Boar, 2 + rng.Next(2)); denizen = "Boars"; break;
                }
                Sprinkle(w, rng, cx, cy, hw - 2, F.Bones, 4 + rng.Next(3));
                if (rng.Chance(0.45f)) Sprinkle(w, rng, cx, cy, 4, F.Treasure, 1);
                desc = $"{denizen} denned in the ruin. Bones at the threshold.";
                break;
            case RuinFate.Bandits:
                PutIfEmpty(w, icx, icy, F.Campfire);
                Sprinkle(w, rng, cx, cy, hw - 3, F.Bandit, 4 + rng.Next(3));
                Sprinkle(w, rng, cx, cy, hw - 3, F.Crate, 2 + rng.Next(2));
                Sprinkle(w, rng, cx, cy, hw - 3, F.Barrel, 2);
                Sprinkle(w, rng, cx, cy, hw - 3, F.Tent, 1 + rng.Next(2));
                if (rng.Chance(0.3f)) PutNear(w, rng, cx, cy + hh - 2, F.Gallows);
                if (rng.Chance(0.65f)) Sprinkle(w, rng, cx, cy, 4, F.Treasure, 1 + rng.Next(2));
                desc = "Smoke rises from inside the broken walls. Someone lives here now.";
                break;
            default: // Flooded
                Sprinkle(w, rng, cx, cy, hw - 2, F.Reeds, 7 + rng.Next(4));
                Sprinkle(w, rng, cx, cy, hw - 2, F.Frog, 3);
                if (rng.Chance(0.3f)) PutNear(w, rng, icx, icy, F.Croc);
                if (rng.Chance(0.4f)) Sprinkle(w, rng, cx, cy, 4, F.Treasure, 1);
                desc = "Black water stands hip-deep in the old halls. Something glints below.";
                break;
        }

        string name = kind switch
        {
            0 => rng.Chance(0.5f) ? $"Keep of {Names.Figure(rng)}" : $"{Names.Adjective(rng)} Keep",
            1 => rng.Chance(0.5f) ? $"Cloister of {Names.Figure(rng)}" : $"{Names.Adjective(rng)} Abbey",
            2 => rng.Chance(0.5f) ? $"Temple of {Names.Figure(rng)}" : $"The {Names.Adjective(rng)} Fane",
            _ => rng.Chance(0.5f) ? $"Hall of {Names.Figure(rng)}" : $"{Names.Town(rng)} Hall",
        };
        string type = kind switch { 0 => "ruined keep", 1 => "ruined abbey", 2 => "ruined temple", _ => "ruined hall" };
        w.Reserve(cx, cy, Math.Max(hw, hh) + 4);
        w.AddPoi(type, name, cx, cy, desc);
        return true;
    }

    /// Recursive room subdivision: wall lines with door gaps, down to leaves.
    private static void SplitRooms(byte[] plan, int pw, Rng rng, int x0, int y0, int x1, int y1, List<(int, int, int, int)> leaves, int maxDepth, int depth = 0)
    {
        int wdt = x1 - x0 + 1, hgt = y1 - y0 + 1;
        bool splitV = wdt > hgt || (wdt == hgt && rng.Chance(0.5f));
        if ((splitV ? wdt : hgt) <= 11 || depth >= maxDepth)
        {
            leaves.Add((x0, y0, x1, y1));
            return;
        }
        if (splitV)
        {
            int sx = x0 + 5 + rng.Next(wdt - 10);
            for (int y = y0; y <= y1; y++) plan[y * pw + sx] = RP_WALL;
            plan[(y0 + 1 + rng.Next(hgt - 2)) * pw + sx] = RP_DOOR;
            SplitRooms(plan, pw, rng, x0, y0, sx - 1, y1, leaves, maxDepth, depth + 1);
            SplitRooms(plan, pw, rng, sx + 1, y0, x1, y1, leaves, maxDepth, depth + 1);
        }
        else
        {
            int sy = y0 + 5 + rng.Next(hgt - 10);
            for (int x = x0; x <= x1; x++) plan[sy * pw + x] = RP_WALL;
            plan[sy * pw + (x0 + 1 + rng.Next(wdt - 2))] = RP_DOOR;
            SplitRooms(plan, pw, rng, x0, y0, x1, sy - 1, leaves, maxDepth, depth + 1);
            SplitRooms(plan, pw, rng, x0, sy + 1, x1, y1, leaves, maxDepth, depth + 1);
        }
    }
}
