using System;
using System.Collections.Generic;

namespace LockedMoon;

/// <summary>The valleys that lead from place to place. Outside them the ground rises to plateaus in two steps, so that the land shows the way.
/// Only maths, like <see cref="Ground"/>.</summary>
public static class Valleys
{
    /// <summary>Where the places are, in metres west and north, with the radius that stays level. The ground was searched for these spots once.</summary>
    public static readonly (string name, double west, double north, double level)[] Places =
    {
        ("Landing", 0, 0, 115), ("Halfway House", 10, -280, 16), ("Day Station", 380, 260, 18), ("Launch frame", 400, 320, 13), ("Night Station", -800, -310, 16), ("Keeper's hut", -970, 560, 12),
        ("Engine 1", 1255.7, 705, 20), ("Engine 2", 20, 1520, 20), ("Engine 3", -1090.8, 892, 20), ("Engine 4", -1275.7, -655, 20), ("Engine 5", -30, -1370, 20), ("Engine 6", 1335.7, -655, 20),
        ("Survey ship", -110, -1350, 24),
        // Outposts that existed before there were valleys.
        ("Eastern outpost", -1090, 214, 45), ("Western outpost", 876, 294, 45),
    };

    public static (double west, double north) Find(string name) { var p = Array.Find(Places, x => x.name == name); return p.name != null ? (p.west, p.north) : throw new InvalidOperationException(name); }

    public class Route
    {
        public string Name;
        /// <summary>Half the width of its floor.</summary>
        public double Half;
        /// <summary>Whose lamps stand along it: 0 none, 1 everybody's, 2 the day crew's, 3 the night crew's.</summary>
        public int Lamps;
        public (double west, double north)[] Points;
        public double Length { get { double l = 0; for (int i = 1; i < Points.Length; i++) l += Distance(Points[i - 1], Points[i]); return l; } }

        /// <summary>A point some metres along it, and the direction there.</summary>
        public (double west, double north) At(double metres, out double dw, out double dn)
        {
            for (int i = 1; ; i++)
            {
                double l = Distance(Points[i - 1], Points[i]);
                if (metres > l && i < Points.Length - 1) { metres -= l; continue; }
                dw = (Points[i].west - Points[i - 1].west) / l; dn = (Points[i].north - Points[i - 1].north) / l;
                return (Points[i - 1].west + dw * metres, Points[i - 1].north + dn * metres);
            }
        }
    }

    static double Distance((double west, double north) a, (double west, double north) b) => Math.Sqrt((a.west - b.west) * (a.west - b.west) + (a.north - b.north) * (a.north - b.north));

    static Route R(string name, double half, int lamps, params (double, double)[] points) => new Route { Name = name, Half = half, Lamps = lamps, Points = Wind(points) };

    /// <summary>Makes a valley wind between its corners, which stay where they are.</summary>
    static (double west, double north)[] Wind((double west, double north)[] corners)
    {
        var all = new List<(double, double)> { corners[0] };
        for (int c = 1; c < corners.Length; c++)
        {
            var a = corners[c - 1]; var b = corners[c];
            double length = Distance(a, b), dw = (b.west - a.west) / length, dn = (b.north - a.north) / length;
            int parts = Math.Max(1, (int)(length / 22));
            for (int i = 1; i < parts; i++)
            {
                double t = (double)i / parts, w = a.west + (b.west - a.west) * t, n = a.north + (b.north - a.north) * t, most = Math.Min(30, length * 0.13) * Math.Sqrt(Math.Sin(Math.PI * t));
                double off = most * Math.Max(-1, Math.Min(1, 1.5 * Ground.Noise(w / 95, n / 95, 61) + 0.5 * Ground.Noise(w / 38, n / 38, 62)));
                all.Add((w - dn * off, n + dw * off));
            }
            all.Add(b);
        }
        return all.ToArray();
    }

    /// <summary>A valley is narrower in some places than in others.</summary>
    static double Width(double west, double north) => 0.9 + 0.38 * Ground.Noise(west / 130, north / 130, 63);

    public static readonly Route[] Routes =
    {
        R("South Road", 40, 1, (0, 0), (52, -140), (10, -280)),
        R("Day Road", 42, 2, (0, 0), (130, 30), (215, 165), (380, 260), (400, 320)),
        R("North Road", 36, 1, (0, 0), (-70, 170), (45, 390), (-45, 600), (60, 800)),
        R("Shade Road", 34, 2, (380, 260), (545, 400), (735, 395), (876, 294), (1010, 420), (1080, 600), (1255.7, 705)),
        R("Night Road", 38, 3, (10, -280), (-170, -375), (-345, -255), (-560, -385), (-800, -310)),
        R("Keeper's Path", 32, 3, (-800, -310), (-745, -90), (-900, 90), (-1090, 214), (-960, 380), (-970, 560)),
        R("Frost Path", 30, 3, (-970, 560), (-900, 720), (-1090.8, 892)),
        R("Rim Path", 30, 2, (-45, 600), (-240, 720), (-275, 900), (-240, 1130), (-90, 1290), (20, 1520)),
        R("Long Valley", 38, 1, (10, -280), (125, -520), (-60, -740), (70, -1010), (-60, -1210), (-30, -1370)),
        R("Burnt Path", 30, 2, (735, 395), (720, 200), (830, 40), (940, -30)),
        R("Ash Path", 32, 2, (125, -520), (400, -430), (640, -560), (930, -700), (1150, -760), (1335.7, -655)),
        R("Ice Path", 30, 3, (-800, -310), (-960, -470), (-1090, -640), (-1275.7, -655)),
    };

    /// <summary>The way along the valleys from one of their points to another: the next point on it, and how long it is.</summary>
    public static (double west, double north) Way((double, double) from, (double west, double north) to, out double metres)
    {
        // Lengths spread out from the target until nothing gets shorter.
        var far = new Dictionary<(double, double), double> { [to] = 0 };
        for (bool shorter = true; shorter;)
        {
            shorter = false;
            foreach (var route in Routes)
                for (int i = 1; i < route.Points.Length; i++) shorter |= Try(route.Points[i - 1], route.Points[i]) | Try(route.Points[i], route.Points[i - 1]);
        }
        if (!far.TryGetValue(from, out metres)) throw new InvalidOperationException($"no way from {from} to {to}");
        foreach (var route in Routes)
            for (int i = 1; i < route.Points.Length; i++)
                foreach (var (a, b) in new[] { (route.Points[i - 1], route.Points[i]), (route.Points[i], route.Points[i - 1]) })
                    if (a == from && Math.Abs(far[b] + Distance(a, b) - metres) < 0.001) return b;
        return to;

        bool Try((double, double) a, (double, double) b)
        {
            if (!far.TryGetValue(b, out double rest)) return false;
            double all = rest + Distance(a, b);
            if (far.TryGetValue(a, out double before) && before <= all + 1e-6) return false;
            far[a] = all;
            return true;
        }
    }

    const int Cells = 1126;
    internal const float Step = Ground.Size / (Cells - 1);
    static readonly float[] Field = Measure();

    /// <summary>Further than this from everything it makes no difference how far.</summary>
    const double Far = 330;

    /// <summary>For each spot of a grid, the metres to the edge of the nearest valley floor. Negative inside.</summary>
    static float[] Measure()
    {
        var field = new float[Cells * Cells];
        for (int i = 0; i < field.Length; i++) field[i] = (float)Far;
        // On one thread: others would wait for this class to be ready, and this one for them.
        foreach (var route in Routes)
            for (int k = 1; k < route.Points.Length; k++)
            {
                var (aw, an) = route.Points[k - 1]; var (bw, bn) = route.Points[k];
                double dw = bw - aw, dn = bn - an, ha = route.Half * Width(aw, an), hb = route.Half * Width(bw, bn), reach = Far + 60, square = dw * dw + dn * dn;
                Cover(Math.Min(aw, bw) - reach, Math.Max(aw, bw) + reach, Math.Min(an, bn) - reach, Math.Max(an, bn) + reach, (west, north) =>
                {
                    double t = Math.Max(0, Math.Min(1, ((west - aw) * dw + (north - an) * dn) / square)), w = west - aw - t * dw, n = north - an - t * dn;
                    return Math.Sqrt(w * w + n * n) - ha - t * (hb - ha);
                });
            }
        Cover(-9999, 9999, -9999, 9999, Exactly);
        return field;

        void Cover(double w0, double w1, double n0, double n1, Func<double, double, double> away)
        {
            int j0 = Math.Max(0, (int)((Ground.CentreZ + w0 - Ground.MinZ) / Step)), j1 = Math.Min(Cells - 1, (int)((Ground.CentreZ + w1 - Ground.MinZ) / Step) + 1);
            int i0 = Math.Max(0, (int)((Ground.CentreX + n0 - Ground.MinX) / Step)), i1 = Math.Min(Cells - 1, (int)((Ground.CentreX + n1 - Ground.MinX) / Step) + 1);
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    float d = (float)away(Ground.MinZ + j * Step - Ground.CentreZ, Ground.MinX + i * Step - Ground.CentreX);
                    if (d < field[j * Cells + i]) field[j * Cells + i] = d;
                }
        }
    }

    static double Exactly(double west, double north)
    {
        double least = Far;
        foreach (var place in Places) least = Math.Min(least, Distance((west, north), (place.west, place.north)) - place.level - 22);
        return Math.Min(least, Lakes(west, north));
    }

    /// <summary>Metres to the low ground around chasms, lakes and seas.</summary>
    internal static double Lakes(double west, double north)
    {
        double least = Far;
        double wide = 45 * Math.Max(0, Ground.Noise((Ground.CentreX + north) / 150, (Ground.CentreZ + west) / 150, 79) + 0.35); // so that basins have no plain outline
        foreach (var chasm in Chasms.All) least = Math.Min(least, Chasms.Away(chasm, Ground.CentreX + north, Ground.CentreZ + west) - 44 - wide);
        foreach (var water in Waters.All)
        {
            // The shores of lakes and seas are low as well.
            double w = (west - water.West) / water.HalfWest, n = (north - water.North) / water.HalfNorth, r = Math.Sqrt(w * w + n * n);
            least = Math.Min(least, (r - 0.95) * Math.Min(water.HalfWest, water.HalfNorth) - wide);
        }
        return least;
    }

    /// <summary>Metres to the nearest valley floor's edge, negative inside.</summary>
    public static double Away(double x, double z)
    {
        double u = (x - Ground.MinX) / Step, v = (z - Ground.MinZ) / Step;
        int i = Math.Max(0, Math.Min(Cells - 2, (int)u)), j = Math.Max(0, Math.Min(Cells - 2, (int)v));
        double s = Math.Max(0, Math.Min(1, u - i)), t = Math.Max(0, Math.Min(1, v - j));
        int at = j * Cells + i;
        return (Field[at] * (1 - s) + Field[at + 1] * s) * (1 - t) + (Field[at + Cells] * (1 - s) + Field[at + Cells + 1] * s) * t;
    }

    const double Lower = 46, Upper = 48;

    /// <summary>The side of a cliff, from 0 at its foot to 1 at its top: a slope of fallen stones, a wall, a ledge, and another wall.</summary>
    static double Cliff(double t, double x, double z)
    {
        if (t <= 0) return 0;
        if (t >= 1) return 1;
        double ledge = 0.52 + 0.17 * Ground.Noise(x / 70, z / 70, 84); // how high the ledge is
        return t < 0.3 ? 0.2 * (t / 0.3) * (0.6 + 0.4 * t / 0.3) : t < 0.48 ? 0.2 + (ledge - 0.2) * Ground.Smooth((t - 0.3) / 0.18) : t < 0.72 ? ledge + 0.04 * (t - 0.48) / 0.24 : ledge + 0.04 + (0.96 - ledge) * Ground.Smooth((t - 0.72) / 0.28);
    }

    /// <summary>1 along winding lines, 0 away from them.</summary>
    static double Crease(double x, double z, double size, int seed, double wide) => Ground.Smooth(1 - Math.Abs(Ground.Noise(x / size, z / size, seed)) / wide);

    /// <summary>How much higher the ground is than it would be without valleys.</summary>
    public static double Rise(double x, double z)
    {
        double dx = x - Ground.CentreX, dz = z - Ground.CentreZ, distance = Math.Sqrt(dx * dx + dz * dz);
        double inside = 1 - Ground.Smooth((distance - 1790) / 170); // from there on the crater wall is higher
        if (inside <= 0) return 0;
        double before = Before.Share(dz, dx);
        return before <= 0 ? New(x, z, inside) : before >= 1 ? Before.Rise(x, z) : before * Before.Rise(x, z) + (1 - before) * New(x, z, inside);
    }

    static double New(double x, double z, double inside)
    {
        double away = Away(x, z);
        if (away <= 0) return Bed(x, z, away);
        // The edge wanders: bays and spurs, then gullies that water or something else has cut into it, then flutes in the rock. Never into a valley floor.
        double near = Math.Min(1, away / 12);
        away += near * (24 * Ground.Noise(x / 105, z / 105, 71) + 11 * Ground.Noise(x / 41, z / 41, 72) + 4.5 * Ground.Noise(x / 15, z / 15, 85) + 1.6 * Ground.Noise(x / 5.5, z / 5.5, 86)) - near * 16 * Crease(x, z, 58, 87, 0.22);
        if (away <= 0) return 0;
        // Mostly cliffs, but here and there a slope to walk up.
        double ramp = Ground.Smooth((Ground.Noise(x / 150, z / 150, 73) - 0.2) / 0.25);
        double t = away / (30 + 85 * ramp), first = Cliff(t, x, z) * (1 - ramp) + Ground.Smooth(t) * ramp;
        double high = Ground.Smooth((Ground.Noise(x / 330, z / 330, 74) + 0.42) / 0.3), ramp2 = Ground.Smooth((Ground.Noise(x / 140, z / 140, 75) - 0.16) / 0.25);
        double u = (away - 82 - 34 * Ground.Noise(x / 120, z / 120, 76)) / (32 + 95 * ramp2), second = (Cliff(u, z, x) * (1 - ramp2) + Ground.Smooth(u) * ramp2) * high;
        double peaks = Ground.Smooth((away - 190) / 120) * Math.Max(0, Ground.Noise(x / 210, z / 210, 77) - 0.1) * 75;
        // The tops are broken too: hummocks, and long cracks.
        double top = Ground.Smooth((away - 34) / 40), broken = top * (5 * Ground.Noise(x / 46, z / 46, 88) + 1.8 * Ground.Noise(x / 17, z / 17, 89) - 6 * Crease(x, z, 95, 90, 0.07) * Ground.Smooth((Ground.Noise(x / 180, z / 180, 67) - 0.05) / 0.2));
        return inside * (first * Lower * (0.8 + 0.35 * Ground.Noise(x / 260, z / 260, 78)) + second * Upper + peaks + broken);
    }

    /// <summary>The floor of a valley: a dry stream bed and humps, but level around the places.</summary>
    static double Bed(double x, double z, double away)
    {
        double wild = Ground.Smooth(-away / 12);
        if (wild <= 0) return 0;
        double west = z - Ground.CentreZ, north = x - Ground.CentreX;
        foreach (var place in Places)
        {
            double d = Distance((west, north), (place.west, place.north)) - place.level - 24;
            if (d < 30) wild *= Ground.Smooth(d / 30);
            if (wild <= 0) return 0;
        }
        if (Chasms.Near(x, z, 60)) return 0;
        foreach (var water in Waters.All) if (Waters.Inside(water, x, z, 14) && !Waters.Inside(water, x, z, -14)) return 0; // shores
        return wild * (1.9 * Ground.Noise(x / 31, z / 31, 64) + 0.8 * Ground.Noise(x / 12, z / 12, 65) - 1.6 * Crease(x, z, 44, 66, 0.16));
    }
}
