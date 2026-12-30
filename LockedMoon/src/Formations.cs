using System;
using System.Collections.Generic;

namespace LockedMoon;

/// <summary>Sights between the places: great arches over the valleys, small ones on the heights, groups of rocks, fields of ice, and glass where the sun has melted sand.
/// Some hide a chest. Only maths.</summary>
public static class Formations
{
    public enum Kind { Arch, Rocks, Ice, Glass, Pillars }

    public class Formation
    {
        public int Number;
        public Kind Kind;
        public double West, North, Size;
        /// <summary>The terraformation index at which ice begins to melt. It is gone at eight times that. 0 for what stays.</summary>
        public double Melts;
        /// <summary>Its feet, for an arch.</summary>
        public double AWest, ANorth, BWest, BNorth, High, Thick;
        /// <summary>Where a chest is hidden, if one is.</summary>
        public bool Hides;
        public double ChestWest, ChestNorth;
    }

    static List<Formation> _all;

    /// <summary>The first call takes a moment.</summary>
    public static List<Formation> All { get { lock (Lock) return _all ??= Make(); } }
    static readonly object Lock = new object();

    static double X(double north) => Ground.CentreX + north;
    static double Z(double west) => Ground.CentreZ + west;
    static double Apart(double w, double n, double w2, double n2) => Math.Sqrt((w - w2) * (w - w2) + (n - n2) * (n - n2));

    static List<Formation> Make()
    {
        var all = new List<Formation>();
        // Great arches, where a valley is narrow between high walls.
        var spans = new List<(double wide, Formation arch)>();
        foreach (var route in Valleys.Routes)
            for (double m = 60; m < route.Length - 40; m += 12)
            {
                var (w, n) = route.At(m, out double dw, out double dn);
                if (w * w + n * n < 260 * 260 || Chasms.Near(X(n), Z(w), 60)) continue;
                double road = Ruins.Height(w, n);
                double Foot(int side) { for (double d = 14; d < 88; d += 2) if (Ruins.Height(w - dn * side * d, n + dw * side * d) > road + 24) return d + 5; return 0; }
                double a = Foot(-1), b = Foot(1);
                if (a == 0 || b == 0) continue;
                spans.Add((a + b, new Formation { Kind = Kind.Arch, West = w, North = n, Size = (a + b) / 2, AWest = w + dn * a, ANorth = n - dw * a, BWest = w - dn * b, BNorth = n + dw * b, High = 17, Thick = 6.5 }));
            }
        spans.Sort((p, q) => p.wide != q.wide ? p.wide.CompareTo(q.wide) : p.arch.West.CompareTo(q.arch.West));
        foreach (var (_, arch) in spans)
        {
            if (all.Count == 6) break;
            if (all.TrueForAll(o => Apart(o.West, o.North, arch.West, arch.North) > 420) && !Taken(arch.AWest, arch.ANorth, 14) && !Taken(arch.BWest, arch.BNorth, 14)) Add(arch);
        }
        var random = new Random(5500);
        foreach (var (kind, count) in new[] { (Kind.Arch, 9), (Kind.Rocks, 26), (Kind.Ice, 22), (Kind.Glass, 14), (Kind.Pillars, 14) })
            for (int found = 0, tries = 0; found < count && tries < 6000; tries++)
            {
                double angle = random.NextDouble() * 2 * Math.PI, away = 1640 * Math.Sqrt(random.NextDouble()), w = away * Math.Cos(angle), n = away * Math.Sin(angle), size = 10 + 10 * random.NextDouble(), edge = Valleys.Away(X(n), Z(w));
                if (kind == Kind.Ice && w > -170 || kind == Kind.Glass && w < 380) continue;
                // Beside the road or up on the heights, not on the road itself.
                if (edge < (kind == Kind.Arch ? 40 : -4) || Taken(w, n, size) || Ruins.Unevenness(w, n, size) > size * 0.55 || !all.TrueForAll(o => Apart(o.West, o.North, w, n) > o.Size + size + 55)) continue;
                var f = new Formation { Kind = kind, West = w, North = n, Size = size };
                if (kind == Kind.Arch)
                {
                    double turn = random.NextDouble() * Math.PI, half = size * 0.95;
                    f.AWest = w - half * Math.Cos(turn); f.ANorth = n - half * Math.Sin(turn); f.BWest = w + half * Math.Cos(turn); f.BNorth = n + half * Math.Sin(turn);
                    f.High = 9 + size * 0.5; f.Thick = 2.2 + size * 0.09;
                }
                // The nearer to the middle, the sooner it is warm enough.
                if (kind == Kind.Ice) f.Melts = Stages.Thaw * Math.Pow(Stages.Life / 8 / Stages.Thaw, Math.Min(1, (-w - 170) / 1100)) * (0.7 + 0.6 * random.NextDouble());
                f.Hides = found % 3 != 1;
                double side = random.NextDouble() * 2 * Math.PI, far = kind == Kind.Arch ? size * 0.3 : size * 0.25;
                f.ChestWest = w + far * Math.Cos(side); f.ChestNorth = n + far * Math.Sin(side);
                Add(f);
                found++;
            }
        return all;

        void Add(Formation f) { f.Number = all.Count; all.Add(f); }
    }

    /// <summary>Whether something else is there. This may not ask about lamps or all of the ruins, which come later.</summary>
    static bool Taken(double west, double north, double room)
    {
        double x = X(north), z = Z(west);
        if (west * west + north * north < (175 + room) * (175 + room) || Math.Sqrt(west * west + north * north) > 1660 || Before.Share(west, north) > 0) return true;
        foreach (var place in Valleys.Places) if (Apart(west, north, place.west, place.north) < place.level + 34 + room) return true;
        foreach (var water in Waters.All) if (Waters.Inside(water, x, z, room) && Ground.Height(x, z) < water.Full + 3) return true;
        foreach (var (w, n, _) in Ruins.Early) if (Apart(west, north, w, n) < 16 + room) return true;
        return Chasms.Near(x, z, Chasms.Over + 12 + room) || Hollows.Near(x, z, room + 5) || Wrecks.Near(west, north, room + 6);
    }

    /// <summary>An arch as a bent, rough tube with its feet in the ground.</summary>
    public static Shapes.Shape Arch(Formation f)
    {
        const int parts = 30;
        var line = new double[parts + 1][]; var thick = new double[parts + 1];
        double a = Edits.Height(X(f.ANorth), Z(f.AWest)), b = Edits.Height(X(f.BNorth), Z(f.BWest));
        for (int i = 0; i <= parts; i++)
        {
            double t = (double)i / parts, up = Math.Pow(Math.Sin(Math.PI * t), 0.62);
            line[i] = new[] { X(f.ANorth + (f.BNorth - f.ANorth) * t), a + (b - a) * t - 6 + (f.High + 6) * up, Z(f.AWest + (f.BWest - f.AWest) * t) };
            thick[i] = f.Thick * (1.45 - 0.6 * up);
        }
        return Shapes.Tube(line, thick, 18, 140 + f.Number, 0.3);
    }

    /// <summary>Groups of rocks far from every road, where a golden chest lies.</summary>
    public static readonly int[] Golden = { 15, 32, 35 };

    /// <summary>The boulders that stand close around such a chest, with one gap, away from the nearest road.</summary>
    public static IEnumerable<(double west, double north, double high, double wide, double turn, double lean)> Around(Formation f)
    {
        double gap = 0, best = -1e9;
        for (int k = 0; k < 16; k++) { double a = k * Math.PI / 8, away = Valleys.Away(X(f.ChestNorth + 40 * Math.Sin(a)), Z(f.ChestWest + 40 * Math.Cos(a))); if (away > best) { best = away; gap = a; } }
        for (int i = 1; i < 8; i++) { double a = gap + i * Math.PI / 4; yield return (f.ChestWest + 4.4 * Math.Cos(a), f.ChestNorth + 4.4 * Math.Sin(a), 3.8 + 0.5 * (i * 5 % 3), 1.1, a * 180 / Math.PI + 40 * i, 2); }
    }

    /// <summary>The stones of a formation: where, how high, how wide for their height, and how far they lean outwards.</summary>
    public static IEnumerable<(double west, double north, double high, double wide, double turn, double lean)> Stones(Formation f)
    {
        var random = new Random(5600 + f.Number);
        double R() => random.NextDouble();
        if (f.Kind == Kind.Arch)
        {
            // What has fallen off it.
            for (int i = 0; i < 5; i++) { double s = R() * 2 * Math.PI, d = Math.Min(16, f.Size) * (0.5 + 0.5 * R()); yield return (f.West + d * Math.Cos(s), f.North + d * Math.Sin(s), 1 + 2.4 * R(), 1.2, R() * 360, 20 * R()); }
            yield break;
        }
        int many = f.Kind == Kind.Ice ? 15 : f.Kind == Kind.Glass ? 13 : f.Kind == Kind.Pillars ? 6 : 8;
        for (int i = 0; i < many; i++)
        {
            double s = 2 * Math.PI * (i + 0.7 * R()) / many * (f.Kind == Kind.Rocks ? 1 : 2), d = f.Size * (0.42 + 0.55 * R());
            double high = f.Kind == Kind.Ice ? 3 + 11 * R() * R() : f.Kind == Kind.Glass ? 1.5 + 6.5 * R() * R() : f.Kind == Kind.Pillars ? 7 + 15 * R() : 2.5 + 8 * R() * R();
            double wide = f.Kind == Kind.Ice ? 0.42 : f.Kind == Kind.Glass ? 0.3 : f.Kind == Kind.Pillars ? 0.5 : 1.15, lean = f.Kind == Kind.Ice || f.Kind == Kind.Glass ? 12 + 26 * R() : f.Kind == Kind.Rocks ? 10 * R() : 4 * R();
            // Unity's turn: 0 looks west, 90 north. It leans away from the middle.
            yield return (f.West + d * Math.Cos(s), f.North + d * Math.Sin(s), high, wide, s * 180 / Math.PI, lean);
        }
    }

    /// <summary>How much of melting ice is left, from 1 to 0.</summary>
    public static double Left(double melts, double index) => melts <= 0 || index <= melts ? 1 : Math.Max(0, 1 - Math.Log(index / melts) / Math.Log(8));
}
