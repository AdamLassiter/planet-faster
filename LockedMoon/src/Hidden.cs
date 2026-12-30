using System;
using System.Collections.Generic;

namespace LockedMoon;

/// <summary>What there is to find away from the roads: in the wrecks, in caves and side valleys, and among the rocks. Only facts and maths.</summary>
public static class Hidden
{
    // Written into saves when a chest has been opened. Never change them.
    internal const int InWreck = 172000180;
    const int InHollow = 172000100, InHollowGold = 172000140, AtFormation = 172000400;

    /// <summary>What a chest can hold: the further from the middle, or the later its place opens, the higher the level.</summary>
    static readonly string[][] Loot =
    {
        new[] { "Silicon", "Magnesium", "Titanium", "Aluminium", "Cobalt", "Iron", "ice", "Sulfur", "OxygenCapsule1", "WaterBottle1", "astrofood", "Seed0" },
        new[] { "Aluminium", "Iridium", "Alloy", "Cobalt", "Sulfur", "Osmium", "Seed1", "Vegetable0Seed", "OxygenCapsule1", "WaterBottle1", "RedPowder1", "Fertilizer1" },
        new[] { "Iridium", "Uranim", "Osmium", "Alloy", "Zeolite", "Rod-iridium", "Bioplastic1", "Tree0Seed", "Vegetable1Seed", "Explosive", "Mutagen1", "Seed3", "BlueprintT1" },
        new[] { "Alloy", "Rod-uranium", "Rod-alloy", "Rod-osmium", "Zeolite", "CircuitBoard1", "FabricBlue", "Mutagen1", "Tree1Seed", "PulsarQuartz", "BlueprintT1", "RocketReactor" },
    };
    static readonly string[] Riches = { "PulsarQuartz", "FusionEnergyCell", "RocketReactor", "Mutagen3", "SmartFabric", "SolarQuartz", "TerraTokens500", "CircuitBoard1", "TreeRoot", "Rod-uranium" };

    internal static string[] Fill(int id, int level)
    {
        var random = new Random(id);
        var kinds = Loot[Math.Max(0, Math.Min(Loot.Length - 1, level))];
        var all = new List<string>();
        for (int i = 0; i < 4; i++) { string item = kinds[random.Next(kinds.Length)]; for (int n = item.Contains("Seed") || item.StartsWith("Blueprint") || item == "RocketReactor" ? 1 : 1 + random.Next(3); n > 0; n--) all.Add(item); }
        return all.GetRange(0, Math.Min(12, all.Count)).ToArray();
    }

    internal static string[] Gold(int id)
    {
        var random = new Random(id);
        var all = new List<string> { "TerraTokens1000" };
        for (int i = 0; i < 4; i++) { string item = Riches[random.Next(Riches.Length)]; all.Add(item); if (item != "RocketReactor") all.Add(item); }
        return all.ToArray();
    }

    internal static Ruins.Chest Blue(int id, double west, double north, int level) => new Ruins.Chest { Id = id, West = west, North = north, Loot = Fill(id, level) };
    internal static Ruins.Chest Golden(int id, double west, double north) => new Ruins.Chest { Id = id, West = west, North = north, Gold = true, Loot = Gold(id) };

    internal static int Level(double west) => Math.Abs(west) < Climate.Strip ? 0 : Math.Abs(west) < Deposits.NearBand ? 1 : Math.Abs(west) < Deposits.MiddleBand ? 2 : 3;

    static int Opening(double index) => index < Stages.FirstStir ? 0 : index < Stages.Thaw ? 1 : index < Stages.Rain ? 2 : 3;

    /// <summary>Hollows and formations whose chest is a golden one, or that have one more.</summary>
    static readonly int[] GoldHollows = { 1, 7, 9, 11, 20, 22 };

    public static List<Ruins.Site> Sites()
    {
        var all = new List<Ruins.Site>();
        foreach (var wreck in Wrecks.All) all.Add(Inside(wreck));
        foreach (var h in Hollows.All)
        {
            var (west, north) = h.Middle;
            var chests = new List<Ruins.Chest> { Blue(InHollow + h.Number, 0, 0, Math.Max(Opening(h.Opens), Level(west) - 1)) };
            // Against the wall at the very end.
            var end = h.Points[h.Last];
            if (Array.IndexOf(GoldHollows, h.Number) >= 0) chests.Add(Golden(InHollowGold + h.Number, end.west - west, end.north - north));
            var site = new Ruins.Site { Name = h.Cave ? "Cave" : "Side valley", West = west, North = north, Chests = chests.ToArray() };
            foreach (var (number, log) in Notes) if (number == h.Number) site.Logs = new[] { log };
            all.Add(site);
        }
        var hiding = Formations.All.FindAll(f => f.Hides);
        foreach (var f in hiding)
            all.Add(new Ruins.Site { Name = "Formation", West = f.ChestWest, North = f.ChestNorth, Chests = new[] { Array.IndexOf(Formations.Golden, f.Number) >= 0 ? Golden(AtFormation + f.Number, 0, 0) : Blue(AtFormation + f.Number, 0, 0, Level(f.West)) } });
        return all;
    }

    static readonly (int hollow, Ruins.Log log)[] Notes =
    {
        (3, Ruins.L("Cave3", 2.5, 1.5)),
        (5, Ruins.L("Cave5", 2.5, 1.5)),
    };

    /// <summary>Where people lived beside each ship, in metres towards its nose and to its right.</summary>
    internal static (double along, double across) Camp(Wrecks.Wreck s) => s.Rooms > 0 ? (23, 17) : (3, 11);

    /// <summary>What was left aboard, or null.</summary>
    internal static Ruins.Log? Second(Wrecks.Wreck s) => s.Number == 1 || s.Number == 3 ? null : Ruins.L("Wreck" + s.Number + "b", 0, 0);

    static Ruins.Site Inside(Wrecks.Wreck s)
    {
        Ruins.Piece Thing(string model, double along, double across, double turn, double tilt = 0, double sink = 0.05, double scale = 1)
        {
            var (w, n) = Wrecks.Place(s, along, across);
            return Ruins.P(model, w - s.West, n - s.North, s.Heading + turn, scale, tilt, sink);
        }
        (double west, double north) Spot(double along, double across) { var (w, n) = Wrecks.Place(s, along, across); return (w - s.West, n - s.North); }
        // Whoever lived here did so on its right side, out of the wind, and left the rest where it fell.
        var (l, wide) = Camp(s);
        bool rooms = s.Rooms > 0;
        double back = rooms ? 42 : s.Length / 2 + 3;
        var bench = Spot(l + 2, wide); var log = Spot(l + 4, wide - 2);
        var chests = new List<Ruins.Chest> { Blue(InWreck + s.Number * 4 + 1, bench.west, bench.north, Level(s.West) + 1) };
        var logs = new List<Ruins.Log> { Ruins.L("Wreck" + s.Number + "a", log.west, log.north) };
        if (!rooms)
        {
            var hold = Spot(-10, -9.5); var cabin = Spot(-s.Length / 2 - 7, 1.5); var second = Spot(-6, -9);
            chests.Add(Blue(InWreck + s.Number * 4, hold.west, hold.north, Level(s.West))); chests.Add(Blue(InWreck + s.Number * 4 + 2, cabin.west, cabin.north, Level(s.West) + 1));
            if (Second(s) is Ruins.Log b) { b.West = second.west; b.North = second.north; logs.Add(b); }
        }
        string cargo = s.Number == 0 ? "P_Container_02" : s.Number == 3 ? "P_Container_03" : "P_Char_Barrels_01";
        var pieces = new List<Ruins.Piece>
        {
            Thing("BedSimple", l - 1, wide + 3.5, 80), Thing("BedSimple", l - 5, wide + 3.5, 100), Thing("Desktop1", l + 4, wide + 2.5, 200), Thing(s.Number % 2 == 0 ? "EnergyGenerator4" : "CraftStation1", l - 11, wide + 2, 180, 8, 0.15),
            Thing(cargo, -back, -5, 30, 0, 0.3), Thing(cargo, -back - 8, 5, 75, 14, 0.5), Thing(cargo, -4, rooms ? -31 : -13, 100, -9, 0.4),
        };
        if (!rooms) pieces.Insert(0, Thing(s.Model, 0, 0, 180, -s.Dive, s.Sink, s.Size));
        return new Ruins.Site { Name = s.Name, West = s.West, North = s.North, Level = 13, Chests = chests.ToArray(), Pieces = pieces.ToArray(), Logs = logs.ToArray() };
    }
}
