using System;
using System.Collections.Generic;
using static LockedMoon.Later;

namespace LockedMoon;

/// <summary>A mining town on the cold side of the twilight, and what its people took underground with them. Only facts and maths.</summary>
public static class Lowgate
{
    const double Flat = 173.3, LowWest = -340, HighWest = -238, LowNorth = -367, HighNorth = -304;

    /// <summary>The ground under the town is almost level, but the cliffs around it stay.</summary>
    internal static double Level(double x, double z, double height)
    {
        double west = z - Ground.CentreZ, north = x - Ground.CentreX;
        if (west < LowWest - 14 || west > HighWest + 14 || north < LowNorth - 14 || north > HighNorth + 14) return height;
        double out_ = Math.Max(Math.Max(LowWest - west, west - HighWest), Math.Max(LowNorth - north, north - HighNorth)), off = height - Flat;
        return height - off * 0.88 * (1 - Ground.Smooth((out_ + 4) / 16)) * (1 - Ground.Smooth((Math.Abs(off) - 2.5) / 4));
    }

    internal static Place Town()
    {
        var p = new Place { Name = "Lowgate", West = -290, North = -335, Reach = 78 };
        // The company's own buildings, like the ones that it left on other moons. Inside, "z" is towards their front door or ramp and "x" to the right of it.
        const double Office = 0, OfficeWest = -284, OfficeNorth = -353.6;
        double u = Stand(p, "Station Controle", OfficeWest, OfficeNorth, Office, 15, 0.93);
        double at = u + 1.02;
        (double west, double north) In(double x, double z) => (OfficeWest + z, OfficeNorth + x);
        void Put(string model, double x, double z, double turn) { var (w, n) = In(x, z); p.Put(model, w, n, at, turn); }
        void Shine(double x, double z, double up = 3.4) { var (w, n) = In(x, z); p.Shine(w, n, at + up, 1); }
        // The hall in the middle: everybody ate here.
        foreach (double z in new[] { -1.8, 2.22 }) { Put("Table1", 1.4, z, 90); foreach (double x in new[] { 3.0, -0.2 }) foreach (double y in new[] { z - 1, z + 1 }) { var (w, n) = In(x, y); var (tw, tn) = In(1.4, y); p.Seat("Chair1", w, n, at, tw, tn); } }
        Put("CookingStation1", -4.4, 3.4, 270); Put("Counter1", -4.4, 0.4, 0); Put("Fridge1", -4.4, -2.4, 180);
        { var (w, n) = In(4.6, 2.6); p.Say("Lowgate4", w, n, at); }
        { var (w, n) = In(4.4, -4.6); p.Box(InTown + 1, w, n, at, 0, "astrofood", "WaterBottle1", "astrofood"); }
        Shine(0, 0.5);
        // Around it: the office at the street, the pay room, and the store.
        Put("Desktop1", 11.4, 3.4, 180); { var (w, n) = In(9.6, 3.4); var (tw, tn) = In(11.4, 3.4); p.Seat("Chair1", w, n, at, tw, tn); } Put("Locker1", 9.2, -4.6, 180); Put("Shelves1", 9.2, -6.6, 180);
        { var (w, n) = In(12.2, 6.4); p.Say("Lowgate1", w, n, at); }
        { var (w, n) = In(11.6, -9.6); p.Box(InTown, w, n, at, 1, "BlueprintT1"); }
        Put("Desktop1", -3, 11.6, 90); Put("Server1", 3.8, 12.2, 270);
        { var (w, n) = In(-6.4, 11.8); p.Box(InTown + 5, w, n, at, 1, "TerraTokens500", "WaterBottle1"); }
        Put("CraftStation1", -11.8, -3, 0); Put("RecyclingMachine", -11.6, 5, 0); Put("canister", -11, -8, 0); Put("canister", -10.3, -8.4, 0);
        { var (w, n) = In(-10.6, -11); p.Box(InTown + 2, w, n, at, 2, "Alloy", "Explosive"); }
        Shine(11, 0); Shine(-11, 0); Shine(0, 11); Shine(0, -11);

        // The bunkhouse, on four feet above everything else. Its beds are still in it.
        const double TowerWest = -327, TowerNorth = -321;
        double tower = Stand(p, "P_Small_Tower_Room_04", TowerWest, TowerNorth, 270, 9, 2.15);
        { var (w, n) = Turned(TowerWest, TowerNorth, 270, -3, -1.5); p.Say("Lowgate3", w, n, tower + 4); }
        // Its doorway has a gap behind the ramp.
        { var (w, n) = Turned(TowerWest, TowerNorth, 270, 0, 6.2); p.Put("P_Grid_Plateform_02", w, n, tower + 3.74, 90, 0, 0.75); }
        foreach (double up in new[] { 4.0, 9.0, 14.0 }) { var (w, n) = Turned(TowerWest, TowerNorth, 270, -1, 4); p.Shine(w, n, tower + up + 3, 1); }

        // Two rooms: whoever measured the rock, and whoever looked after the people.
        const double LabWest = -296, LabNorth = -313.5;
        double lab = Stand(p, "P_Small_Base_02", LabWest, LabNorth, 180, 10, 0.15);
        double floor = lab + 1.27;
        void Lab(string model, double x, double z, double turn) { var (w, n) = Turned(LabWest, LabNorth, 180, x, z); p.Put(model, w, n, floor, 180 + turn); }
        Lab("Desktop1", -7, -10.4, 90); Lab("Server1", -1.4, -10.2, 90); Lab("Table1", -10.4, -4.6, 0);
        Lab("BedSimple", -5.6, 9.8, 90); Lab("BedSimple", -9.4, 9.8, 90); Lab("Shower1", -13.4, 8.4, 0);
        { var (w, n) = Turned(LabWest, LabNorth, 180, -4.4, -7.8); p.Say("Lowgate2", w, n, floor); }
        { var (w, n) = Turned(LabWest, LabNorth, 180, -9.6, -8.6); p.Box(InTown + 3, w, n, floor, 2, "Uranim", "Osmium"); }
        { var (w, n) = Turned(LabWest, LabNorth, 180, -3, 7.4); p.Say("Lowgate5", w, n, floor); }
        { var (w, n) = Turned(LabWest, LabNorth, 180, -11.6, 6.4); p.Box(InTown + 4, w, n, floor, 1, "OxygenCapsule1", "OxygenCapsule1", "Mutagen1"); }
        foreach (double z in new[] { -6.0, 6.0 }) { var (w, n) = Turned(LabWest, LabNorth, 180, -7.5, z); p.Shine(w, n, floor + 3, 1); }

        // Upstairs it has no wall on this side where it was built first, because nobody could see that there.
        foreach (double z in new[] { 1.0, -5.0 }) { var (w, n) = Turned(LabWest, LabNorth, 180, -14.23, z); p.Put("P_Wall_Normal_04", w, n, lab + 6.3, 180); }

        // The boss lived over the shop.
        const double HouseWest = -247.5, HouseNorth = -358.5;
        double house = Stand(p, "P_Small_Base_01", HouseWest, HouseNorth, 90, 10, 0.1);
        { var (w, n) = Turned(HouseWest, HouseNorth, 90, 3.4, 2); p.Say("Lowgate7", w, n, house + 6.1); }
        { var (w, n) = Turned(HouseWest, HouseNorth, 90, 3.6, -5); p.Box(InTown + 6, w, n, house + 1.02, 1, "Iridium", "Iridium"); }
        { var (w, n) = Turned(HouseWest, HouseNorth, 90, -4.6, -4); p.Put("Locker1", w, n, house + 1.02, 180); }
        foreach (double up in new[] { 1.0, 6.0 }) { var (w, n) = Turned(HouseWest, HouseNorth, 90, -4, -6); p.Shine(w, n, house + up + 3.1, 1); }

        // What they dug with, to be seen from the road, and what they drove and flew.
        Stand(p, "P_Drilling_Machine_03", -333, -291, 20, 8, 0.15);
        Stand(p, "P_Rover_Mark_01", -224, -371, 100, 6, 0.06);
        Stand(p, "P_Spaceship_Akorn_Mark_2", -245, -291, 130, 5, 0.05);
        foreach (var (model, w, n, turn) in new[] { ("P_Container_02", -262.0, -331.0, 25.0), ("P_Container_03", -308.0, -343.5, 80), ("P_Container_02", -327, -344, 95), ("P_Char_Barrels_01", -339.5, -338.5, 40), ("P_Barrel_02", -306.6, -350, 0), ("P_Barrel_02", -304.6, -351.4, 30), ("P_Container_02", -254, -284, 60), ("P_Char_Barrels_01", -250, -300, 10), ("P_Container_03", -322, -298, 15) }) p.Put(model, w, n, Up(w, n) - 0.08, turn);
        p.Put("TrashMetalsScraps1", -265.6, -372, Up(-265.6, -372) - 0.2, 120, 0, 0.8); p.Put("OreExtractor1", -318, -345.5, Up(-318, -345.5) - 0.15, 200); p.Put("EnergyGenerator4", -314, -301, Up(-314, -301) - 0.05, 90);
        // At the gate.
        p.Add("Portal", Beams.Portal(), Skin.Concrete, 5);
        { var g = Mine.Runs[0].At(0, out double dw, out double dn); p.Put("P_Corridor_Small_01", g.west - 3.2 * dw, g.north - 3.2 * dn, Mine.GateUp - 0.95, Math.Atan2(dn, dw) * 180 / Math.PI); }
        p.Boards.Add(new Board { West = -240, North = -340.5, Up = Up(-240, -340.5), Turn = 90, Text = "LOWGATE\nWatch your head" });
        p.Boards.Add(new Board { West = -341.6, North = -341.2, Up = Up(-341.6, -341.2), Turn = 60, Text = "LEVEL 1\nLamps on" });
        for (double w = -344; w <= -240; w += 4) p.Room.Add((w, -336, 5));
        p.Room.Add((-346, -343, 7)); p.Room.Add((-351, -350, 9));
        return p;
    }

    /// <summary>A place inside a building: along its own two sides, from its middle.</summary>
    static (double west, double north) Turned(double west, double north, double turn, double x, double z)
    {
        double c = Math.Cos(turn * Math.PI / 180), s = Math.Sin(turn * Math.PI / 180);
        return (west - x * s + z * c, north + x * c + z * s);
    }

    /// <summary>Puts a large building on the highest ground under it, a little sunk in. Returns the height of its foot.</summary>
    static double Stand(Place p, string model, double west, double north, double turn, double half, double sink)
    {
        double ground = -1e9;
        for (double w = -half; w <= half; w += 2) for (double n = -half; n <= half; n += 2) { ground = Math.Max(ground, Up(west + w, north + n)); p.Room.Add((west + w, north + n, 4)); }
        p.Put(model, west, north, ground - sink, turn);
        return ground - sink;
    }

    /// <summary>One pipe along a tunnel, each length joined to the next. Both ends go into the rock.</summary>
    static void Lay(Place p, Mine.Run run)
    {
        const double size = 0.17, length = 23.83 * size - 0.06, up = 0.42;
        (double west, double north, double up) Side(double metres, double over)
        {
            double w = 0, n = 0, u = 0;
            for (int k = -3; k <= 3; k++) // round the corners
            {
                var a = run.At(Math.Max(0, Math.Min(run.Length, metres + k * 0.8)), out double dw, out double dn);
                double off = a.half - 1.25 + over;
                w += (a.west + dn * off) / 7; n += (a.north - dw * off) / 7; u += a.up / 7;
            }
            return (w, n, u + up);
        }
        bool Wall(double m) { var s = Side(m, 0); var t = Side(m, 2.6); return Mine.Air(s.west, s.north, s.up + 0.5, out _) < -0.2 && Mine.Air(t.west, t.north, t.up + 0.5, out _) > 0.5; }
        // The longest stretch that has a wall behind it.
        double from = 0, to = 0, first = -1;
        for (double m = 5; m <= run.Length + 0.5; m += 0.5)
        {
            bool wall = m <= run.Length && Wall(m);
            if (wall && first < 0) first = m;
            if (!wall && first >= 0) { if (m - first > to - from) { from = first; to = m - 0.5; } first = -1; }
        }
        // Its whole way, with a bend into the rock before and after.
        var way = new List<(double west, double north, double up)>();
        for (double o = 3.4; o > 0; o -= 0.2) way.Add(Side(from, o));
        for (double m = from; m <= to; m += 0.2) way.Add(Side(m, 0));
        for (double o = 0.2; o <= 7; o += 0.2) way.Add(Side(to, o));
        var at = way[0];
        double Far((double west, double north, double up) b) => Math.Sqrt((b.west - at.west) * (b.west - at.west) + (b.north - at.north) * (b.north - at.north) + (b.up - at.up) * (b.up - at.up));
        for (int i = 1; i < way.Count; i++)
        {
            if (Far(way[i]) < length) continue;
            var b = way[i];
            double dw = b.west - at.west, dn = b.north - at.north, flat = Math.Sqrt(dw * dw + dn * dn);
            p.Put("P_Pipes_Insert_03", at.west, at.north, at.up, Math.Atan2(dn, dw) * 180 / Math.PI, 90 - Math.Atan2(b.up - at.up, flat) * 180 / Math.PI, size);
            at = b;
            if (Mine.Air(at.west, at.north, at.up, out _) > 0.8 && i > way.Count / 2) break;
        }
    }

    /// <summary>What stands in the tunnels.</summary>
    internal static Place Below()
    {
        var p = new Place { West = -390, North = -500, Reach = 190 };
        p.Add("Winding gear", Beams.Winding(), Skin.Sheet, 2);
        foreach (int side in new[] { -1, 1 }) p.Put("P_Grid_Plateform_02", Mine.ShaftWest, Mine.ShaftNorth + side * 2.6, Mine.ShaftTop - 0.3, 0, 0, 1.3);
        // Pipes along one wall, and pillars that hold up the first tunnels.
        foreach (var run in Mine.Runs)
        {
            void Along(double metres, double side, double up, string model, double turn, double tilt, double size)
            {
                var a = run.At(metres, out double dw, out double dn); double off = side * (a.half - 0.4);
                p.Put(model, a.west - dn * off, a.north + dw * off, a.up + up, Math.Atan2(dn, dw) * 180 / Math.PI + turn, tilt, size);
            }
            if (run.Pipes) Lay(p, run);
            if (run.Frames) for (double m = 6; m < run.Length - 4; m += 9) foreach (int side in new[] { -1, 1 }) Along(m, side, -0.25, "WreckPilar", 0, 0, 0.62);
        }
        foreach (var (w, n, u, crew) in Mine.Lamps()) p.Shine(w, n, u, crew);
        const double hall = 169.5;
        foreach (var (run, metres, off) in new[] { ("Adit", 34.0, 1.1), ("Way to the shaft", 12, 1.0), ("Decline", 60, 1.0) })
        {
            var a = Mine.Find(run).At(metres, out double dw, out double dn);
            p.Put("P_Char_Barrels_01", a.west - dn * off, a.north + dw * off, a.up, Math.Atan2(dn, dw) * 180 / Math.PI + 90, 0, 0.8);
        }
        // Where the shifts met.
        p.Put("Locker1", -351, -451.6, hall, 20); p.Put("Locker1", -352.4, -452.2, hall, 20); p.Put("Locker1", -353.8, -452.8, hall, 20);
        p.Put("Table1", -358, -446.5, hall, 30); p.Seat("Chair1", -359.45, -447.35, hall, -358, -446.5); p.Put("Desktop1", -362.6, -452.5, hall, 110);
        p.Say("Lowgate8", -356.8, -448.6, hall);
        p.Boards.Add(new Board { West = -355.2, North = -453.6, Up = hall, Turn = 200, Text = "LEVEL 2\nDecline" });
        // Stores.
        const double stores = 172;
        p.Put("Shelves1", -313, -410.6, stores, 90); p.Put("Shelves1", -309, -411, stores, 90); p.Put("P_Container_02", -316.4, -402, stores, 105, 0, 0.8); p.Put("P_Technical_Cab_02", -307.4, -410, stores, 215); p.Put("Container1", -308, -404, stores, 60); p.Put("canister", -311, -403, stores); p.Put("canister", -311.7, -403.2, stores);
        p.Say("Lowgate9", -315.2, -407.4, stores);
        p.Box(InMine, -308.6, -408, stores, 2, "Alloy", "Alloy", "Explosive");
        // The canteen underground.
        p.Put("Table1", -318.8, -459.2, hall, 15); p.Put("Table1", -312.8, -460.8, hall, 15); p.Put("CookingStation1", -309, -464.6, hall, 190); p.Put("Fridge1", -312, -465.4, hall, 190);
        foreach (double t in new[] { -318.8, -312.8 })
            foreach (int side in new[] { -1, 1 })
                foreach (double along in new[] { -1.0, 1.0 })
                {
                    double tn = t < -315 ? -459.2 : -460.8, a = 15 * Math.PI / 180, mw = t - along * Math.Sin(a), mn = tn + along * Math.Cos(a);
                    p.Seat("Chair1", mw + side * 1.65 * Math.Cos(a), mn + side * 1.65 * Math.Sin(a), hall, mw, mn);
                }
        p.Box(InMine + 1, -307.8, -459, hall, 1, "astrofood", "astrofood", "WaterBottle1");
        // Over the shaft.
        p.Put("EnergyGenerator4", -400.4, -471.6, 168.5, 45); p.Put("Desktop1", -390.4, -471.6, 168.5, 140);
        p.Say("Lowgate11", -391.6, -469.4, 168.5);
        p.Box(InMine + 2, -400.6, -462.2, 168.5, 2, "Rod-iridium");
        // Below.
        const double foot = 134;
        p.Boards.Add(new Board { West = -390.4, North = -472.6, Up = foot, Turn = 330, Text = "LEVEL 3" });
        p.Put("TrashMetalsCanisters1", -399, -475.4, foot, 80); p.Put("Container1", -388.4, -463, foot, 10);
        p.Say("Lowgate12", -394.4, -473.4, foot);
        p.Say("Lowgate13", -426.4, -438.2, foot);
        p.Box(InMine + 3, -429.6, -433.4, foot, 3, "Rod-osmium");
        void Word(double metres, double side, string text)
        {
            var a = Mine.Find("Soft level").At(metres, out double dw, out double dn);
            p.Boards.Add(new Board { West = a.west - dn * side, North = a.north + dw * side, Up = a.up, Turn = Math.Atan2(-dn, -dw) * 180 / Math.PI, Text = text });
        }
        Word(8, 1.5, "NOT FAR"); Word(52, -1.6, "MIND THE STEP"); Word(96, 1.7, "NEARLY");
        var s = Mine.Find("Soft level").At(30, out _, out _);
        p.Say("Lowgate14", s.west + 1.6, s.north + 0.6, s.up);
        // A side room with somebody's things in it.
        p.Put("BedSimple", -417.4, -562, 121.2, 100); p.Put("FlowerPot1", -414.4, -558.2, 121.2); p.Put("Chair2", -419.4, -556.6, 121.2, 210);
        p.Say("Lowgate15", -416, -557.4, 121.2);
        p.Box(InMine + 4, -413.6, -561, 121.2, 3, "FabricBlue");
        // Beds in a ring, made, looking at the middle. There is room for one more.
        for (int i = 0; i < 12; i++)
        {
            if (i == 3) continue;
            double a = i * Math.PI / 6 + 0.26, w = Mine.HeartWest + 15 * Math.Cos(a), n = Mine.HeartNorth + 15 * Math.Sin(a);
            p.Put("BedSimple", w, n, Mine.ChamberUp + 0.02, a * 180 / Math.PI);
        }
        p.Say("Lowgate16", Mine.HeartWest + 11.4 * Math.Cos(3 * Math.PI / 6 + 0.26), Mine.HeartNorth + 11.4 * Math.Sin(3 * Math.PI / 6 + 0.26), Mine.ChamberUp);
        p.Gold(InMine + 5, Mine.HeartWest - 22, Mine.HeartNorth - 9, Mine.ChamberUp);
        p.Box(InMine + 6, Mine.HeartWest + 6, Mine.HeartNorth - 24, Mine.ChamberUp, 3, "PulsarQuartz", "Mutagen3", "TreeRoot", "Seed3");
        return p;
    }
}
