using System;

namespace LockedMoon;

/// <summary>Ships that came down on the moon. Each left a furrow, and somebody lived beside it for a while. Only facts and maths.</summary>
public static class Wrecks
{
    public class Wreck
    {
        public int Number;
        public string Name;
        public double West, North;
        /// <summary>Where the nose points, in degrees: 0 is west, 90 is north.</summary>
        public double Heading;
        public double Length, Radius;
        /// <summary>The height of the ground under it.</summary>
        internal double Level;
        /// <summary>One of the game's ships, its size, how deep it lies, and how far its nose points down.</summary>
        public string Model;
        public double Size, Sink, Dive;
        /// <summary>Which of the ships with rooms it is, or 0. Those are in Ships.cs.</summary>
        public int Rooms;
    }

    /// <summary>The ground was searched for these spots once: level, within reach, and away from the roads.</summary>
    public static readonly Wreck[] All = Land(
        new Wreck { Number = 0, Name = "Parcel ship", West = -164, North = 413, Heading = 200, Length = 38, Radius = 4.2, Model = "P_Spaceship_Akorn_Mark_2", Size = 1, Sink = 1.6, Dive = 7 },
        new Wreck { Number = 1, Name = "Glass hauler", West = 623, North = 1136, Heading = 285, Length = 46, Radius = 4.8, Rooms = 1 },
        new Wreck { Number = 2, Name = "Grey ship", West = -542, North = -88, Heading = 120, Length = 34, Radius = 4, Rooms = 2 },
        new Wreck { Number = 3, Name = "Ice tender", West = -1019, North = -854, Heading = 35, Length = 42, Radius = 4.6, Rooms = 2 },
        new Wreck { Number = 4, Name = "Ship without a name", West = 1275, North = -293, Heading = 80, Length = 40, Radius = 4.4, Rooms = 1 });

    /// <summary>How far the furrow reaches behind the ship, in metres from its middle.</summary>
    const double Furrow = 135;

    static Wreck[] Land(params Wreck[] all)
    {
        foreach (var w in all) w.Level = Chasms.Carve(Ground.CentreX + w.North, Ground.CentreZ + w.West, Ground.Surface(Ground.CentreX + w.North, Ground.CentreZ + w.West));
        return all;
    }

    static void Local(Wreck s, double west, double north, out double along, out double across)
    {
        double a = s.Heading * Math.PI / 180, w = west - s.West, n = north - s.North;
        along = w * Math.Cos(a) + n * Math.Sin(a);
        across = -w * Math.Sin(a) + n * Math.Cos(a);
    }

    /// <summary>A place in metres along the ship and to its right, in metres west and north.</summary>
    public static (double west, double north) Place(Wreck s, double along, double across)
    {
        double a = s.Heading * Math.PI / 180;
        return (s.West + along * Math.Cos(a) - across * Math.Sin(a), s.North + along * Math.Sin(a) + across * Math.Cos(a));
    }

    /// <summary>The ground that a ship pressed level, and the furrow behind it.</summary>
    public static double Press(double x, double z, double height)
    {
        double west = z - Ground.CentreZ, north = x - Ground.CentreX;
        foreach (var s in All)
        {
            if (Math.Abs(west - s.West) > Furrow + 20 || Math.Abs(north - s.North) > Furrow + 20) continue;
            Local(s, west, north, out double along, out double across);
            double rough = 1.6 * Ground.Noise(x / 7, z / 7, 121), pad = Math.Max(Math.Abs(along) - s.Length / 2 - 4, Math.Abs(across) - s.Radius - 6);
            // It shoved earth up in front of its nose and to both sides.
            double behind = Ground.Smooth((-along - s.Length / 2 + 8) / 14) * Ground.Smooth((along + Furrow) / 60), side = Math.Abs(across + 0.02 * along * Math.Sin(along / 30)) + rough;
            height += behind * (-3.4 * (1 - Ground.Smooth((side - 3) / 6)) + 1.9 * Ground.Smooth((side - 6) / 4) * (1 - Ground.Smooth((side - 11) / 8)));
            height += (s.Level - height) * (1 - Ground.Smooth(pad / 14));
            double nose = along - s.Length / 2;
            height += 2.6 * Ground.Smooth((nose - 2 + rough) / 4) * (1 - Ground.Smooth((nose - 8) / 9)) * (1 - Ground.Smooth((Math.Abs(across) - 4) / 8));
        }
        return height;
    }

    /// <summary>Whether a place is on a ship or in its way.</summary>
    public static bool Near(double west, double north, double margin)
    {
        foreach (var s in All)
        {
            Local(s, west, north, out double along, out double across);
            if (Math.Abs(along) < s.Length / 2 + 12 + margin && Math.Abs(across) < s.Radius + 9 + margin) return true;
        }
        return false;
    }

    /// <summary>The colours of old plates, 512 pixels square. Repeats without a seam.</summary>
    public static byte[] Plates()
    {
        const int n = 512;
        var pixels = new byte[n * n * 4];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                double u = x / (double)n, v = y / (double)n;
                int row = y / 128, column = (x + row % 2 * 64) % n / 128, px = (x + row % 2 * 64) % 128, py = y % 128;
                double shade = 0.42 + 0.1 * (Ground.Random(column, row, 130) - 0.5);
                double rust = Ground.Smooth((Ground.Repeating(u, v, 6, 131) + 0.5 * Ground.Repeating(u, v, 23, 132) - 0.25) / 0.4), soot = Ground.Smooth((Ground.Repeating(u, v, 4, 133) + 0.4 * Ground.Repeating(u, v, 17, 134) - 0.2) / 0.6);
                double scratches = 0.06 * Ground.Repeating(u, v * 0.0 + v, 64, 135);
                bool seam = px < 2 || py < 2, rivet = (px - 8) * (px - 8) % 1024 + (py - 8) * (py - 8) < 7 || (px - 8) * (px - 8) + (py - 8) * (py - 8) % 1024 < 7;
                double r = shade + scratches, g = shade + scratches, b = shade * 1.03 + scratches;
                if (row == 1 && py > 40 && py < 62) { r = 0.55; g = 0.24; b = 0.08; }
                r += (0.33 - r) * rust * 0.8; g += (0.17 - g) * rust * 0.8; b += (0.09 - b) * rust * 0.8;
                double dark = (1 - 0.65 * soot) * (seam ? 0.35 : rivet ? 1.35 : 1);
                int at = (y * n + x) * 4;
                pixels[at] = Flesh.Byte(r * dark); pixels[at + 1] = Flesh.Byte(g * dark); pixels[at + 2] = Flesh.Byte(b * dark); pixels[at + 3] = 255;
            }
        return pixels;
    }
}
