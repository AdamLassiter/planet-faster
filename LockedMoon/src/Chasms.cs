using System;
using System.Collections.Generic;

namespace LockedMoon;

/// <summary>Three chasms, and the sleeper's limbs that lie in them until the moon is warm enough. Only maths, like <see cref="Ground"/>.
/// The chasms are in the ground from the start, so it never moves under a building.</summary>
public static class Chasms
{
    public class Chasm
    {
        public string Name;
        /// <summary>The middle, in metres west and north of the centre of the map, and whether it runs north to south.</summary>
        public double West, North;
        public bool NorthSouth;
        public double HalfLength, HalfWidth, Depth, Bend;
        /// <summary>The terraformation index at which the limb lets go.</summary>
        public double Release;
    }

    public static readonly Chasm[] All =
    {
        new Chasm { Name = "North Chasm", West = 0, North = 900, HalfLength = 300, HalfWidth = 46, Depth = 105, Bend = 30, Release = Stages.FirstStir },
        new Chasm { Name = "West Chasm", West = 950, North = -350, NorthSouth = true, HalfLength = 330, HalfWidth = 55, Depth = 110, Bend = -45, Release = Stages.Thaw },
        new Chasm { Name = "East Chasm", West = -1150, North = 520, NorthSouth = true, HalfLength = 290, HalfWidth = 75, Depth = 125, Bend = 20, Release = Stages.Eye },
    };

    /// <summary>Limbs that come up along the crater wall now and then, once the sleeper is awake and free. There is no chasm under them.</summary>
    public static readonly Chasm[] Wandering =
    {
        new Chasm { Name = "Free limb 1", West = 150, North = 1690, HalfLength = 230, HalfWidth = 24, Bend = 22 },
        new Chasm { Name = "Free limb 2", West = -1640, North = -420, NorthSouth = true, HalfLength = 210, HalfWidth = 24, Bend = -20 },
        new Chasm { Name = "Free limb 3", West = 1640, North = 300, NorthSouth = true, HalfLength = 200, HalfWidth = 24, Bend = 24 },
    };

    /// <summary>How far down a free limb is, in metres. It rises for a while about every five minutes.</summary>
    public static double Down(int number, double time)
    {
        double t = Math.Sin(2 * Math.PI * (time / 300 + number / 3.0));
        return 34 * (1 - Ground.Smooth((t - 0.1) / 0.7));
    }

    /// <summary>The ends slope down over this length so that players can walk in and out. The sides are cliffs.</summary>
    const double Ramp = 255, Cliff = 26;
    const double LowestFloor = 14;
    /// <summary>How far a limb reaches beyond the chasm on each side, how high it lies above the ground, and how deep its edges are sunk into it.</summary>
    public const double Over = 16, LimbHeight = 17, Sunk = 6;

    /// <summary>Distance along and across a chasm, following its bend.</summary>
    static void Local(Chasm c, double x, double z, out double along, out double across)
    {
        double w = z - Ground.CentreZ - c.West, n = x - Ground.CentreX - c.North;
        along = c.NorthSouth ? n : w;
        across = (c.NorthSouth ? w : n) - Offset(c, along);
    }

    static double Offset(Chasm c, double along) => c.Bend * Math.Sin(Math.PI * along / c.HalfLength);

    public static void Place(Chasm c, double along, double across, out double x, out double z)
    {
        across += Offset(c, along);
        x = Ground.CentreX + c.North + (c.NorthSouth ? along : across);
        z = Ground.CentreZ + c.West + (c.NorthSouth ? across : along);
    }

    /// <summary>From 0, outside, to 1, on the floor.</summary>
    public static double Openness(Chasm c, double x, double z)
    {
        Local(c, x, z, out double along, out double across);
        if (Math.Abs(along) >= c.HalfLength || Math.Abs(across) >= c.HalfWidth) return 0;
        double rough = 6 * Ground.Noise(x / 24, z / 24, 41) + 3 * Ground.Noise(x / 9, z / 9, 43) + 1.2 * Ground.Noise(x / 4, z / 4, 44);
        return Ground.Smooth((c.HalfLength - Math.Abs(along)) / Ramp) * Ground.Smooth((c.HalfWidth - Math.Max(0, Math.Abs(across) + rough * (1 - Math.Abs(across) / c.HalfWidth))) / Cliff);
    }

    /// <summary>The ground with its chasms, from what it would be without.</summary>
    public static double Carve(double x, double z, double surface)
    {
        foreach (var c in All)
        {
            double open = Openness(c, x, z);
            if (open <= 0) continue;
            surface -= open * Math.Min(c.Depth, Math.Max(0, surface - LowestFloor));
            if (c == All[0]) continue;
            Local(c, x, z, out double along, out double across);
            surface -= Pools.Dig(c == All[1] ? 1 : 2, along) * Ground.Smooth((c.HalfWidth - 20 - Math.Abs(across)) / 9 + (c == All[2] && along < 52 ? 1 : 0));
        }
        return surface;
    }

    /// <summary>Metres from a chasm, or 0 inside it.</summary>
    public static double Away(Chasm c, double x, double z)
    {
        Local(c, x, z, out double along, out double across);
        double a = Math.Max(0, Math.Abs(along) - c.HalfLength), b = Math.Max(0, Math.Abs(across) - c.HalfWidth);
        return Math.Sqrt(a * a + b * b);
    }

    public static bool Near(double x, double z, double margin)
    {
        foreach (var c in All)
        {
            Local(c, x, z, out double along, out double across);
            if (Math.Abs(along) < c.HalfLength + margin && Math.Abs(across) < c.HalfWidth + margin) return true;
        }
        return false;
    }

    /// <summary>The top of a limb at a place given along and across: a long back with ridges like a spine.</summary>
    public static void Limb(Chasm c, double along, double across, out double x, out double y, out double z)
    {
        Place(c, along, across, out x, out z);
        double round = Math.Max(0, 1 - Math.Pow(across / (c.HalfWidth + Over), 2)), end = Ground.Smooth((c.HalfLength + Over - Math.Abs(along)) / 90);
        double ridges = 1.3 * Math.Sin(along / 4.2) * Math.Sin(along / 4.2) + 1.1 * Ground.Noise(x / 9, z / 9, 42);
        y = Ground.Surface(x, z) - Sunk + (LimbHeight + Sunk + ridges) * Math.Sqrt(round) * (0.45 + 0.55 * end) * Math.Min(1, end * 3);
    }

    /// <summary>Pieces that lie on a chasm's floor, under the limb until it leaves.</summary>
    static readonly (int chasm, string group, int patches)[] Floor =
    {
        (0, OwnOre.Stillglass, 7), (0, "Obsidian", 5), (1, OwnOre.Stillglass, 4), (1, "Obsidian", 4), (1, "Uranim", 4),
        (2, OwnOre.Stillglass, 5), (2, "Osmium", 8), (2, "Obsidian", 3),
    };
    const int FloorId = 170000000, PerPatch = 6;

    /// <summary>The chasm that a piece from its floor belongs to.</summary>
    public static int OfFloor(int id) => Floor[(id - FloorId) / 1000].chasm;

    public static List<Deposits.Ore> OnTheFloor()
    {
        var all = new List<Deposits.Ore>();
        for (int kind = 0; kind < Floor.Length; kind++)
        {
            var (index, group, patches) = Floor[kind];
            var c = All[index];
            var random = new Random(8100 + kind);
            for (int patch = 0; patch < patches; patch++)
            {
                double along = (random.NextDouble() * 2 - 1) * (c.HalfLength - Ramp * 0.5), across = (random.NextDouble() * 2 - 1) * (c.HalfWidth - Cliff - 6);
                for (int i = 0; i < PerPatch; i++)
                {
                    double angle = random.NextDouble() * 2 * Math.PI, away = 1.5 + 3.5 * random.NextDouble();
                    Place(c, along + Math.Cos(angle) * away, across + Math.Sin(angle) * away, out double x, out double z);
                    if (index == 2) // not in the eye
                    {
                        Local(c, x, z, out double a, out double b);
                        double d = Math.Sqrt(a * a + b * b);
                        if (d < Eye.Widest + 2) Place(c, a < 0 ? a - Eye.Widest - 2 : a + Eye.Widest + 2, b, out x, out z);
                    }
                    if (index > 0) // nor in lava
                    {
                        Local(c, x, z, out double a, out double b);
                        Place(c, Pools.Beside(index, a), b, out x, out z);
                    }
                    all.Add(new Deposits.Ore { Id = FloorId + kind * 1000 + patch * PerPatch + i, Group = group, X = (float)x, Y = Ground.Height(x, z), Z = (float)z, Turn = (float)(random.NextDouble() * 360) });
                }
            }
        }
        return all;
    }
}

/// <summary>Ids of the mod's own ore. Written into saves. Never change them.</summary>
public static class OwnOre
{
    public const string Stillglass = "LockedMoonStillglass";
}
