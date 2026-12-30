using System;
using System.Collections.Generic;

namespace LockedMoon;

/// <summary>What the two crews of the Meridian Project left behind. Only facts and maths.</summary>
public static class Ruins
{
    /// <summary>A thing at a site, in metres west and north of the site's middle. Without a model it is a slab of the given size.</summary>
    public struct Piece
    {
        public string Model;
        public double West, North, Turn, Tilt, Lean, Sink, Scale, Wide, High, Deep;
    }

    public struct Log { public string Id, Sender, Text; public double West, North; }
    public struct Chest { public int Id; public bool Safe, Gold; public string[] Loot; public double West, North; }

    public class Site
    {
        public string Name;
        /// <summary>Metres west and north of the centre of the map.</summary>
        public double West, North;
        /// <summary>How much level ground it looks for near that place. 0 for exactly there.</summary>
        public double Level;
        public Piece[] Pieces = new Piece[0];
        public Log[] Logs = new Log[0];
        public Chest[] Chests = new Chest[0];
        /// <summary>Containers for the endings, by their numbers there.</summary>
        public (int number, double west, double north)[] Slots = new (int, double, double)[0];
        /// <summary>Buttons: None is the pipe to tap on.</summary>
        public (Outcome starts, double west, double north)[] Buttons = new (Outcome, double, double)[0];
    }

    /// <summary>Written into saves when a chest has been opened. Never change them.</summary>
    const int FirstChest = 172000000;
    public const string Warden = Story.Warden;

    internal static Piece P(string model, double west, double north, double turn = 0, double scale = 1, double tilt = 0, double sink = 0.1) =>
        new Piece { Model = model, West = west, North = north, Turn = turn, Scale = scale, Tilt = tilt, Sink = sink };
    static Piece Fallen(string model, double west, double north, double turn, double tilt, double lean, double sink) { var p = P(model, west, north, turn, 1, tilt, sink); p.Lean = lean; return p; }
    /// <summary>A panel out of the wall of one of the stations, six metres wide and four high before it is scaled. Wide from north to south, and it leans over its foot.</summary>
    internal static Piece Wall(double west, double north, double high, double turn = 0, double lean = 0, double sink = 0.4) =>
        new Piece { Model = "P_Wall_Normal_05", West = west, North = north, Turn = turn + 90, Lean = lean, Sink = sink, Scale = high / 4 };
    /// <summary>A note from Story.cs, and where it lies.</summary>
    internal static Log L(string id, double west, double north) { var (sender, text) = Story.Find(id); return new Log { Id = NotePrefix + id, Sender = sender, West = west, North = north, Text = text }; }
    internal const string NotePrefix = "LockedMoon_Log_";
    static Chest C(int number, double west, double north, params string[] loot) => new Chest { Id = FirstChest + number, West = west, North = north, Loot = loot };
    static Chest Safe(int number, double west, double north, params string[] loot) => new Chest { Id = FirstChest + number, West = west, North = north, Loot = loot, Safe = true };

    static readonly Site[] Plan =
    {
        new Site
        {
            Name = "Halfway House", West = 60, North = -260, Level = 16,
            Pieces = new[] { P("pod", 0, 0, 10), P("pod", -9, -7, 55, 1, 7, 0.9), P("Desktop1", 10, 4, 80), P("Desktop1", 10, 9, 100), P("Farm1", -4, 12, 20, 1, 3), P("ComAntenna", 14, -9, 0, 1, 12, 0.4), P("VegetableGrower1", 6, 13, 200) },
            Logs = new[]
            {
                L("Odile1", 9, -1),
                L("Odile2", -3, 16),
                L("Odile3", 16, 6),
            },
            Chests = new[] { C(1, 4, -12, "ice", "ice", "ice", "Sulfur", "Sulfur", "Sulfur", "WaterBottle1", "OxygenCapsule1"), C(2, -10, 9, "astrofood", "astrofood", "Cobalt", "Cobalt", "Aluminium", "Aluminium") },
        },
        new Site
        {
            Name = "Day Station", West = 460, North = 250, Level = 18,
            Pieces = new[]
            {
                P("pod", 0, 0, 0), P("CraftStation1", 11, 3, 200), P("EnergyGenerator2", -14, 10, 90), P("EnergyGenerator2", -14, 0, 90), P("EnergyGenerator2", -14, -10, 90, 1, 25, 0.5),
                P("EnergyGenerator2", -20, 5, 90), P("EnergyGenerator2", -20, -5, 90, 1, 60, 0.3), P("Desktop1", 9, -8, 10), Wall(16, -3.9, 5, 0, 2), Wall(16, 3.9, 5, 0, -3),
            },
            Logs = new[]
            {
                L("Harrow1", 8, -5),
                L("Harrow2", 7, 9),
                L("Tam1", -9, 14),
            },
            Chests = new[] { C(11, 10, 13, "Iridium", "Iridium", "Iridium", "Alloy", "Silicon", "Silicon"), Safe(12, 5, -11, "Explosive", "Explosive", "Alloy", "Alloy", "BlueprintT1") },
        },
        new Site
        {
            Name = "Launch frame", West = 480, North = 330, Level = 13,
            Pieces = new[] { P("P_Circular_Plateform_02", 0, 0, 0, 1, 0, 1.25), P("RocketMap1", 0, 0, 0, 1, 0, -0.7) },
            Logs = new[] { L("Harrow3", 8.5, -6) }, Slots = new[] { (Ending.Hull, 10.0, 3.0) }, Buttons = new[] { (Outcome.Breaker, 11.0, -3.0) },
        },
        new Site
        {
            Name = "Burnt hollow", West = 930, North = -280, Level = 0, Slots = new[] { (Ending.WarmWest, 0.0, 0.0) },
        },
        new Site
        {
            Name = "Frozen hollow", West = -1162, North = 455, Level = 0, Slots = new[] { (Ending.WarmEast, 0.0, 0.0) },
        },
        new Site
        {
            Name = "Beside the eye", West = -1155, North = 492, Level = 0, Slots = new[] { (Ending.Feeding, 0.0, 0.0) },
        },
        new Site
        {
            Name = "Night Station", West = -720, North = -250, Level = 16,
            Pieces = new[] { P("pod", 0, 0, 90), P("Drill3", 13, 6, 0, 1, 9, 0.5), P("ComAntenna", -10, 8, 40), P("Heater1", 8, -7), P("BedSimple", -9, -8, 15), P("BedSimple", -9, -12, 5), P("Desktop1", 0, -11, 180) },
            Logs = new[]
            {
                L("Ines1", 9, 9),
                L("Bo1", 3, -8),
                L("Ines2", -7, 12),
                L("Ines3", -12, -4),
            },
            Chests = new[] { C(21, 5, 11, "ice", "ice", "Osmium", "Osmium", "Cobalt", "Sulfur", "Sulfur"), C(22, -13, 2, "OxygenCapsule1", "WaterBottle1", "Uranim", "Sulfur", "Sulfur", "Sulfur") },
        },
        new Site
        {
            Name = "Broken bridge", West = 60, North = 900 - 46 - 16 - 14, Level = 0,
            Pieces = new[] { P("Bridge", 3.4, 13, 90, 1, 15, -1.9), P("WreckPilar", 7.4, 20, 90, 1, 0, 0.4), P("WreckPilar", 7.4, 20, 90, 1, 0, -6.2), P("WreckPilar", -0.6, 20, 90, 1, 0, 0.4), P("WreckPilar", -0.6, 20, 90, 1, 0, -6.2),
                Fallen("Bridge", 6, 44, 76, 34, 9, 4.2), P("P_Grid_Plateform_02", -9, -5, 35, 1, 6, 0.2), P("EnergyGenerator4", 14, -8, 20, 1, 20, 0.6) },
            Logs = new[] { L("Bridge", -4.6, -5) },
            Chests = new[] { C(31, -5, -10, "Alloy", "Titanium", "Titanium", "Iron", "Iron", "Iron") },
        },
        new Site
        {
            Name = "Keeper's hut", West = -1010, North = 520, Level = 12, Buttons = new[] { (Outcome.None, -13.0, 0.0) },
            Pieces = new[] { P("pod", 0, 0, 90), P("Heater1", 9, 3), P("VegetableGrower1", 8, -6, 90), P("VegetableGrower1", 11, -6, 90), P("ComAntenna", -10, 6, 180, 1, 35, 0.5), P("BedSimple", -8, -7, 90) },
            Logs = new[]
            {
                L("Wren1", 5, -9),
                L("Wren2", 11, -2),
                L("Wren3", -7, 9),
            },
            Chests = new[] { C(41, 4, 9, "Vegetable0Seed", "Vegetable0Seed", "Vegetable1Seed", "Vegetable3Seed", "Vegetable3Seed", "Seed1", "Seed1", "Seed1", "Tree0Seed", "Tree0Seed", "Zeolite", "Zeolite"), C(42, -5, -11, "Sulfur", "Sulfur", "Uranim", "Uranim", "OxygenCapsule1") },
        },
        new Site
        {
            Name = "Warden marker", West = -1150, North = 520 + 45, Level = 0,
            Pieces = new[] { P("SM_obelisk_4", 0, 0, 12, 1.45, 0, 0.8), P("SM_obelisk_4", 4, 2, 40, 0.75, 6, 0.8), P("SM_obelisk_4", -4, 1, -25, 0.9, -5, 0.8) },
            Logs = new[] { L("Marker", 0, -3) },
        },
    };

    /// <summary>The engine ring, in degrees from west towards north. The second to last crew never finished it: only the first engine was ever fired.</summary>
    static readonly double[] EngineAngles = { 30, 90, 140, 210, 270, 330 };
    const double EngineRing = 1450;

    /// <summary>How far it leans, and how high it is as it was made.</summary>
    const double EngineLean = 32, EngineSize = 1.7, EngineHigh = 21.4 * EngineSize;

    /// <summary>The mouth of an engine and the direction in which it burns, both from the middle of its site.</summary>
    public static (double west, double north, double up, double toWest, double toNorth, double toUp) Nozzle(int number)
    {
        double lean = EngineLean * Math.PI / 180, along = (EngineAngles[number] + 90) * Math.PI / 180, s = Math.Sin(lean), c = Math.Cos(lean);
        return (EngineHigh * s * Math.Cos(along), EngineHigh * s * Math.Sin(along), EngineHigh * c + 2.2, s * Math.Cos(along), s * Math.Sin(along), c);
    }

    static Site Engine(int number)
    {
        double angle = EngineAngles[number] * Math.PI / 180;
        // A cruiser's engine on its head, leaning along the ring: all six push the moon the same way round.
        double lean = EngineAngles[number] + 90, along = lean * Math.PI / 180, down = EngineHigh * Math.Cos(EngineLean * Math.PI / 180), over = EngineHigh * Math.Sin(EngineLean * Math.PI / 180);
        var pieces = new List<Piece>
        {
            P("Reactor_05_Front", over * Math.Cos(along), over * Math.Sin(along), lean + 180, EngineSize, 180 - EngineLean, -down - 2.2), P("P_Circular_Plateform_02", 0, 0, 0, 1.5, 0, 1.3),
            P("PlatformForLaunchPad", 12.5 * Math.Cos(along), 12.5 * Math.Sin(along), lean, 1.35, 0, 0.3),
        };
        // The way up is behind it, away from what can be opened. The later the engine, the less there is around it.
        double Between(double a, double b) => Math.Abs(((a - b) % 360 + 540) % 360 - 180);
        double side = Between(lean + 90, 180) > Between(lean - 90, 180) ? lean + 90 : lean - 90;
        if (number < 4) pieces.Add(P("P_Metal_Pylon_01", 17.5 * Math.Cos(side * Math.PI / 180), 17.5 * Math.Sin(side * Math.PI / 180), side + (number % 2 == 0 ? 90 : 270), 1, 0, 0.3));
        var taken = new List<double>();
        foreach (double around in new[] { 180.0, 240, 120, 60, 300, 0, 210, 150, 30, 330 })
        {
            if (taken.Count >= 6 - number) break;
            if (number < 4 && Between(around, side) < 58 || Between(around, lean) < 40 || taken.Exists(t => Between(around, t) < 45)) continue;
            taken.Add(around);
            pieces.Add(P("EnergyGenerator4", 14.5 * Math.Cos(around * Math.PI / 180), 14.5 * Math.Sin(around * Math.PI / 180), around, 1.4, number == 0 ? 6 : 0, 0.4));
        }
        if (number == 0) pieces.Add(Wall(19, 12, 5, 10, 24));
        return new Site
        {
            Name = $"Engine {number + 1}", West = EngineRing * Math.Cos(angle), North = EngineRing * Math.Sin(angle), Level = 20, Pieces = pieces.ToArray(),
            Logs = number == 0 ? new[] { L("Engine1", -18, -4) }
                : number == 3 ? new[] { L("Engine4", -18, 4) } : new Log[0],
            Slots = new[] { (number, -17.0, -9.0) }, Buttons = number == 0 ? new[] { (Outcome.Turning, -21.0, 0.0) } : new (Outcome, double, double)[0],
            Chests = new[] { C(51 + number, -16, 8, number % 2 == 0 ? new[] { "Alloy", "Alloy", "Iridium", "Iridium", "Uranim" } : new[] { "Alloy", "Alloy", "Osmium", "Osmium", "Titanium", "Titanium" }) },
        };
    }

    /// <summary>It lies with its nose to the north, and the crew's camp is beside it. The ship itself is one of Ships.cs.</summary>
    static readonly Site SurveyShip = new Site
    {
        Name = "Survey ship", West = -130, North = -1430, Level = 24,
        Pieces = new[]
        {
            P("Desktop1", -17.5, 27, 20), P("BedSimple", -20, 21, 260), P("BedSimple", -20, 16.6, 275), P("EnergyGenerator4", -21, 10, 0, 1, 25, 0.3), P("ComAntenna", 19, 30, 30, 1, 70, 0.3), P("P_Container_02", -13, -41, 30, 1, 6, 0.4), P("P_Char_Barrels_01", 6, -43, 70, 1, 0, 0.2),
        },
        Logs = new[]
        {
            L("Ship1", -15, 25),
            L("Ship3", 5, 40),
        },
        Chests = new[] { C(61, -17, 21, Outfit.Id, "OxygenCapsule1", "WaterBottle1", "Alloy", "Alloy") },
    };
    internal static Log SecondOfSurvey => L("Ship2", 0, 0);
    /// <summary>What lies aboard, and in which of its rooms.</summary>
    internal static (Chest box, int room)[] InSurveyShip() => new[] { (C(62, 0, 0, "Iridium", "Iridium", "Osmium", "Osmium", "Uranim", "Seed1"), 1), (Safe(63, 0, 0, "RocketReactor", "Alloy", "Alloy", "Tree0Seed", "BlueprintT1"), 2) };

    const int Walls = 34;

    /// <summary>Walls to walk between in the shade, along the valley from the Day Station to the first engine. They stand across the sunlight, which comes from the west.</summary>
    static IEnumerable<Site> ShadeRoad()
    {
        var road = Array.Find(Valleys.Routes, r => r.Name == "Shade Road");
        double from = 45, to = road.Length - 45;
        for (int i = 1; i <= Walls; i++)
        {
            var (west, north) = road.At(from + (to - from) * i / (Walls + 1), out _, out _);
            var outpost = Valleys.Find("Western outpost");
            if (Math.Abs(west - outpost.west) < 40 && Math.Abs(north - outpost.north) < 40) continue;
            var site = new Site { Name = "Shade Road", West = west, North = north, Pieces = new[] { i % 7 == 3 ? Wall(0, 0, 5.6, 0, 38, 1.4) : i % 5 == 1 ? P("P_Wall_Normal_Simple_03", 0, 0, 90, 0.5, 0, 0.5) : Wall(0, 0, 5.8, 0, 2, 0.5) } };
            if (i == Walls / 2 + 3) site.Logs = new[] { L("Shade", -4, 0) };
            yield return site;
        }
    }

    /// <summary>A place beside a road, some metres along it.</summary>
    static Site Beside(string road, double metres, int side, string name, Piece[] pieces, Log? log, Chest chest)
    {
        var route = Array.Find(Valleys.Routes, r => r.Name == road);
        var (west, north) = route.At(metres, out double dw, out double dn);
        return new Site { Name = name, West = west - dn * side * (route.Half - 15), North = north + dw * side * (route.Half - 15), Pieces = pieces, Logs = log is Log left ? new[] { left } : new Log[0], Chests = new[] { chest } };
    }

    static Site Lookout(double west, double north, Chest chest, params Log[] logs) => new Site
    {
        Name = "Lookout", West = west, North = north, Logs = logs, Chests = new[] { chest },
        Pieces = new[] { P("ComAntenna", 4, 3, west, 1, 4, 0.3), P("Desktop1", -2, 3, 180), Wall(-5, -1, 2.6, 80, 4) },
    };

    /// <summary>What lies along the roads, and on the heights for those who climb.</summary>
    static readonly Site[] Wayside =
    {
        Beside("Day Road", 235, 1, "Lamp store", new[] { P("EnergyGenerator2", -4, 3, 70, 1, 14, 0.3), P("Desktop1", 3, 3, 10), Wall(0, 6, 3.6, 90, 5) },
            L("Lamps", 3, -1),
            C(71, -2, -2, "Silicon", "Silicon", "Magnesium", "Magnesium", "Titanium", "OxygenCapsule1")),
        Beside("Shade Road", 330, -1, "Water stop", new[] { Wall(0, 3, 4.6, 90), P("Desktop1", 2, -3, 200), P("VegetableGrower1", -4, 0, 30, 1, 5) },
            null,
            C(72, 4, 0, "WaterBottle1", "WaterBottle1", "ice", "ice", "Iridium", "OxygenCapsule1")),
        Beside("Night Road", 440, 1, "Rest stop", new[] { P("BedSimple", -3, 2, 20), P("Heater1", 2, 3), Wall(-5, 0, 3.2, 5, 6) },
            null,
            C(73, -1, -3, "Cobalt", "Cobalt", "Sulfur", "Sulfur", "Sulfur", "WaterBottle1")),
        Beside("Keeper's Path", 330, -1, "Leaning wall", new[] { Wall(0, 4, 5.4, 85, 18), Wall(-5, 2, 3.6, 60, 30), P("Heater1", 4, -1) },
            null,
            C(74, 4, 3, "Osmium", "Osmium", "Sulfur", "Sulfur", "OxygenCapsule1")),
        Beside("Frost Path", 150, 1, "Broken sledge", new[] { P("P_Grid_Plateform_02", 0, 0, 30, 0.6, 10, 0.1), P("EnergyGenerator2", 3, 3, 200, 1, 80, 0.4) },
            L("Sledge", -3, -2),
            C(75, 4, -3, "Zeolite", "Zeolite", "Alloy", "Cobalt", "Cobalt")),
        Beside("Rim Path", 480, 1, "Welders' camp", new[] { P("BedSimple", -3, 3, 0), P("BedSimple", -3, -1, 8), P("CraftStation1", 4, 3, 220), P("EnergyGenerator4", 5, -4, 0, 1, 30, 0.5) },
            null,
            C(76, 0, 5, "Alloy", "Alloy", "Titanium", "Titanium", "Iron", "Iron")),
        Beside("Long Valley", 560, 1, "Four beds", new[] { P("BedSimple", -3, 1, 90), P("BedSimple", -3, 3, 90), P("BedSimple", -3, 5, 90), P("BedSimple", -3, 7, 90), Wall(-5, 1.9, 2.7, 0, 8), Wall(-5, 6.1, 2.7, 0, 5) },
            L("Ship4", 2, 1),
            C(77, 3, 5, "WaterBottle1", "astrofood", "OxygenCapsule1", "Magnesium", "Magnesium")),
        Beside("Ash Path", 640, -1, "Bore nine", new[] { P("Drill3", 0, 4, 30, 1, 12, 0.6), P("Desktop1", 5, 0, 190) },
            L("Bore", 3, -4),
            C(78, -4, -2, "Iridium", "Iridium", "Uranim", "Explosive")),
        Beside("Burnt Path", 280, 1, "Last tent", new[] { Wall(0, 3, 3.6, 80, 24), P("BedSimple", 0, 0, 170) },
            L("Tent", 3, -2),
            C(79, -4, -2, "Iridium", "Sulfur", "Sulfur", "WaterBottle1", "Alloy")),
        Beside("Ice Path", 300, -1, "Cutters' hut", new[] { Wall(-3, 0, 3.6, 0, 3), Wall(0, 3, 3.6, 90, -4), P("Heater1", 1, 0) },
            null,
            C(80, 4, 3, "Zeolite", "ice", "ice", "Osmium", "Sulfur", "Sulfur")),
        Lookout(110, -234, C(81, 2, -3, "Silicon", "Aluminium", "Aluminium", "OxygenCapsule1", "BlueprintT1"),
            L("View1", 0, -2)),
        Lookout(180, 290, C(82, 2, -3, "Alloy", "Iridium", "Cobalt", "WaterBottle1")),
        Lookout(570, 90, C(83, 2, -3, "Iridium", "Iridium", "Sulfur", "OxygenCapsule1"),
            L("View2", 0, -2)),
        Lookout(790, 750, C(84, 2, -3, "Uranim", "Uranim", "Alloy", "Alloy", "WaterBottle1")),
        Lookout(-290, -580, C(85, 2, -3, "Osmium", "Cobalt", "Cobalt", "Seed1", "astrofood")),
        Lookout(-650, 110, C(86, 2, -3, "Osmium", "Osmium", "Zeolite", "Sulfur", "Sulfur"),
            L("View3", 0, -2)),
    };

    static List<Site> _sites, _basic;
    static readonly object Lock = new object(), Basics = new object();

    /// <summary>Everything with a place of its own, before anything is hidden around it.</summary>
    internal static List<(double west, double north, double level)> Early => Basic.ConvertAll(s => (s.West, s.North, s.Level));

    /// <summary>All sites, moved to level ground nearby. The first call takes a moment.</summary>
    public static List<Site> Sites
    {
        get
        {
            lock (Lock)
            {
                if (_sites != null) return _sites;
                var all = new List<Site>(Basic);
                all.AddRange(Hidden.Sites());
                return _sites = all;
            }
        }
    }

    static List<Site> Basic
    {
        get
        {
            lock (Basics)
            {
                if (_basic != null) return _basic;
                var all = new List<Site>(Plan);
                for (int i = 0; i < EngineAngles.Length; i++) all.Add(Engine(i));
                all.Add(SurveyShip); // last, so that the others stay where they are
                for (int i = 0; i < all.Count; i++) if (all[i].Level > 0) Settle(all[i]);
                all.AddRange(ShadeRoad());
                all.AddRange(Wayside);
                return _basic = all;
            }
        }
    }

    /// <summary>Puts a site where the valleys lead.</summary>
    static void Settle(Site site) { (site.West, site.North) = Valleys.Find(site.Name); }

    public static double Unevenness(double west, double north, double radius)
    {
        double low = double.MaxValue, high = double.MinValue;
        for (int ring = 0; ring <= 2; ring++)
            for (int a = 0; a < 8; a++)
            {
                double h = Height(west + radius * ring / 2 * Math.Cos(a * Math.PI / 4), north + radius * ring / 2 * Math.Sin(a * Math.PI / 4));
                low = Math.Min(low, h); high = Math.Max(high, h);
            }
        return high - low;
    }

    public static double Height(double west, double north) => Ground.Height(Ground.CentreX + north, Ground.CentreZ + west);

    /// <summary>Whether something stands there, so that no ore lies inside it.</summary>
    public static bool Taken(double x, double z)
    {
        double west = z - Ground.CentreZ, north = x - Ground.CentreX;
        foreach (var site in Sites)
        {
            double reach = site.Level > 0 ? site.Level + 3 : 7, dw = west - site.West, dn = north - site.North;
            if (dw * dw + dn * dn < reach * reach) return true;
        }
        return false;
    }
}
