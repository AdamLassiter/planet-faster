using System;

namespace LockedMoon;

/// <summary>Where water collects. Only facts and maths. A body of water is a level rectangle; the ground around it hides its edges.</summary>
public static class Waters
{
    public struct Water
    {
        public int Number;
        public string Name;
        /// <summary>The middle, in metres west and north of the centre, and half its size.</summary>
        public double West, North, HalfWest, HalfNorth;
        /// <summary>Height of the surface when it is empty and when it is full.</summary>
        public double Empty, Full;
        /// <summary>The terraformation index at which it begins to fill, and at which it is full.</summary>
        public double From, To;
        /// <summary>It only comes once the moon turns.</summary>
        public bool Sea;
    }

    /// <summary>Seconds a sea takes to fill for those who are there.</summary>
    public const double SeaSeconds = 600;

    /// <summary>The numbers are written into saves. Never change them.</summary>
    public static readonly Water[] All =
    {
        new Water { Number = 0, Name = "First Meltwater", West = -259, North = -202, HalfWest = 44, HalfNorth = 40, Empty = 165, Full = 171.5, From = Stages.Thaw, To = 6e8 },
        new Water { Number = 1, Name = "The Long Thaw", West = -580, North = 896, HalfWest = 264, HalfNorth = 158, Empty = 64, Full = 93, From = Stages.Thaw, To = Stages.Eye },
        new Water { Number = 2, Name = "Halfway Water", West = 369, North = -176, HalfWest = 158, HalfNorth = 193, Empty = 113, Full = 122, From = Stages.Rain, To = Stages.Eye },
        new Water { Number = 3, Name = "Sea of Ash", West = 475, North = -1037, HalfWest = 580, HalfNorth = 334, Empty = 66, Full = 99, Sea = true },
        new Water { Number = 4, Name = "Sea of Frost", West = -1178, North = -686, HalfWest = 299, HalfNorth = 475, Empty = 74, Full = 105, Sea = true },
        new Water { Number = 5, Name = "Frost Mere", West = -1037, North = 18, HalfWest = 123, HalfNorth = 123, Empty = 107, Full = 134, Sea = true },
    };

    public static string WetFlag(int number) => "LockedMoon_Wet_" + number;
    /// <summary>Somebody had built there, so it never fills.</summary>
    public static string DryFlag(int number) => "LockedMoon_Dry_" + number;

    public static bool Due(Water water, double index, bool turned) => water.Sea ? turned : index >= water.From;

    /// <summary>The height of a lake's surface.</summary>
    public static double Level(Water water, double index)
    {
        if (water.Sea) return water.Full;
        double t = Math.Max(0, Math.Min(1, (index - water.From) / (water.To - water.From)));
        return water.Empty + 1.5 + (water.Full - water.Empty - 1.5) * Math.Pow(t, 0.4);
    }

    public static bool Inside(Water water, double x, double z, double margin = 0) =>
        Math.Abs(z - Ground.CentreZ - water.West) < water.HalfWest + margin && Math.Abs(x - Ground.CentreX - water.North) < water.HalfNorth + margin;

    /// <summary>Whether the ground there ends up under water.</summary>
    public static bool Floods(double x, double y, double z)
    {
        foreach (var water in All) if (Inside(water, x, z) && y < water.Full + 0.5) return true;
        return false;
    }
}
