using System;
using System.Collections.Generic;

namespace LockedMoon;

/// <summary>Side gullies and caves in the cliffs beside the valleys. Both are trenches in the ground; a cave also has a roof (see <see cref="Shapes"/>).
/// Some are closed until the moon is warm enough. Only maths.</summary>
public static class Hollows
{
    /// <summary>What closes one: nothing, ice that melts, rocks that shift, or one of the sleeper's fingers.</summary>
    public enum Plug { None, Ice, Rocks, Flesh }

    public class Hollow
    {
        public int Number;
        public bool Cave;
        public Plug Closed;
        /// <summary>The terraformation index at which it opens.</summary>
        public double Opens;
        /// <summary>The middle of its floor, a point every <see cref="Spacing"/> metres, in metres west and north. The last ones are the chamber.</summary>
        public (double west, double north)[] Points;
        public double[] Floor, Half;
        /// <summary>The first and the last point under the roof.</summary>
        public int RoofFrom, RoofTo;
        /// <summary>The point where the plug sits.</summary>
        public int PlugAt => Math.Max(3, RoofFrom + 2);
        public int Last => Points.Length - 1;
        /// <summary>The middle of the chamber.</summary>
        public (double west, double north) Middle => Points[Last - 3];
        internal double LowWest = 1e9, HighWest = -1e9, LowNorth = 1e9, HighNorth = -1e9;
    }

    public const double Spacing = 4, Wall = 3.2;

    static readonly (bool cave, Plug plug, double opens)[] Kinds =
    {
        // Caves first. The later one opens, the better what lies in it.
        (true, Plug.None, 0), (true, Plug.None, 0), (true, Plug.Rocks, Stages.FirstStir), (true, Plug.Rocks, 2e7), (true, Plug.Ice, Stages.Thaw), (true, Plug.Ice, 6e8),
        (true, Plug.Rocks, Stages.Rain), (true, Plug.Ice, 1e10), (true, Plug.Flesh, Stages.Eye), (true, Plug.Flesh, 1.5e11), (true, Plug.Rocks, Stages.Breathable), (true, Plug.Flesh, Stages.Life),
        (false, Plug.None, 0), (false, Plug.None, 0), (false, Plug.Rocks, Stages.FirstStir), (false, Plug.None, 0), (false, Plug.Ice, Stages.Thaw), (false, Plug.None, 0), (false, Plug.Rocks, Stages.Thaw),
        (false, Plug.None, 0), (false, Plug.Ice, Stages.Rain), (false, Plug.None, 0), (false, Plug.Flesh, 6e9), (false, Plug.None, 0),
    };

    public static readonly List<Hollow> All = Dig();

    /// <summary>Looks for places along the valleys where the ground beside them is high for long enough. The same every time.</summary>
    static List<Hollow> Dig()
    {
        var all = new List<Hollow>();
        var random = new Random(4400);
        var used = new int[Valleys.Routes.Length];
        for (int number = 0; number < Kinds.Length; number++)
        {
            var (cave, plug, opens) = Kinds[number];
            for (int tries = 0; tries < 4000; tries++)
            {
                int road = random.Next(Valleys.Routes.Length);
                if (used[road] > 1 + tries / 700) continue;
                var route = Valleys.Routes[road];
                double metres = 60 + random.NextDouble() * (route.Length - 90);
                var (w, n) = route.At(metres, out double dw, out double dn);
                int side = random.Next(2) * 2 - 1;
                double heading = Math.Atan2(dw * side, -dn * side) + (random.NextDouble() - 0.5) * 0.9, bend = (random.NextDouble() - 0.5) * 0.09;
                // Ice in the cold, but not where the sun burns.
                if (plug == Plug.Ice && w > 150) continue;
                var hollow = Try(number, cave, w, n, heading, bend, random.Next(1000));
                if (hollow == null) continue;
                bool apart = true;
                foreach (var other in all)
                    foreach (var p in other.Points)
                        foreach (var q in hollow.Points) if ((p.west - q.west) * (p.west - q.west) + (p.north - q.north) * (p.north - q.north) < 60 * 60) apart = false;
                if (!apart) continue;
                hollow.Closed = plug; hollow.Opens = opens;
                all.Add(hollow);
                used[road]++;
                break;
            }
        }
        return all;
    }

    static Hollow Try(int number, bool cave, double w, double n, double heading, double bend, int seed)
    {
        // Along the floor of the valley until its edge, then inwards.
        double X() => Ground.CentreX + n;
        double Z() => Ground.CentreZ + w;
        for (int i = 0; Valleys.Away(X(), Z()) < -3; i++) { if (i > 90) return null; w += Math.Cos(heading); n += Math.Sin(heading); }
        const double chamber = 13;
        int steps = cave ? 21 + seed % 7 : 17 + seed % 9;
        var hollow = new Hollow { Number = number, Cave = cave, Points = new (double, double)[steps + 1], Floor = new double[steps + 1], Half = new double[steps + 1] };
        double start = Ground.Open(X(), Z());
        for (int i = 0; i <= steps; i++)
        {
            double away = Valleys.Away(X(), Z()), distance = Math.Sqrt(w * w + n * n);
            if (distance < 190 || distance > 1650 || Chasms.Near(X(), Z(), 40)) return null;
            if (i > 5 && away < 14) return null; // it has come out again
            foreach (var place in Valleys.Places) if ((place.west - w) * (place.west - w) + (place.north - n) * (place.north - n) < (place.level + 42) * (place.level + 42)) return null;
            foreach (var water in Waters.All) if (Waters.Inside(water, X(), Z(), 12)) return null;
            hollow.Points[i] = (w, n);
            hollow.Floor[i] = start + i * 0.16 + 0.35 * Ground.Noise(i * 0.7, seed, 101);
            double wide = Ground.Smooth((i - (steps - 7)) / 3.0) * Ground.Smooth((steps + 1.5 - i) / 3.0);
            hollow.Half[i] = (cave ? 4 : 5) + 1.3 * Ground.Noise(i * 0.45, seed, 102) + (chamber - 5) * wide;
            double high = Ground.Surface(X(), Z()) - hollow.Floor[i];
            if (cave && high > Ceiling(hollow, i) + 3) { if (hollow.RoofFrom == 0) hollow.RoofFrom = i; hollow.RoofTo = i; }
            else if (cave && hollow.RoofFrom > 0) return null; // open to the sky further in
            if (!cave && i > steps / 2 && high < 14) return null;
            heading += bend + 0.16 * Ground.Noise(i * 0.4, seed, 103);
            w += Spacing * Math.Cos(heading); n += Spacing * Math.Sin(heading);
        }
        if (cave && (hollow.RoofFrom == 0 || hollow.RoofFrom > 9)) return null;
        foreach (var (pw, pn) in hollow.Points)
        {
            hollow.LowWest = Math.Min(hollow.LowWest, pw - 20); hollow.HighWest = Math.Max(hollow.HighWest, pw + 20);
            hollow.LowNorth = Math.Min(hollow.LowNorth, pn - 20); hollow.HighNorth = Math.Max(hollow.HighNorth, pn + 20);
        }
        return hollow;
    }

    /// <summary>Metres from the floor to the highest part of the roof.</summary>
    public static double Ceiling(Hollow hollow, int point) => 4.6 + 0.55 * (hollow.Half[point] - 3) + 0.5 * Ground.Noise(point * 0.9, hollow.Number, 104);

    /// <summary>The height of the ceiling at a place, also inside the walls.</summary>
    public static double CeilingAt(Hollow h, double west, double north)
    {
        if (!Nearest(h, west, north, out double beyond, out double floor)) floor = h.Floor[h.Last];
        int near = h.Last;
        double least = 1e9;
        for (int i = 0; i <= h.Last; i++) { double w = west - h.Points[i].west, n = north - h.Points[i].north; if (w * w + n * n < least) { least = w * w + n * n; near = i; } }
        return floor + Ceiling(h, near) * (0.55 + 0.45 * Ground.Smooth(-beyond / (0.7 * h.Half[near])));
    }

    /// <summary>How far a place is from the nearest point's middle line, and the floor there.</summary>
    internal static bool Nearest(Hollow h, double west, double north, out double beyond, out double floor)
    {
        beyond = 1e9; floor = 0;
        if (west < h.LowWest || west > h.HighWest || north < h.LowNorth || north > h.HighNorth) return false;
        for (int i = 1; i < h.Points.Length; i++)
        {
            var (aw, an) = h.Points[i - 1]; var (bw, bn) = h.Points[i];
            double dw = bw - aw, dn = bn - an, t = Math.Max(0, Math.Min(1, ((west - aw) * dw + (north - an) * dn) / (dw * dw + dn * dn)));
            double w = west - aw - t * dw, n = north - an - t * dn, d = Math.Sqrt(w * w + n * n) - h.Half[i - 1] - t * (h.Half[i] - h.Half[i - 1]);
            if (d < beyond) { beyond = d; floor = h.Floor[i - 1] + t * (h.Floor[i] - h.Floor[i - 1]); }
        }
        return beyond < Wall + 14;
    }

    /// <summary>The ground with its hollows.</summary>
    public static double Carve(double x, double z, double height)
    {
        double west = z - Ground.CentreZ, north = x - Ground.CentreX;
        foreach (var h in All)
        {
            if (!Nearest(h, west, north, out double beyond, out double floor)) continue;
            if (height <= floor) continue;
            // Gullies have rough walls that lean back; under a roof they are steep and hidden.
            double rough = h.Cave ? 0.5 * Ground.Noise(x / 5, z / 5, 105) : 2.2 * Ground.Noise(x / 9, z / 9, 105) + 0.8 * Ground.Noise(x / 3.5, z / 3.5, 106), wall = h.Cave ? Wall : Wall + 7;
            double up = Ground.Smooth((beyond + Math.Min(0, rough)) / wall);
            height = Math.Min(height, floor + (height - floor) * up + 0.25 * Ground.Noise(x / 4, z / 4, 107) * (1 - up));
        }
        return height;
    }

    /// <summary>Whether what closes a hollow lies there.</summary>
    public static bool InPlug(double west, double north)
    {
        foreach (var h in All) if (h.Closed != Plug.None) { double w = west - h.Points[h.PlugAt].west, n = north - h.Points[h.PlugAt].north; if (w * w + n * n < 81) return true; }
        return false;
    }

    /// <summary>Something that glows a little grows on the walls of caves: at a point of the cave, on one side.</summary>
    public static IEnumerable<(double west, double north, double up)> Growths()
    {
        foreach (var h in All)
            if (h.Cave)
                for (int i = h.RoofFrom + 4, side = 1; i < h.Last - 1; i += 5, side = -side)
                {
                    var (aw, an) = h.Points[i]; var (bw, bn) = h.Points[i + 1];
                    double d = side * (h.Half[i] - 0.3) / Spacing;
                    yield return (aw - (bn - an) * d, an + (bw - aw) * d, h.Floor[i] + 0.9 + 0.8 * Ground.Random(i, h.Number, 172));
                }
    }

    /// <summary>Whether a place is in a hollow or on a cave's roof.</summary>
    public static bool Near(double x, double z, double margin)
    {
        foreach (var h in All) if (Nearest(h, z - Ground.CentreZ, x - Ground.CentreX, out double beyond, out _) && beyond < margin) return true;
        return false;
    }
}
