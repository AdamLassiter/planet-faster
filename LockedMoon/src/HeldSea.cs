using System;
using System.Collections.Generic;
using static LockedMoon.Later;

namespace LockedMoon;

/// <summary>The ice of the Held Sea: solid from its waves down to the ground, with two rough tunnels cut into it that meet in front of the ship's door. Only maths.</summary>
public static class HeldSea
{
    /// <summary>The middle of the floor, half the width, and the height. Up is the ground's own height there, or higher where a floor of ice is given.</summary>
    public struct Bend { public double West, North, Up, Half, High; }

    static Bend B(double west, double north, double half, double high, double over = 0) => new Bend { West = west, North = north, Up = Later.Up(west, north) + over, Half = half, High = high };

    /// <summary>Down from the harbour past the freight to the ship's door, on from there and out at the far shore, and a gallery to the hull in the south.</summary>
    public static readonly Bend[][] Ways =
    {
        new[] { B(-1030, -497, 7, 9), B(-1046, -497, 5.5, 8.5), B(-1062, -493, 4.6, 7), B(-1079, -487, 4.4, 6.5), B(-1094, -474, 5, 7), B(-1103, -456, 8, 9), B(-1110, -436, 6, 8), B(-1121, -428, 12, 11), B(-1125, -441, 9, 9) },
        new[] { B(-1121, -428, 9, 10), B(-1144, -414, 4.6, 6.5), B(-1160, -408, 5, 7), B(-1177, -404, 11, 14), B(-1193, -412, 5, 7), B(-1208, -424, 4.4, 6.5), B(-1222, -436, 5, 7.5), B(-1240, -448, 7, 9) },
        new[] { B(-1094, -474, 4.4, 6.5), B(-1094, -494, 3.8, 5.5), B(-1103, -510, 5, 7), B(-1112, -522, 12, 9) },
    };

    public const double Low = -1262, High = -1014, South = -556, North = -376;

    static double Length(Bend a, Bend b) => Math.Sqrt((a.West - b.West) * (a.West - b.West) + (a.North - b.North) * (a.North - b.North));

    /// <summary>A place some metres along a way, and the direction there.</summary>
    public static Bend At(Bend[] way, double metres, out double dw, out double dn)
    {
        for (int i = 1; ; i++)
        {
            var a = way[i - 1]; var b = way[i];
            double l = Length(a, b);
            if (metres > l && i < way.Length - 1) { metres -= l; continue; }
            double t = Math.Max(0, Math.Min(1, metres / l));
            dw = (b.West - a.West) / l; dn = (b.North - a.North) / l;
            double Mix(double p, double q) => p + (q - p) * t;
            return new Bend { West = Mix(a.West, b.West), North = Mix(a.North, b.North), Up = Mix(a.Up, b.Up), Half = Mix(a.Half, b.Half), High = Mix(a.High, b.High) };
        }
    }
    public static double Length(Bend[] way) { double l = 0; for (int i = 1; i < way.Length; i++) l += Length(way[i - 1], way[i]); return l; }

    static double Blend(double a, double b, double k) { double h = Math.Max(0, k - Math.Abs(a - b)) / k; return Math.Min(a, b) - h * h * k / 4; }

    /// <summary>Metres from a place on the map to the side of the nearest tunnel.</summary>
    public static double Beside(double west, double north)
    {
        double least = 1e3;
        foreach (var way in Ways)
            for (int i = 1; i < way.Length; i++)
            {
                var a = way[i - 1]; var b = way[i];
                double dw = b.West - a.West, dn = b.North - a.North, t = Math.Max(0, Math.Min(1, ((west - a.West) * dw + (north - a.North) * dn) / (dw * dw + dn * dn))), x = west - a.West - t * dw, y = north - a.North - t * dn;
                least = Math.Min(least, Math.Sqrt(x * x + y * y) - a.Half - t * (b.Half - a.Half));
            }
        return least;
    }

    /// <summary>Metres to the wall of the tunnels, negative inside. They have no floor of their own: they go down to the ground.</summary>
    public static double Air(double west, double north, double up) => Air(west, north, up, Later.Up(west, north));
    static double Air(double west, double north, double up, double ground)
    {
        double air = 1e3;
        foreach (var way in Ways)
            for (int i = 1; i < way.Length; i++)
            {
                var a = way[i - 1]; var b = way[i];
                double most = Math.Max(a.Half, b.Half) + 5;
                if (west < Math.Min(a.West, b.West) - most || west > Math.Max(a.West, b.West) + most || north < Math.Min(a.North, b.North) - most || north > Math.Max(a.North, b.North) + most) continue;
                double dw = b.West - a.West, dn = b.North - a.North, t = Math.Max(0, Math.Min(1, ((west - a.West) * dw + (north - a.North) * dn) / (dw * dw + dn * dn)));
                double half = a.Half + t * (b.Half - a.Half), high = a.High + t * (b.High - a.High), x = west - a.West - t * dw, y = north - a.North - t * dn;
                // The floor is the ground, which isn't as even as the line between two bends.
                double floor = Math.Max(a.Up + t * (b.Up - a.Up), ground), spring = Math.Max(1.8, high - half), over = half / (high - spring) * Math.Max(0, up - floor - spring);
                double d = Math.Sqrt(x * x + y * y + over * over) - half;
                air = air > 900 ? d : Blend(air, d, 2.5);
            }
        if (Math.Abs(air) > 4) return air;
        // Cut with saws and melted open again: broad hollows, with ridges between them.
        return air + 0.85 * Mine.Noise(west / 4.2, up / 3.1, north / 4.2, 461) + 0.55 * (0.5 - Math.Abs(Mine.Noise(west / 2.4, up / 1.7, north / 2.4, 462))) + 0.16 * Mine.Noise(west / 0.9, up / 0.8, north / 0.9, 463);
    }

    /// <summary>Whether a place is in the hull of the ship, where no ice is seen. It lies with its nose in the tunnel.</summary>
    public static bool Aboard(double west, double north)
    {
        double a = 70 * Math.PI / 180, dw = west + 1123.5, dn = north + 438.5, aft = -dw * Math.Cos(a) - dn * Math.Sin(a), side = Math.Abs(dw * Math.Sin(a) - dn * Math.Cos(a));
        return aft > 0.5 && aft < 60 && side < 6.4 + Math.Min(6, aft * 0.35);
    }

    const double Cell = 0.8;
    /// <summary>So far from the edge of a tunnel's mouth its mesh goes on over the top of the sea, and so far the sea's own mesh comes to it.</summary>
    const double Lip = 3.4, Meet = 1.9;

    /// <summary>Whether the sea's own mesh leaves a place to the mesh of the tunnels.</summary>
    public static bool Open(double west, double north, double top) => Air(west, north, top) < Meet;

    /// <summary>The walls of the tunnels and the sea around their mouths, cut in some pieces from east to west. "Top" is the height of the sea.</summary>
    public static List<Shapes.Shape> Walls(Func<double, double, double> top)
    {
        int a = (int)((High - Low) / Cell), b = (int)((North - South) / Cell);
        double foot = 1e9, roof = -1e9;
        foreach (var way in Ways) foreach (var bend in way) { foot = Math.Min(foot, bend.Up - 2); roof = Math.Max(roof, bend.Up + bend.High + 3); }
        roof = Math.Min(roof, Regions.SeaUp + 7);
        int c = (int)((roof - foot) / Cell) + 1;
        // Columns that are near a tunnel. The rest of the ice has no inside.
        var air = new double[(a + 1) * (b + 1)][]; var edge = new double[(a + 1) * (b + 1)][];
        for (int i = 0; i <= a; i++)
            for (int j = 0; j <= b; j++)
            {
                double w = Low + i * Cell, n = South + j * Cell;
                if (Beside(w, n) > Lip + 2) continue;
                var one = air[i * (b + 1) + j] = new double[c + 1]; var near = edge[i * (b + 1) + j] = new double[c + 1];
                double sea = top(w, n), ground = Later.Up(w, n);
                for (int k = 0; k <= c; k++)
                {
                    double u = foot + k * Cell, d = near[k] = Air(w, n, u, ground);
                    one[k] = Math.Min(d, sea - u);
                    if (u < ground - 1.6) near[k] = 1e3; // nobody sees it there
                }
            }
        const int parts = 6;
        var points = new List<float>[parts]; var triangles = new List<int>[parts]; var index = new Dictionary<long, int>[parts];
        for (int p = 0; p < parts; p++) { points[p] = new List<float>(); triangles[p] = new List<int>(); index[p] = new Dictionary<long, int>(); }
        double[] Column(int i, int j) => i < 0 || j < 0 || i > a || j > b ? null : air[i * (b + 1) + j];
        // One point in each cell that the ice's face passes through.
        int Point(int part, int i, int j, int k)
        {
            long key = ((long)i * (b + 1) + j) * (c + 1) + k;
            if (index[part].TryGetValue(key, out int known)) return known;
            var q = new[] { Column(i, j), Column(i + 1, j), Column(i, j + 1), Column(i + 1, j + 1) };
            if (k < 0 || k >= c || Array.IndexOf(q, null) >= 0) return -1;
            double x = 0, y = 0, z = 0; int cuts = 0;
            for (int v = 0; v < 8; v++)
                for (int axis = 0; axis < 3; axis++)
                {
                    if ((v >> axis & 1) == 1) continue;
                    int o = v | 1 << axis;
                    double e = q[v & 3][k + (v >> 2)], f = q[o & 3][k + (o >> 2)];
                    if (e < 0 == f < 0) continue;
                    double t = e / (e - f);
                    x += (v & 1) + (axis == 0 ? t : 0); y += (v >> 1 & 1) + (axis == 1 ? t : 0); z += (v >> 2) + (axis == 2 ? t : 0); cuts++;
                }
            if (cuts == 0) return -1;
            var to = points[part];
            to.Add((float)(Ground.CentreX + South + (j + y / cuts) * Cell)); to.Add((float)(foot + (k + z / cuts) * Cell)); to.Add((float)(Ground.CentreZ + Low + (i + x / cuts) * Cell));
            return index[part][key] = to.Count / 3 - 1;
        }
        for (int i = 0; i <= a; i++) for (int j = 0; j <= b; j++)
        {
            var here = Column(i, j);
            if (here == null) continue;
            int part = Math.Min(parts - 1, i * parts / (a + 1));
            for (int k = 0; k <= c; k++)
            {
                if (edge[i * (b + 1) + j][k] > Lip) continue;
                for (int axis = 0; axis < 3; axis++)
                {
                    var there = axis == 0 ? Column(i + 1, j) : axis == 1 ? Column(i, j + 1) : here;
                    int l = axis == 2 ? k + 1 : k;
                    if (there == null || l > c || here[k] < 0 == there[l] < 0) continue;
                    // Around the edge between the two, in an order that turns the same way for each axis.
                    int P(int u, int v) => axis == 0 ? Point(part, i, j - u, k - v) : axis == 1 ? Point(part, i - v, j, k - u) : Point(part, i - u, j - v, k);
                    int p = P(0, 0), q = P(1, 0), r = P(1, 1), o = P(0, 1);
                    if (p < 0 || q < 0 || r < 0 || o < 0 || Aboard(Low + i * Cell, South + j * Cell)) continue;
                    triangles[part].AddRange(here[k] < 0 ? new[] { p, r, q, p, o, r } : new[] { p, q, r, p, r, o });
                }
            }
        }
        var all = new List<Shapes.Shape>();
        for (int p = 0; p < parts; p++) if (triangles[p].Count > 0) all.Add(new Shapes.Shape { Points = points[p].ToArray(), Triangles = triangles[p].ToArray() });
        return all;
    }
}
