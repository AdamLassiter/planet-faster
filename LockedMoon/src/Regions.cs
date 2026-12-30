using System;
using System.Collections.Generic;
using static LockedMoon.Later;

namespace LockedMoon;

/// <summary>Four parts of the moon with a character of their own. Only facts and maths.</summary>
public static class Regions
{
    /// <summary>One shape from several.</summary>
    static Shapes.Shape Join(List<Shapes.Shape> all)
    {
        var points = new List<float>(); var triangles = new List<int>();
        foreach (var s in all) { int first = points.Count / 3; points.AddRange(s.Points); foreach (int i in s.Triangles) triangles.Add(first + i); }
        return new Shapes.Shape { Points = points.ToArray(), Triangles = triangles.ToArray() };
    }

    static double X(double north) => Ground.CentreX + north;
    static double Z(double west) => Ground.CentreZ + west;

    /// <summary>Whether nothing older stands there, and it isn't too steep.</summary>
    static bool Free(double west, double north, double room, double road)
    {
        double x = X(north), z = Z(west);
        if (Valleys.Away(x, z) < road && Deep(west, north) < road || Ruins.Taken(x, z) || Hollows.Near(x, z, room + 2) || Wrecks.Near(west, north, room) || Chasms.Near(x, z, Chasms.Over + 6 + room)) return false;
        foreach (var f in Formations.All) if ((f.West - west) * (f.West - west) + (f.North - north) * (f.North - north) < (f.Size + room + 2) * (f.Size + room + 2)) return false;
        foreach (var l in Waymarks.Lamps) if ((l.West - west) * (l.West - west) + (l.North - north) * (l.North - north) < (room + 2) * (room + 2)) return false;
        double sx = Edits.Height(x + 1.5, z) - Edits.Height(x - 1.5, z), sz = Edits.Height(x, z + 1.5) - Edits.Height(x, z - 1.5);
        return Math.Sqrt(sx * sx + sz * sz) / 3 < 0.4;
    }

    /// <summary>Whether it is in one of the older regions.</summary>
    internal static bool Within(double west, double north, double room)
    {
        foreach (var (w, n, r) in new[] { (ForestWest, ForestNorth, ForestReach), (SeaWest, SeaNorth, SeaReach + 10), (10.0, -1100.0, 135.0), (QuietWest, QuietNorth, QuietReach) })
            if ((west - w) * (west - w) + (north - n) * (north - n) < (r + room) * (r + room)) return true;
        return false;
    }

    /// <summary>Metres to the middle of the nearest road.</summary>
    public static double Deep(double west, double north)
    {
        double least = 1e9;
        foreach (var r in Valleys.Routes)
            for (int i = 1; i < r.Points.Length; i++)
            {
                var (aw, an) = r.Points[i - 1]; var (bw, bn) = r.Points[i];
                double dw = bw - aw, dn = bn - an, t = Math.Max(0, Math.Min(1, ((west - aw) * dw + (north - an) * dn) / (dw * dw + dn * dn))), w = west - aw - t * dw, n = north - an - t * dn;
                least = Math.Min(least, Math.Sqrt(w * w + n * n));
            }
        return least;
    }

    // The Glass Forest

    const double ForestWest = 1290, ForestNorth = -60, ForestReach = 190;

    /// <summary>A trunk of glass, about twelve metres high, with a few arms.</summary>
    static Shapes.Shape Trunk(int kind)
    {
        var all = new List<Shapes.Shape>();
        double R(int i) => Ground.Random(kind, i, 420);
        void Arm(double x, double y, double z, double dx, double dy, double dz, double length, double thick, int depth, int seed)
        {
            const int parts = 9;
            var line = new double[parts + 1][]; var wide = new double[parts + 1];
            for (int i = 0; i <= parts; i++)
            {
                double t = (double)i / parts;
                line[i] = new[] { x, y, z }; wide[i] = Math.Max(0.02, thick * (1 - 0.88 * Math.Pow(t, 0.8)) * (i == 0 && depth == 0 ? 1.6 : 1));
                // It turns sharply, like the way that lightning takes.
                double k = length / parts;
                x += k * (dx + 0.55 * (R(seed + i * 3) - 0.5)); y += k * dy; z += k * (dz + 0.55 * (R(seed + i * 3 + 1) - 0.5));
                if (depth < 2 && i > 2 && i < parts && R(seed + i * 3 + 2) < 0.42 - depth * 0.1)
                {
                    double a = 2 * Math.PI * R(seed + 60 + i);
                    Arm(x, y, z, 0.75 * Math.Cos(a), 0.62, 0.75 * Math.Sin(a), length * (0.42 - 0.2 * t), wide[i] * 0.62, depth + 1, seed + 100 + i * 37);
                }
            }
            all.Add(Shapes.Tube(line, wide, depth == 0 ? 8 : 5, 430 + kind + seed % 50, 0.16, 1, true));
        }
        Arm(0, -0.8, 0, 0, 1, 0, 12.8, 0.42, 0, 0);
        return Join(all);
    }

    internal static Place Forest()
    {
        var p = new Place { Name = "The Glass Forest", West = ForestWest, North = ForestNorth, Reach = ForestReach + 15, Mood = new Mood { R = 0.62, G = 0.4, B = 0.22, Light = 0.9, From = 15, To = 330 } };
        for (int i = 0; i < 6; i++) p.Shapes.Add((Trunk(i), Skin.Glass, 2));
        const double works = 1172, worksNorth = -92;
        // They stand like seeds in a flower: nobody sees it from the ground.
        for (int k = 1; k < 420; k++)
        {
            double a = k * 2.399963, r = 9.2 * Math.Sqrt(k), w = ForestWest + r * Math.Cos(a), n = ForestNorth + r * Math.Sin(a);
            if (r < 17 || r > ForestReach || (w - works) * (w - works) + (n - worksNorth) * (n - worksNorth) < 26 * 26 || !Free(w, n, 1, 8)) continue;
            double size = 0.55 + 0.75 * Ground.Random(k, 1, 421) + 0.5 * (1 - r / ForestReach);
            p.Copies.Add(new Copy { Shape = (int)(Ground.Random(k, 2, 421) * 6), X = X(n), Z = Z(w), Y = Up(w, n), Turn = 360 * Ground.Random(k, 3, 421), Tilt = 7 * Ground.Random(k, 4, 421), Size = size });
            p.Room.Add((w, n, 1.6));
        }
        double middle = Up(ForestWest, ForestNorth);
        p.Copies.Add(new Copy { Shape = 2, X = X(ForestNorth), Z = Z(ForestWest), Y = middle - 0.5, Turn = 40, Size = 3.1 });
        p.Room.Add((ForestWest, ForestNorth, 9));
        // Far from the path, in a thicket that has one gap, on the side that nobody comes from.
        {
            const double tw = ForestWest + 62, tn = ForestNorth + 66;
            for (int i = 0; i < 13; i++)
            {
                double a = 0.78 + (i + 1.1) * 2 * Math.PI / 15.2, w = tw + 3.4 * Math.Cos(a), n = tn + 3.4 * Math.Sin(a);
                p.Copies.Add(new Copy { Shape = i % 6, X = X(n), Z = Z(w), Y = Up(w, n) - 0.3, Turn = 40 * i, Tilt = 5, Size = 1.0 + 0.25 * (i % 3) });
            }
            p.Room.Add((tw, tn, 7)); p.Gold(InRegions, tw, tn, Up(tw, tn));
        }
        p.Say("Forest1", ForestWest + 5, ForestNorth - 4, Up(ForestWest + 5, ForestNorth - 4));

        // Somebody made a living from it.
        double u = Up(works, worksNorth);
        p.Put("pod", works, worksNorth, u - 0.1, 180); p.Put("Desktop1", works - 7, worksNorth - 1, Up(works - 7, worksNorth - 1), 90); p.Put("CraftStation1", works + 7, worksNorth - 2, Up(works + 7, worksNorth - 2), 270); p.Put("BedSimple", works - 7, worksNorth - 5, Up(works - 7, worksNorth - 5), 10);
        p.Say("Forest2", works + 6, worksNorth + 4, Up(works + 6, worksNorth + 4));
        p.Box(InRegions + 1, works - 8.6, worksNorth - 3, Up(works - 8.6, worksNorth - 3), 3, "FabricBlue");
        double f = Up(works - 9, worksNorth + 9);
        p.Put("Fireplace", works - 9, worksNorth + 9, f); p.Put("Heater3", works - 12.6, worksNorth + 7, Up(works - 12.6, worksNorth + 7), 60); p.Put("Table1", works - 8, worksNorth + 13, Up(works - 8, worksNorth + 13), 80);
        // What nobody ordered: each a little taller than the one before.
        for (int i = 0; i < 9; i++)
        {
            double w = works - 14 + i * 3.2, n = worksNorth - 14;
            p.Copies.Add(new Copy { Shape = 4, X = X(n), Z = Z(w), Y = Up(w, n), Turn = 15, Size = 0.09 + 0.032 * i });
        }
        p.Room.Add((works, worksNorth, 17));
        return p;
    }

    // The Held Sea

    public const double SeaWest = -1140, SeaNorth = -470, SeaUp = 104;
    const double SeaReach = 185;

    /// <summary>The shore in a direction from the middle, in degrees from west towards north: how far, where the ground comes out of the ice.</summary>
    static double Shore(double degrees, double above = 0)
    {
        double a = degrees * Math.PI / 180, r = 40;
        while (r < 240 && Up(SeaWest + r * Math.Cos(a), SeaNorth + r * Math.Sin(a)) < SeaUp + above) r += 0.5;
        return r;
    }

    /// <summary>How far inside the sea's edge a place is, roughly in metres. Open only around what stays when the sea goes.</summary>
    static double Iced(double w, double n, double ground) =>
        Math.Min(SeaUp + 1.4 - ground, Math.Sqrt((w - KeptWest) * (w - KeptWest) + (n - KeptNorth) * (n - KeptNorth)) - 9.6);

    /// <summary>The height of its waves, and how far their crests hang over. Calm at the shore and over the tunnels' mouths, and with a few deep cracks.</summary>
    static double Wave(double w, double n, out double hang)
    {
        double ground = Up(w, n), mouth = HeldSea.Beside(w, n) > 9 || ground < SeaUp - 14 ? 1 : Ground.Smooth((HeldSea.Beside(w, n) - 4) / 5);
        double calm = Ground.Smooth((SeaUp - ground) / 7) * mouth, wind = (w * 0.42 + n * 0.9) / 24 + 1.1 * Ground.Noise(w / 70, n / 70, 444);
        double t = wind - Math.Floor(wind), crest = Math.Pow(Math.Max(0, Math.Sin(Math.PI * Math.Min(1, t * 1.5))), 2.4), wave = (0.35 + 0.65 * Ground.Smooth(0.5 + 1.2 * Ground.Noise(w / 38, n / 38, 445))) * calm;
        double crack = Ground.Smooth(1.25 - Math.Abs(Ground.Noise(w / 60, n / 60, 442)) * 26) * Ground.Smooth((Ground.Noise(w / 45, n / 45, 443) - 0.02) * 6) * calm;
        hang = 3.6 * crest * crest * wave * (1 - crack);
        return SeaUp + 0.12 * Ground.Noise(w / 3, n / 3, 446) + 5.2 * crest * wave * (1 - 0.6 * crack) - 5.5 * crack;
    }

    /// <summary>A sea that stopped while it was breaking, as it is seen from above. Under it is nothing but ice, and what <see cref="HeldSea"/> cuts into it.</summary>
    static Shapes.Shape Waves()
    {
        const double step = 2.2, size = SeaReach + 10;
        int m = (int)(2 * size / step);
        var ice = new double[(m + 1) * (m + 1)]; var high = new double[(m + 1) * (m + 1)][];
        for (int i = 0; i <= m; i++)
            for (int j = 0; j <= m; j++)
            {
                double w = SeaWest - size + i * step, n = SeaNorth - size + j * step, d = Iced(w, n, Up(w, n)), y = Wave(w, n, out double hang);
                int at = i * (m + 1) + j;
                // The mouths of the tunnels have a finer mesh, which reaches a little under this one.
                if (d > 0) d = Math.Min(d, HeldSea.Air(w, n, y) - 1.2);
                ice[at] = Math.Abs(d) < 0.05 ? d < 0 ? -0.05 : 0.05 : d; // no slivers
                high[at] = new[] { X(n) + 0.9 * hang, y, Z(w) + 0.42 * hang };
            }
        var top = new Sheet();
        for (int i = 0; i < m; i++)
            for (int j = 0; j < m; j++)
            {
                int a = i * (m + 1) + j; var ring = new[] { a, a + m + 1, a + m + 2, a + 1 };
                // What is left of this square.
                var left = new List<(long key, double[] high)>();
                for (int k = 0; k < 4; k++)
                {
                    int p = ring[k], q = ring[(k + 1) % 4];
                    if (ice[p] > 0) left.Add((p, high[p]));
                    if (ice[p] > 0 == ice[q] > 0) continue;
                    double t = ice[p] / (ice[p] - ice[q]); if (p > q) t = 1 - t;
                    int f = Math.Min(p, q), g = Math.Max(p, q);
                    left.Add((((long)f + 1) << 32 | (uint)g, Between(high[f], high[g], t)));
                }
                for (int k = 1; k + 1 < left.Count; k++) top.Add(left[0].key, left[0].high, left[k].key, left[k].high, left[k + 1].key, left[k + 1].high);
            }
        return top.Done();
    }

    static double[] Between(double[] a, double[] b, double t) => new[] { a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t };

    /// <summary>Triangles that share their corners.</summary>
    class Sheet
    {
        readonly Dictionary<long, int> _known = new Dictionary<long, int>();
        readonly List<float> _points = new List<float>();
        readonly List<int> _triangles = new List<int>();
        int At(long key, double[] p)
        {
            if (_known.TryGetValue(key, out int n)) return n;
            foreach (double v in p) _points.Add((float)v);
            return _known[key] = _points.Count / 3 - 1;
        }
        public void Add(long a, double[] pa, long b, double[] pb, long c, double[] pc)
        {
            _triangles.Add(At(a, pa)); _triangles.Add(At(b, pb)); _triangles.Add(At(c, pc));
        }
        public Shapes.Shape Done() => new Shapes.Shape { Points = _points.ToArray(), Triangles = _triangles.ToArray() };
    }

    /// <summary>A block of clear ice, from under the ground to just over the sea.</summary>
    static Shapes.Shape Block()
    {
        const int sides = 26, rings = 9;
        double foot = SeaUp - 26, top = SeaUp + 0.9;
        var points = new List<float>(); var triangles = new List<int>();
        void Point(double w, double n, double u) { points.Add((float)X(n)); points.Add((float)u); points.Add((float)Z(w)); }
        for (int i = 0; i < rings; i++)
            for (int k = 0; k < sides; k++)
            {
                double a = 2 * Math.PI * k / sides, t = (double)i / (rings - 1), r = 11.6 + 1.6 * Ground.Noise(3 + 1.9 * Math.Cos(a) + t * 1.4, 3 + 1.9 * Math.Sin(a), 452) - (i == rings - 1 ? 0.8 : 0);
                Point(KeptWest + r * Math.Cos(a), KeptNorth + r * Math.Sin(a), foot + (top - foot) * t);
            }
        Point(KeptWest, KeptNorth, foot); Point(KeptWest, KeptNorth, top + 0.2);
        int low = rings * sides, high = low + 1;
        for (int k = 0; k < sides; k++)
        {
            int l = (k + 1) % sides;
            for (int i = 0; i + 1 < rings; i++)
            {
                int a = i * sides + k, b = i * sides + l, c = a + sides, d = b + sides;
                triangles.AddRange(new[] { a, b, c, b, d, c });
            }
            triangles.AddRange(new[] { low, l, k, high, (rings - 1) * sides + k, (rings - 1) * sides + l });
        }
        return new Shapes.Shape { Points = points.ToArray(), Triangles = triangles.ToArray() };
    }

    /// <summary>The ice that stays when the sea goes, and what is in it.</summary>
    public const string Kept = "The last of the ice";
    const double KeptWest = -1083, KeptNorth = -447;

    static void Freight(Place p)
    {
        p.Add(Kept, Block(), Skin.Ice, 14, false, true);
        p.Put("P_Spaceship_Akorn_Mark_2", KeptWest + 2.5, KeptNorth, 95.2, 200, -16, 0.8);
        // Sixty of them. Most still stand as they were loaded, the rest floated a little before it was too late.
        for (int i = 0; i < 60; i++)
        {
            double R(int q) => Ground.Random(i, q, 453);
            bool loaded = i < 36;
            double w = loaded ? -1.8 + (i % 3) * 1.8 : 7.5 * (2 * R(1) - 1), n = loaded ? -3.2 + (i / 3 % 4) * 2.1 : 7.5 * (2 * R(2) - 1), u = loaded ? 88.6 + i / 12 * 1.5 : 87.5 + 13.5 * R(3);
            if (!loaded && Math.Abs(w) < 3.5 && Math.Abs(n) < 5) w += w < 0 ? -4 : 4;
            if (u < Up(KeptWest + w, KeptNorth + n) + 0.4) { if (!loaded) continue; u += 3; }
            p.Put("GoldenContainer", KeptWest + w, KeptNorth + n, u, loaded ? 90 + 6 * (R(4) - 0.5) : 360 * R(4), loaded ? 0 : 50 * (R(5) - 0.5));
        }
        p.Shine(KeptWest + 1, KeptNorth - 5.6, 93, 2); p.Shine(KeptWest - 3, KeptNorth + 5.4, 98.5, 2);
        p.Room.Add((KeptWest, KeptNorth, 14));
    }

    /// <summary>What is in the tunnels: lamps along their walls, two notes, and what the ice caught.</summary>
    static void Tunnels(Place p)
    {
        var caught = new List<(double w, double n)>();
        var fish = new[] { "Fish1Hatched", "Fish4Hatched", "Fish9Hatched", "Fish13Hatched" };
        for (int k = 0; k < HeldSea.Ways.Length; k++)
        {
            var way = HeldSea.Ways[k];
            double length = HeldSea.Length(way);
            int number = 0;
            for (double m = k == 0 ? 4 : 13; m < length - 3; m += 13, number++)
            {
                var at = HeldSea.At(way, m, out double dw, out double dn);
                int side = number % 2 == 0 ? 1 : -1;
                double w = at.West - side * dn * (at.Half - 1.5), n = at.North + side * dw * (at.Half - 1.5);
                p.Shine(w, n, Up(w, n) + 2.8, 3);
            }
            // They all swam the same way, and their mouths are open.
            for (int i = 0; i < length / 3.2; i++)
            {
                double R(int q) => Ground.Random(i, q, 464 + k);
                var at = HeldSea.At(way, length * R(0), out double dw, out double dn);
                double across = (2 * R(1) - 1) * 0.75 * at.Half, w = at.West - across * dn, n = at.North + across * dw, u = Up(w, n) + 2;
                if (Up(w, n) > SeaUp - 9 || NearShip(w, n) || caught.Exists(c => (c.w - w) * (c.w - w) + (c.n - n) * (c.n - n) < 1.7)) continue;
                while (u < SeaUp - 1 && HeldSea.Air(w, n, u) < 0) u += 0.1;
                if (u > SeaUp - 2 || u < Up(w, n) + 3) continue;
                caught.Add((w, n));
                p.Props.Add(new Prop { Model = fish[(int)(R(2) * fish.Length)], West = w, North = n, Up = u - 0.55 - 0.2 * R(3), Turn = 62 + 16 * R(4), Tilt = 14 * (R(5) - 0.5), Size = 1.5 + 1.6 * R(6), Until = Stages.Loosened });
            }
        }
        { var at = HeldSea.At(HeldSea.Ways[0], 52, out double dw, out double dn); double w = at.West - dn * 2.6, n = at.North + dw * 2.6; p.Say("Sea2", w, n, Up(w, n)); }
        { double w = KeptWest - 15.5, n = KeptNorth - 7; p.Say("Sea5", w, n, Up(w, n)); }
        foreach (var (way, end) in new[] { (HeldSea.Ways[0], 0), (HeldSea.Ways[1], HeldSea.Ways[1].Length - 1) })
        {
            var a = way[end]; var b = way[end == 0 ? 1 : end - 1];
            double l = Math.Sqrt((a.West - b.West) * (a.West - b.West) + (a.North - b.North) * (a.North - b.North)), dw = (a.West - b.West) / l, dn = (a.North - b.North) / l, w = a.West - dn * 5.5, n = a.North + dw * 5.5;
            p.Boards.Add(new Board { West = w, North = n, Up = Up(w, n), Turn = end == 0 ? 184 : 4, Text = "UNDER THE ICE\nMind your head" });
        }
    }

    static bool NearShip(double w, double n) { for (int a = 0; a < 8; a++) for (int r = 0; r <= 4; r += 2) if (HeldSea.Aboard(w + r * Math.Cos(a * Math.PI / 4), n + r * Math.Sin(a * Math.PI / 4))) return true; return false; }

    internal static Place Sea()
    {
        var p = new Place { Name = "The Held Sea", West = SeaWest, North = SeaNorth, Reach = SeaReach + 10, Mood = new Mood { R = 0.1, G = 0.17, B = 0.26, Light = 0.8, From = 10, To = 300 } };
        p.Add("Sea", Waves(), Skin.Sea, 14, false, true);
        foreach (var wall in HeldSea.Walls((w, n) => Wave(w, n, out _))) p.Add("Tunnel in the sea", wall, Skin.Sea, 9, false, true);
        Ships.Drown(p); Freight(p);
        // Ships that lay here before it froze, or fell in while it did.
        foreach (var (model, w, n, turn, dive, size, half, up) in new[] { ("P_Spaceship_Akorn_Body_1", -1112.0, -522.0, 320.0, 5.0, 1.2, 10.0, 0.5), ("P_Spaceship_Akorn_Mark_2", -1176, -404, 25, -38, 1.2, 9, 7) })
        {
            double y = Up(w, n) + up, a = turn * Math.PI / 180;
            p.Put(model, w, n, y, turn + 180, -dive, size);
            for (double m = -half; m <= half; m += 5) p.Room.Add((w + m * Math.Cos(a), n + m * Math.Sin(a), half * 0.6 + 2));
            var (lw, ln) = (w - (half * 0.8 + 3) * Math.Sin(a), n + (half * 0.8 + 3) * Math.Cos(a));
            p.Shine(lw, ln, Up(lw, ln) + 2.6, up > 0 ? 3 : 0);
        }
        Tunnels(p);

        // A harbour for a sea that never moved.
        double at = 4 * Math.PI / 180, shore = Shore(4), c = Math.Cos(at), s = Math.Sin(at);
        (double west, double north) Along(double r, double side) => (SeaWest + r * c - side * s, SeaNorth + r * s + side * c);
        double deck = SeaUp + 2.3, end = shore - 46;
        double along = Math.Atan2(s, c) * 180 / Math.PI;
        for (double r = end + 3; r < shore + 7; r += 6)
        {
            var (w, n) = Along(r, 0);
            p.Put("P_Grid_Plateform_02", w, n, deck - 0.3, along);
            foreach (int side in new[] { -1, 1 }) { var (a, b) = Along(r - 2.6, side * 1.7); double foot = Up(a, b) - 0.6; if (deck - foot > 1.2) for (double at_ = deck - 0.2 - 7.2 * 0.8; ; at_ -= 7.2 * 0.8) { p.Put("WreckPilar", a, b, at_, along + 90, 0, 0.8); if (at_ < foot) break; } }
        }
        // Its crane still waits for something to lift.
        double base_ = end + 9;
        { var (w, n) = Along(end - 5, 0); p.Put("P_Crane_Construct", w, n, Math.Max(Up(w, n), SeaUp - 3) - 0.5, along + 90, 0, 0.15); p.Room.Add((w, n, 9)); }
        { var (w, n) = Along(base_, -0.6); p.Put("P_Container_02", w, n, deck, along + 6, 0, 0.6); var (a, b) = Along(end + 1.6, 1.1); p.Shine(a, b, deck + 3, 3); p.Box(InRegions + 6, a, b - 2.1, deck + 0.03, 2, "Zeolite"); var (d, e) = Along(end + 3.4, -1); p.Say("Sea3", d, e, deck + 0.02); }
        foreach (var (r, side, seed) in new[] { (shore + 15, 10.0, 41), (shore + 16, -11.0, 42) })
        {
            var (w, n) = Along(r, side);
            double u = Up(w, n);
            p.Put("pod", w, n, u - 0.1, 184); p.Put("Heater1", w + 1, n - 6.4, Up(w + 1, n - 6.4), 20); p.Room.Add((w, n, 8));
            if (seed == 42) p.Box(InRegions + 7, w - 6.6, n + 2, Up(w - 6.6, n + 2), 2, "ice", "ice");
        }
        { var (w, n) = Along(shore + 9, 0); p.Boards.Add(new Board { West = w, North = n, Up = Up(w, n), Turn = 184, Text = "ICE HARBOUR" }); }
        return p;
    }

    // The Ribs

    internal static Place Ribs()
    {
        var p = new Place { Name = "The Ribs", West = 10, North = -1100, Reach = 135, Mood = new Mood { R = 0.36, G = 0.36, B = 0.32, Light = 0.95, From = 15, To = 300 } };
        var road = Array.Find(Valleys.Routes, r => r.Name == "Long Valley");
        double from = 0, to = 0;
        for (double m = 0; m < road.Length; m += 1) { var (_, n) = road.At(m, out _, out _); if (from == 0 && n < -1012) from = m; if (n > -1192) to = m; }
        const int pairs = 12;
        for (int i = 0; i < pairs; i++)
        {
            double t = (i + 0.5) / pairs, big = 0.42 + 0.58 * Math.Pow(Math.Sin(Math.PI * (0.12 + 0.8 * t)), 0.8);
            var (w, n) = road.At(from + (to - from) * t, out double dw, out double dn);
            foreach (int side in new[] { -1, 1 })
            {
                double R(int q) => Ground.Random(i * 2 + (side + 1) / 2, q, 450);
                double whole = R(1) < 0.2 ? 0.4 + 0.25 * R(2) : 1, half = 27 * big + 5, high = 30 * big;
                const int parts = 18;
                var line = new double[parts + 1][]; var wide = new double[parts + 1];
                double fw = w - dn * side * half, fn = n + dw * side * half, foot = Up(fw, fn);
                for (int k = 0; k <= parts; k++)
                {
                    // Out, up, and over the road. They end before they meet.
                    double q = whole * k / parts, a = -0.35 + 2.75 * q, off = half * (0.42 + 0.72 * Math.Cos(a * 0.92)), up = high * (Math.Sin(Math.Min(Math.PI / 2, a * 0.86)) - (a * 0.86 > Math.PI / 2 ? 0.35 * Math.Pow(a * 0.86 - Math.PI / 2, 2) : 0));
                    double back = 3.5 * q * q;
                    line[k] = new[] { X(n + dw * side * off - dn * back), foot + up, Z(w - dn * side * off - dw * back) };
                    wide[k] = (0.45 + 1.75 * big) * (1 - 0.72 * Math.Pow(q, 1.4)) * (1 + 0.35 * Ground.Smooth(1 - q * 6));
                }
                p.Add("Rib", Shapes.Tube(line, wide, 12, 460 + i * 2 + side, 0.1, 0.72, true), Skin.Bone, 9, false);
                p.Room.Add((w - dn * side * half * 1.1, n + dw * side * half * 1.1, 5));
                if (whole < 1)
                {
                    // The rest of it lies below.
                    double lw = w - dn * side * half * 0.62, ln = n + dw * side * half * 0.62; var rest = new double[9][]; var thin = new double[9];
                    for (int k = 0; k < 9; k++) { double s = (k - 4) * 2.1 * big, b = 1.6 * Math.Sin(Math.PI * k / 8), gw = lw + dw * s - dn * b, gn = ln + dn * s + dw * b; rest[k] = new[] { X(gn), Up(gw, gn) + 0.45, Z(gw) }; thin[k] = (0.3 + 0.9 * big) * (1 - 0.07 * k); }
                    p.Add("Broken rib", Shapes.Tube(rest, thin, 10, 480 + i, 0.14, 0.72), Skin.Bone, 9, false);
                    p.Room.Add((lw, ln, 8));
                }
            }
        }
        var (cw, cn) = road.At(from + (to - from) * 0.54, out double ew, out double en);
        double side_ = 15, bw = cw - en * side_, bn = cn + ew * side_;
        p.Box(InRegions + 8, bw, bn, Up(bw, bn), 1, "Seed0", "Seed1");
        p.Say("Ribs1", bw + 2, bn + 1, Up(bw + 2, bn + 1));
        var (aw, an) = road.At(from + (to - from) * 0.1, out double gw_, out double gn_);
        double tw = aw + gn_ * 14, tn = an - gw_ * 14;
        p.Say("Ribs2", tw, tn, Up(tw, tn));
        p.Put("Table1", tw + 3, tn - 1, Up(tw + 3, tn - 1), 70); foreach (var (sw, sn) in new[] { (tw + 3.6, tn + 0.6), (tw + 2.4, tn - 2.6) }) p.Seat("Chair1", sw, sn, Up(sw, sn), tw + 3, tn - 1);
        p.Room.Add((tw + 2, tn, 5));
        // Something small lies curled up behind the ribs. It is only bones too, and there is room under them.
        {
            double gw = cw + en * 47, gn = cn - ew * 47, ground = Up(gw, gn);
            for (int i = 0; i < 15; i++)
            {
                double t = (i - 7) / 7.0, big = 2.7 * Math.Sqrt(1.12 - t * t), along = t * 3.6;
                var line = new double[9][]; var thick = new double[9];
                for (int k = 0; k <= 8; k++)
                {
                    double a = Math.PI * k / 8, side = big * Math.Cos(a), w = gw + ew * along + en * side, n = gn + en * along - ew * side;
                    line[k] = new[] { X(n), Math.Min(ground, Up(w, n)) - 0.5 + 1.35 * big * Math.Sin(a), Z(w) }; thick[k] = 0.24 - 0.006 * k;
                }
                p.Add("Small rib", Shapes.Tube(line, thick, 7, 490 + i, 0.12, 0.8), Skin.Bone, 5, false);
            }
            p.Room.Add((gw, gn, 7)); p.Gold(InRegions + 9, gw, gn, ground);
        }
        return p;
    }

    // The Quiet

    public const double QuietWest = -165, QuietNorth = 1235, QuietReach = 125;

    internal static Place Quiet()
    {
        var p = new Place { Name = "The Quiet", West = QuietWest, North = QuietNorth, Reach = QuietReach, Mood = new Mood { R = 0.5, G = 0.52, B = 0.56, Light = 0.85, From = 4, To = 150 } };
        for (int kind = 0; kind < 4; kind++)
        {
            var line = new double[8][]; var wide = new double[8];
            for (int i = 0; i < 8; i++) { double t = i / 7.0; line[i] = new[] { 0.25 * Ground.Noise(i * 0.8, kind * 5, 470), -1.2 + 8.2 * t, 0.25 * Ground.Noise(i * 0.8 + 40, kind * 5, 471) }; wide[i] = (1.15 - 0.35 * t) * (i == 7 ? 0.6 : 1); }
            p.Shapes.Add((Shapes.Tube(line, wide, 7, 472 + kind, 0.28, 0.5, true), Skin.Stone, 6));
        }
        void Stone(double w, double n, double size, int seed)
        {
            // Each leans a little towards the middle, like somebody listening.
            double turn = Math.Atan2(QuietNorth - n, QuietWest - w) * 180 / Math.PI;
            p.Copies.Add(new Copy { Shape = seed % 4, X = X(n), Z = Z(w), Y = Up(w, n), Turn = turn, Tilt = 4 + 5 * Ground.Random(seed, 5, 473), Size = size });
            p.Room.Add((w, n, 2));
        }
        const int ring = 21;
        for (int i = 0; i < ring; i++)
        {
            double a = 2 * Math.PI * i / ring, w = QuietWest + 27 * Math.Cos(a), n = QuietNorth + 27 * Math.Sin(a);
            if (Deep(w, n) > 8) Stone(w, n, 0.95 + 0.3 * Ground.Random(i, 6, 473), i);
        }
        for (int k = 1; k < 260; k++)
        {
            double a = k * 2.399963, r = 40 + 5.2 * Math.Sqrt(k), w = QuietWest + r * Math.Cos(a), n = QuietNorth + r * Math.Sin(a);
            if (Ground.Random(k, 7, 473) < 0.55 || !Free(w, n, 1.5, 10)) continue;
            Stone(w, n, 0.35 + 0.75 * Ground.Random(k, 8, 473), 100 + k);
        }
        double u = Up(QuietWest, QuietNorth);
        p.Put("Chair2", QuietWest, QuietNorth, u, 40);
        p.Room.Add((QuietWest, QuietNorth, 6));
        p.Say("Quiet1", QuietWest + 2.4, QuietNorth + 1.2, Up(QuietWest + 2.4, QuietNorth + 1.2));
        p.Say("Quiet2", QuietWest - 21, QuietNorth - 14, Up(QuietWest - 21, QuietNorth - 14));
        // Some of them stand close together, with their backs to everybody.
        {
            const double gw = QuietWest + 40, gn = QuietNorth - 44;
            for (int i = 0; i < 10; i++)
            {
                double a = Math.Atan2(gn - QuietNorth, gw - QuietWest) + (i + 1) * 2 * Math.PI / 11.8, w = gw + 2.9 * Math.Cos(a), n = gn + 2.9 * Math.Sin(a);
                p.Copies.Add(new Copy { Shape = i % 4, X = X(n), Z = Z(w), Y = Up(w, n) - 0.3, Turn = 50 * i, Tilt = 3, Size = 0.95 + 0.12 * (i % 3) });
            }
            p.Room.Add((gw, gn, 6)); p.Gold(InRegions + 12, gw, gn, Up(gw, gn));
        }
        return p;
    }
}
