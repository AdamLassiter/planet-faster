using System;
using System.Collections.Generic;

namespace LockedMoon;

/// <summary>The tunnels under Lowgate, from the gate in the cliff down to the chamber. The space inside is one shape, made of runs that join.
/// The engine's ground only has a hole where the tunnel begins; the rest lies below it. Only maths.</summary>
public static class Mine
{
    public class Run
    {
        public string Name;
        /// <summary>The middle of the floor in metres west, north and up, half the width, and the height.</summary>
        public (double west, double north, double up, double half, double high)[] Points;
        /// <summary>From 0, bare rock, to 1, flesh, at its first and last point.</summary>
        public double SoftFrom, SoftTo;
        public bool Pipes, Frames;
        /// <summary>The number on the lamps along it, as in <see cref="Waymarks"/>, or 0.</summary>
        public int Lamps;

        public double Length { get { double l = 0; for (int i = 1; i < Points.Length; i++) l += Step(i); return l; } }
        double Step(int i) => Math.Sqrt(Math.Pow(Points[i].west - Points[i - 1].west, 2) + Math.Pow(Points[i].north - Points[i - 1].north, 2));

        /// <summary>A place some metres along it, and the direction there.</summary>
        public (double west, double north, double up, double half, double high) At(double metres, out double dw, out double dn)
        {
            for (int i = 1; ; i++)
            {
                double l = Step(i);
                if (metres > l && i < Points.Length - 1) { metres -= l; continue; }
                double t = Math.Max(0, Math.Min(1, metres / l));
                var a = Points[i - 1]; var b = Points[i];
                dw = (b.west - a.west) / l; dn = (b.north - a.north) / l;
                return (a.west + (b.west - a.west) * t, a.north + (b.north - a.north) * t, a.up + (b.up - a.up) * t, a.half + (b.half - a.half) * t, a.high + (b.high - a.high) * t);
            }
        }
    }

    /// <summary>Something that closes the way until the moon is warm enough.</summary>
    public class Gate { public int Number; public bool Steel; public double Opens, West, North, Up, Half, High, DirWest, DirNorth; }

    /// <summary>Where the tunnel begins, at the foot of the cliff.</summary>
    public const double GateWest = -351, GateNorth = -352, GateUp = 174.2;
    /// <summary>The way to it from the town.</summary>
    static readonly (double west, double north, double up)[] Approach = { (-341, -330, 173.8), (-350, -343, 174.1), (GateWest, GateNorth, GateUp) };

    public static readonly Run[] Runs =
    {
        new Run { Name = "Adit", Pipes = true, Frames = true, Lamps = 1, Points = new (double, double, double, double, double)[] { (GateWest, GateNorth, GateUp, 2.7, 4.6), (-352.0, -374.0, 173.4, 2.6, 4.5), (-346, -398, 172, 2.8, 4.6), (-352, -424, 170.5, 2.7, 4.5), (-356, -441, 169.5, 3.4, 5) } },
        new Run { Name = "Shift hall", Points = new (double, double, double, double, double)[] { (-353.0, -445.0, 169.5, 8.5, 6.8), (-360, -451, 169.5, 8.5, 6.8) } },
        new Run { Name = "Way to the stores", Lamps = 1, Points = new (double, double, double, double, double)[] { (-346.0, -398.0, 172.0, 2.1, 3.8), (-330, -402, 172, 2.0, 3.6), (-322, -404, 172, 2.4, 3.8) } },
        new Run { Name = "Stores", Points = new (double, double, double, double, double)[] { (-317.0, -405.0, 172.0, 5.5, 5), (-311, -407, 172, 5.5, 5) } },
        new Run { Name = "Way to the canteen", Lamps = 1, Points = new (double, double, double, double, double)[] { (-350.0, -450.0, 169.5, 2.2, 3.8), (-334, -455, 169.5, 2.1, 3.7), (-326, -457, 169.5, 2.4, 3.8) } },
        new Run { Name = "Canteen", Points = new (double, double, double, double, double)[] { (-321.0, -458.0, 169.5, 6.5, 5.2), (-311, -461, 169.5, 6.5, 5.2) } },
        new Run { Name = "Way to the shaft", Pipes = true, Frames = true, Lamps = 1, Points = new (double, double, double, double, double)[] { (-360.0, -452.0, 169.5, 2.6, 4.4), (-376, -461, 168.8, 2.5, 4.3), (-388, -465, 168.5, 2.8, 4.6) } },
        new Run { Name = "Winding room", Points = new (double, double, double, double, double)[] { (-394.0, -466.0, 168.5, 8, 9), (-396, -467, 168.5, 8, 9) } },
        new Run { Name = "Decline", Pipes = true, Lamps = 1, SoftTo = 0.25, Points = new (double, double, double, double, double)[] { (-356.0, -452.0, 169.5, 2.7, 4.5), (-352, -470, 167.5, 2.6, 4.4), (-341, -498, 160, 2.6, 4.4), (-349, -526, 151.5, 2.7, 4.5), (-374, -542, 144.5, 2.6, 4.4), (-396, -526, 138.5, 2.8, 4.6), (-401, -500, 135, 2.8, 4.8), (-396, -478, 134, 3.2, 5) } },
        new Run { Name = "Foot of the shaft", SoftFrom = 0.25, SoftTo = 0.25, Points = new (double, double, double, double, double)[] { (-393.0, -466.0, 134.0, 8.5, 7), (-398, -470, 134, 8.5, 7) } },
        new Run { Name = "Last heading", Frames = true, SoftFrom = 0.2, SoftTo = 0.1, Points = new (double, double, double, double, double)[] { (-394.0, -462.0, 134.0, 2.2, 3.8), (-406, -446, 134, 2.1, 3.7), (-419, -438, 134, 2.1, 3.7), (-425, -436, 134, 4.5, 4.6), (-428, -435, 134, 4.5, 4.6) } },
        new Run { Name = "Soft level", Lamps = 4, SoftFrom = 0.3, SoftTo = 1, Points = new (double, double, double, double, double)[] { (-402.0, -474.0, 134.0, 2.9, 4.8), (-419, -487, 132, 2.8, 4.7), (-436, -503, 128.5, 3, 4.9), (-447, -524, 125, 3.1, 5), (-441, -548, 121.5, 3, 5), (-452, -572, 117.5, 3.1, 5.2), (-460, -590, 114.6, 4.5, 6.5) } },
        new Run { Name = "Pocket", SoftFrom = 0.9, SoftTo = 1, Lamps = 4, Points = new (double, double, double, double, double)[] { (-441.0, -548.0, 121.5, 2.1, 3.7), (-427, -556, 121.3, 2, 3.6), (-419, -559, 121.2, 5, 4.6), (-416, -560, 121.2, 5, 4.6) } },
        new Run { Name = "Chamber", SoftFrom = 1, SoftTo = 1, Points = new (double, double, double, double, double)[] { (-469.0, -613.0, 114.0, 29.0, 23.0), (-473, -619, 114, 29, 23) } },
    };

    public const double HeartWest = -471, HeartNorth = -616, HeartUp = 125.5, ChamberUp = 114;

    /// <summary>The shaft between the winding room and the level below. A grating lies over it.</summary>
    public const double ShaftWest = -396, ShaftNorth = -467, ShaftHalf = 3.1, ShaftTop = 168.5, ShaftFoot = 134;

    public static readonly Gate[] Gates = { Close(0, "Decline", 14, true, Stages.Rain), Close(1, "Soft level", 16, false, Stages.Eye), Close(2, "Soft level", 118, false, Stages.Loosened) };

    /// <summary>The game's shut door is this much larger here, to fill the tunnel.</summary>
    public const double GateSize = 1.2;

    static Gate Close(int number, string run, double metres, bool steel, double opens)
    {
        var p = Find(run).At(metres, out double dw, out double dn);
        return new Gate { Number = number, Steel = steel, Opens = opens, West = p.west, North = p.north, Up = p.up, Half = p.half, High = p.high, DirWest = dw, DirNorth = dn };
    }

    public static Run Find(string name) => Array.Find(Runs, r => r.Name == name) ?? throw new InvalidOperationException(name);

    struct Part { public double Aw, An, Au, Bw, Bn, Bu, HalfA, HalfB, HighA, HighB, SoftA, SoftB, Along; public double LowW, HighW, LowN, HighN, LowU, HighU; }

    static readonly Part[] Parts = Cut();
    const double Reach = 6;
    static double _lowW = 1e9, _highW = -1e9, _lowN = 1e9, _highN = -1e9;

    static Part[] Cut()
    {
        var all = new List<Part>();
        foreach (var run in Runs)
        {
            double length = run.Length, along = 0;
            for (int i = 1; i < run.Points.Length; i++)
            {
                var a = run.Points[i - 1]; var b = run.Points[i];
                double step = Math.Sqrt((a.west - b.west) * (a.west - b.west) + (a.north - b.north) * (a.north - b.north)), most = Math.Max(a.half, b.half) + Reach;
                var p = new Part
                {
                    Aw = a.west, An = a.north, Au = a.up, Bw = b.west, Bn = b.north, Bu = b.up, HalfA = a.half, HalfB = b.half, HighA = a.high, HighB = b.high, Along = along,
                    SoftA = run.SoftFrom + (run.SoftTo - run.SoftFrom) * along / length, SoftB = run.SoftFrom + (run.SoftTo - run.SoftFrom) * (along + step) / length,
                    LowW = Math.Min(a.west, b.west) - most, HighW = Math.Max(a.west, b.west) + most, LowN = Math.Min(a.north, b.north) - most, HighN = Math.Max(a.north, b.north) + most,
                    LowU = Math.Min(a.up, b.up) - 3, HighU = Math.Max(a.up, b.up) + Math.Max(a.high, b.high) + 3,
                };
                all.Add(p);
                along += step;
            }
        }
        return all.ToArray();
    }

    static Mine()
    {
        foreach (var p in Parts) { _lowW = Math.Min(_lowW, p.LowW); _highW = Math.Max(_highW, p.HighW); _lowN = Math.Min(_lowN, p.LowN); _highN = Math.Max(_highN, p.HighN); }
    }

    static double Along(in Part p, double w, double n)
    {
        double dw = p.Bw - p.Aw, dn = p.Bn - p.An;
        return Math.Max(0, Math.Min(1, ((w - p.Aw) * dw + (n - p.An) * dn) / (dw * dw + dn * dn)));
    }

    static double Beyond(in Part p, double w, double n, out double t)
    {
        t = Along(p, w, n);
        double x = w - p.Aw - t * (p.Bw - p.Aw), y = n - p.An - t * (p.Bn - p.An);
        return Math.Sqrt(x * x + y * y) - p.HalfA - t * (p.HalfB - p.HalfA);
    }

    /// <summary>Metres past the gate, into the cliff.</summary>
    static double Past(double west, double north)
    {
        var a = Runs[0].Points[0]; var b = Runs[0].Points[1];
        double dw = b.west - a.west, dn = b.north - a.north, l = Math.Sqrt(dw * dw + dn * dn);
        return ((west - a.west) * dw + (north - a.north) * dn) / l;
    }

    /// <summary>How far a place on the map is from the nearest tunnel's wall. Negative above a tunnel, and large far away.</summary>
    public static double Beside(double west, double north)
    {
        double least = 1e9;
        if (west < _lowW || west > _highW || north < _lowN || north > _highN) return least;
        foreach (var p in Parts) if (west > p.LowW && west < p.HighW && north > p.LowN && north < p.HighN) least = Math.Min(least, Beyond(p, west, north, out _));
        return least;
    }

    /// <summary>The ground with the open way to the gate, as it is seen from above.</summary>
    public static double Open(double x, double z, double height)
    {
        double west = z - Ground.CentreZ, north = x - Ground.CentreX;
        if (Math.Abs(west - GateWest) > 40 || Math.Abs(north - GateNorth) > 40) return height;
        double past = Past(west, north);
        if (past > 0.4)
        {
            // A ledge on top of the front, or the hole for the tunnel would reach up the whole cliff.
            var g = Runs[0].Points[0]; var h = Runs[0].Points[1];
            double lw = h.west - g.west, ln = h.north - g.north, side = Math.Abs(((west - GateWest) * ln - (north - GateNorth) * lw) / Math.Sqrt(lw * lw + ln * ln)), ledge = GateUp + 6.7;
            if (past < 6 && height > ledge) height = Math.Min(height, ledge + (height - ledge) * Math.Max(Ground.Smooth((past - 2.6) / 3), Ground.Smooth((side - 6) / 4)));
            return height;
        }
        for (int i = 1; i < Approach.Length; i++)
        {
            var a = Approach[i - 1]; var b = Approach[i];
            double dw = b.west - a.west, dn = b.north - a.north, t = Math.Max(0, Math.Min(1, ((west - a.west) * dw + (north - a.north) * dn) / (dw * dw + dn * dn))), w = west - a.west - t * dw, n = north - a.north - t * dn;
            double floor = a.up + t * (b.up - a.up), beyond = Math.Sqrt(w * w + n * n) - 3.6 + 0.8 * Math.Min(0, Ground.Noise(x / 4, z / 4, 300));
            if (height > floor) height = Math.Min(height, floor + (height - floor) * Ground.Smooth(beyond / 6));
        }
        return height;
    }

    /// <summary>Whether a square of the height map has to be left out, because the tunnel begins there. The corner is its lowest x and z.</summary>
    public static bool Hole(double x, double z, double step)
    {
        double west = z - Ground.CentreZ, north = x - Ground.CentreX;
        if (west < _lowW || west > _highW || north < _lowN || north > _highN) return false;
        double low = double.MaxValue, high = double.MinValue;
        for (int i = 0; i < 4; i++) { double h = Edits.Height(x + (i & 1) * step, z + (i >> 1) * step); low = Math.Min(low, h); high = Math.Max(high, h); }
        for (int i = 0; i < 4; i++)
        {
            double w = west + (i >> 1) * step, n = north + (i & 1) * step;
            if (Past(w, n) < 0.05 && n > GateNorth - 6) continue;
            for (double up = low; up <= high + 0.4; up += 0.4) if (Air(w, n, up, out _) < 0.1) return true;
        }
        return false;
    }

    /// <summary>All of them, as the number of the square along x and along z.</summary>
    public static List<(int i, int j)> Holes()
    {
        const double step = Ground.Size / (double)(Ground.Points - 1);
        var all = new List<(int, int)>();
        for (int j = (int)((Ground.CentreZ + _lowW - Ground.MinZ) / step); j * step + Ground.MinZ < Ground.CentreZ + _highW; j++)
            for (int i = (int)((Ground.CentreX + _lowN - Ground.MinX) / step); i * step + Ground.MinX < Ground.CentreX + _highN; i++)
                if (Beside(Ground.MinZ + j * step - Ground.CentreZ, Ground.MinX + i * step - Ground.CentreX) < 2 && Hole(Ground.MinX + i * step, Ground.MinZ + j * step, step)) all.Add((i, j));
        return all;
    }

    /// <summary>Smooth noise in space from -1 to 1.</summary>
    internal static double Noise(double x, double y, double z, int seed)
    {
        double fy = Math.Floor(y), v = Ground.Smooth(y - fy);
        int j = (int)fy;
        double a = Ground.Noise(x, z, unchecked(seed + j * 7919)), b = Ground.Noise(x, z, unchecked(seed + (j + 1) * 7919));
        return a + (b - a) * v;
    }

    static double Blend(double a, double b, double k) { double h = Math.Max(0, k - Math.Abs(a - b)) / k; return Math.Min(a, b) - h * h * k / 4; }

    /// <summary>Metres to the wall, roughly: negative inside. And how much of it is flesh there.</summary>
    public static double Air(double west, double north, double up, out double soft)
    {
        double air = 1e3, weight = 0;
        soft = 0;
        if (west < _lowW || west > _highW || north < _lowN || north > _highN) return air;
        double fold = 0;
        foreach (var p in Parts)
        {
            if (west < p.LowW || west > p.HighW || north < p.LowN || north > p.HighN || up < p.LowU || up > p.HighU) continue;
            Beyond(p, west, north, out double t);
            double half = p.HalfA + t * (p.HalfB - p.HalfA), high = p.HighA + t * (p.HighB - p.HighA), floor = p.Au + t * (p.Bu - p.Au), x = west - p.Aw - t * (p.Bw - p.Aw), y = north - p.An - t * (p.Bn - p.An);
            // Upright walls, and a vault over them.
            double spring = Math.Max(high > 15 ? 3 : 1.7, high - half), squash = half / (high - spring), over = squash * Math.Max(0, up - floor - spring);
            double wall = Math.Sqrt(x * x + y * y + over * over) - half, below = floor - up, s = p.SoftA + t * (p.SoftB - p.SoftA);
            double round = 0.5 + 1.3 * s, d = -Blend(-wall, -below, round);
            double near = 1 / (0.05 + Math.Max(0, d + 1) * Math.Max(0, d + 1));
            soft += s * near; weight += near;
            if (d < air) fold = Math.Sin((p.Along + t * Math.Sqrt((p.Bw - p.Aw) * (p.Bw - p.Aw) + (p.Bn - p.An) * (p.Bn - p.An))) * 1.7) * Math.Min(1, Math.Max(0, up - floor) / 1.2) * (half > 20 ? 0 : 1);
            air = air > 900 ? d : Blend(air, d, 1.4);
        }
        if (weight > 0) soft /= weight;
        double w = west - ShaftWest, n = north - ShaftNorth;
        if (up > ShaftFoot + 1 && up < ShaftTop + 1 && Math.Abs(w) < 9 && Math.Abs(n) < 9) air = Blend(air, Math.Sqrt(w * w + n * n) - ShaftHalf, 0.8);
        if (air > 4 || air < -4) return air;
        // The floor stays easy to walk on, and only the walls are rough.
        double rock = 0.42 * Noise(west / 2.3, up / 2.1, north / 2.3, 310) + 0.2 * Noise(west / 0.95, up / 0.9, north / 0.95, 320);
        double flesh = 0.3 * fold + 0.45 * Noise(west / 3.1, up / 1.8, north / 3.1, 330) + 0.12 * Noise(west / 1.1, up / 1.0, north / 1.1, 335);
        double steady = Floor(west, north, up);
        return air + (rock * (1 - soft) + flesh * soft) * (0.16 + 0.84 * steady);
    }

    /// <summary>From 0 at a floor to 1 a metre above it.</summary>
    static double Floor(double west, double north, double up)
    {
        double least = 1;
        foreach (var p in Parts)
        {
            if (west < p.LowW || west > p.HighW || north < p.LowN || north > p.HighN || up < p.LowU || up > p.HighU) continue;
            if (Beyond(p, west, north, out double t) < 0.6) least = Math.Min(least, Ground.Smooth(Math.Abs(up - p.Au - t * (p.Bu - p.Au)) / 1.1));
        }
        return least;
    }

    /// <summary>Whether somebody there is under ground.</summary>
    public static bool Inside(double x, double y, double z)
    {
        double west = z - Ground.CentreZ, north = x - Ground.CentreX;
        if (west < _lowW || west > _highW || north < _lowN || north > _highN || Past(west, north) < 1 && north > GateNorth - 6) return false;
        return Air(west, north, y + 1, out _) < 0.8;
    }

    /// <summary>How dark it is there because of the rock above: 0 outside, 1 some way behind the gate.</summary>
    public static double Depth(double x, double y, double z)
    {
        double west = z - Ground.CentreZ, north = x - Ground.CentreX;
        if (Beside(west, north) > 0.6 || Air(west, north, y, out _) > 0.6) return 0;
        double past = Past(west, north);
        // Only the first tunnel has a way out.
        return north < GateNorth - 40 ? 1 : Ground.Smooth((past - 1) / 14);
    }

    /// <summary>How soft the walls are around a place. 0 also outside.</summary>
    public static double Softness(double x, double y, double z) { Air(z - Ground.CentreZ, x - Ground.CentreX, y + 1, out double soft); return soft; }

    /// <summary>A piece of the walls: rock, and flesh that lies over it. Where flesh ends it dips under the rock. "Skin" has its points.</summary>
    public struct Piece { public float[] Points, Normals, Skin; public int[] Rock, Flesh; }

    const double Cell = 0.62;
    const int Block = 32;

    /// <summary>The walls, floors and ceilings, seen from inside, in world coordinates. This takes a moment.</summary>
    public static List<Piece> Walls()
    {
        var all = new List<Piece>();
        double lowU = 1e9, highU = -1e9;
        foreach (var p in Parts) { lowU = Math.Min(lowU, p.LowU); highU = Math.Max(highU, p.HighU); }
        const double size = Block * Cell;
        for (double w = _lowW; w < _highW; w += size)
            for (double n = _lowN; n < _highN; n += size)
                for (double u = lowU; u < highU; u += size)
                {
                    bool any = false;
                    foreach (var p in Parts) any |= w - Cell < p.HighW && w + size > p.LowW && n - Cell < p.HighN && n + size > p.LowN && u - Cell < p.HighU && u + size > p.LowU;
                    any |= Math.Abs(w + size / 2 - ShaftWest) < size / 2 + ShaftHalf + 1 && Math.Abs(n + size / 2 - ShaftNorth) < size / 2 + ShaftHalf + 1 && u < ShaftTop && u + size > ShaftFoot;
                    if (!any) continue;
                    var piece = Net(w, n, u);
                    if (piece.Points.Length > 0) all.Add(piece);
                }
        return all;
    }

    /// <summary>One point in each cell that the wall passes through, and a face across each edge that it cuts.</summary>
    static Piece Net(double west, double north, double up)
    {
        const int m = Block + 2; // one more on each side, so that neighbours fit together
        var d = new double[m * m * m]; var s = new float[m * m * m]; var way = new bool[m * m * m];
        for (int i = 0; i < m; i++) for (int j = 0; j < m; j++) for (int k = 0; k < m; k++)
        {
            double w = west + (i - 1) * Cell, n = north + (j - 1) * Cell, v = Air(w, n, up + (k - 1) * Cell, out double soft);
            // Nothing in front of the gate. The way out has no wall across it: that could be passed only from outside.
            if (Past(w, n) < -0.3 && n > GateNorth - 8) { way[(i * m + j) * m + k] = v < 0.6; v = 5; }
            d[(i * m + j) * m + k] = v; s[(i * m + j) * m + k] = (float)soft;
        }
        var points = new List<float>(); var normals = new List<float>(); var softs = new List<float>();
        var index = new int[m * m * m];
        for (int i = 0; i < m - 1; i++) for (int j = 0; j < m - 1; j++) for (int k = 0; k < m - 1; k++)
        {
            int at = (i * m + j) * m + k, inside = 0, cuts = 0;
            index[at] = -1;
            double a = 0, b = 0, c = 0, gi = 0, gj = 0, gk = 0;
            for (int q = 0; q < 8; q++)
            {
                double v = d[((i + (q & 1)) * m + j + (q >> 1 & 1)) * m + k + (q >> 2)];
                if (v < 0) inside++;
                gi += (q & 1) == 1 ? v : -v; gj += (q >> 1 & 1) == 1 ? v : -v; gk += q >> 2 == 1 ? v : -v;
            }
            if (inside == 0 || inside == 8) continue;
            for (int q = 0; q < 8; q++)
                for (int axis = 0; axis < 3; axis++)
                {
                    if ((q >> axis & 1) == 1) continue;
                    int o = q | 1 << axis;
                    double v = d[((i + (q & 1)) * m + j + (q >> 1 & 1)) * m + k + (q >> 2)], x = d[((i + (o & 1)) * m + j + (o >> 1 & 1)) * m + k + (o >> 2)];
                    if (v < 0 == x < 0) continue;
                    double t = v / (v - x);
                    a += (q & 1) + (axis == 0 ? t : 0); b += (q >> 1 & 1) + (axis == 1 ? t : 0); c += (q >> 2) + (axis == 2 ? t : 0);
                    cuts++;
                }
            index[at] = points.Count / 3;
            // North is x, up is y, west is z.
            points.Add((float)(Ground.CentreX + north + (j - 1 + b / cuts) * Cell)); points.Add((float)(up + (k - 1 + c / cuts) * Cell)); points.Add((float)(Ground.CentreZ + west + (i - 1 + a / cuts) * Cell));
            double g = -Math.Sqrt(gi * gi + gj * gj + gk * gk) - 1e-9;
            normals.Add((float)(gj / g)); normals.Add((float)(gk / g)); normals.Add((float)(gi / g));
            softs.Add(s[at]);
        }
        // Flesh begins in patches, and there are more and more of them.
        var skin = new float[points.Count]; var much = new double[softs.Count];
        for (int p = 0; p < much.Length; p++)
        {
            double x = points[p * 3], y = points[p * 3 + 1], z = points[p * 3 + 2];
            much[p] = (softs[p] > 0.98 ? 1.5 : softs[p] + 0.55 * Noise(x / 2.6, y / 2.2, z / 2.6, 340)) - 0.62;
            for (int c = 0; c < 3; c++) skin[p * 3 + c] = points[p * 3 + c] + normals[p * 3 + c] * (float)Math.Max(-0.3, Math.Min(0.16, much[p] * 1.6));
        }
        var rock = new List<int>(); var flesh = new List<int>();
        int[] step = { m * m, m, 1 };
        for (int i = 1; i < m - 1; i++) for (int j = 1; j < m - 1; j++) for (int k = 1; k < m - 1; k++)
        {
            int at = (i * m + j) * m + k;
            for (int axis = 0; axis < 3; axis++)
            {
                bool here = d[at] < 0;
                if (here == d[at + step[axis]] < 0 || way[at] || way[at + step[axis]]) continue;
                int u = step[(axis + 1) % 3], v = step[(axis + 2) % 3], p = index[at], q = index[at - u], r = index[at - u - v], o = index[at - v];
                if (p < 0 || q < 0 || r < 0 || o < 0) continue;
                double least = Math.Min(Math.Min(much[p], much[q]), Math.Min(much[r], much[o])), most = Math.Max(Math.Max(much[p], much[q]), Math.Max(much[r], much[o]));
                if (least < 0.03) Quad(rock, p, q, r, o, here);
                if (most > 0) Quad(flesh, p, q, r, o, here);
            }
        }
        return new Piece { Points = points.ToArray(), Normals = normals.ToArray(), Skin = skin, Rock = rock.ToArray(), Flesh = flesh.ToArray() };

        static void Quad(List<int> to, int p, int q, int r, int o, bool flip) => to.AddRange(flip ? new[] { p, r, q, p, o, r } : new[] { p, q, r, p, r, o });
    }

    /// <summary>What closes a soft tunnel: folds that meet in the middle. From 0, closed, to 1, open. Around the middle of its foot; sideways is x, and z leads inwards.</summary>
    public static Shapes.Shape Folds(double half, double high, double open)
    {
        const int around = 40, rings = 9;
        var points = new float[(rings + 1) * around * 2 * 3]; var triangles = new List<int>();
        for (int face = 0; face < 2; face++)
            for (int ring = 0; ring <= rings; ring++)
                for (int i = 0; i < around; i++)
                {
                    double a = 2 * Math.PI * i / around, t = (double)ring / rings, gap = 0.03 + open * (0.86 + 0.05 * Math.Sin(a * 5)), r = gap + (1.45 - gap) * t;
                    double fold = Math.Sin(a * 9 + 2.2 * t + 0.7 * Math.Sin(a * 2)), bulge = (0.75 * Math.Sin(Math.PI * Math.Min(1, t * 1.05)) + 0.1 + 0.13 * fold * (0.4 + t)) * (1 - 0.35 * open);
                    int at = (face * (rings + 1) * around + ring * around + i) * 3;
                    points[at] = (float)(half * r * Math.Cos(a) * (1 + 0.03 * fold)); points[at + 1] = (float)(high * 0.48 + high * 0.54 * r * Math.Sin(a) * (1 + 0.03 * fold)); points[at + 2] = (float)((face == 0 ? -1 : 1) * bulge);
                }
        for (int face = 0; face < 2; face++)
            for (int ring = 0; ring < rings; ring++)
                for (int i = 0; i < around; i++)
                {
                    int b0 = face * (rings + 1) * around + ring * around, a = b0 + i, b = b0 + (i + 1) % around, c = b + around, d = a + around;
                    triangles.AddRange(face == 0 ? new[] { a, c, b, a, d, c } : new[] { a, b, c, a, c, d });
                }
        return new Shapes.Shape { Points = points, Triangles = triangles.ToArray() };
    }

    /// <summary>What hangs in the middle of the chamber, around its own middle.</summary>
    public static Shapes.Shape Heart()
    {
        const int rings = 26, sides = 34;
        var points = new float[(rings + 1) * sides * 3];
        for (int i = 0; i <= rings; i++)
            for (int j = 0; j < sides; j++)
            {
                double t = Math.PI * i / rings, a = 2 * Math.PI * j / sides, x = Math.Sin(t) * Math.Cos(a), y = -Math.Cos(t), z = Math.Sin(t) * Math.Sin(a);
                double r = 4.3 * (1 + 0.16 * Noise(x * 1.7 + 3, y * 1.7, z * 1.7 + 5, 360) + 0.07 * Noise(x * 4.5, y * 4.5, z * 4.5, 361)) * (1 - 0.12 * Math.Max(0, -y));
                int at = (i * sides + j) * 3;
                points[at] = (float)(r * x * 0.92); points[at + 1] = (float)(r * y * 1.25); points[at + 2] = (float)(r * z * 0.85);
            }
        var triangles = new List<int>();
        for (int i = 0; i < rings; i++)
            for (int j = 0; j < sides; j++) { int a = i * sides + j, b = i * sides + (j + 1) % sides, c = b + sides, d = a + sides; triangles.AddRange(new[] { a, d, c, a, c, b }); }
        return new Shapes.Shape { Points = points, Triangles = triangles.ToArray() };
    }

    /// <summary>What it hangs from: strands to the walls and the ceiling, in world coordinates.</summary>
    public static List<Shapes.Shape> Strands()
    {
        var all = new List<Shapes.Shape>();
        for (int k = 0; k < 13; k++)
        {
            double a = 2 * Math.PI * (k + 0.6 * Ground.Random(k, 1, 365)) / 13 * 2, rise = k < 7 ? 0.75 + 0.5 * Ground.Random(k, 2, 365) : -0.1 + 0.3 * Ground.Random(k, 2, 365), dw = Math.Cos(a) * Math.Cos(rise), dn = Math.Sin(a) * Math.Cos(rise), du = Math.Sin(rise), far = 3;
            while (far < 40 && Air(HeartWest + dw * far, HeartNorth + dn * far, HeartUp + du * far, out _) < 0.5) far += 0.5;
            far += 1.5;
            const int parts = 14;
            var line = new double[parts + 1][]; var wide = new double[parts + 1];
            for (int i = 0; i <= parts; i++)
            {
                double t = (double)i / parts, r = 2.6 + (far + 1.5 - 2.6) * t, sag = (k < 7 ? 1.2 : 2.4) * Math.Sin(Math.PI * t), sway = 1.3 * Math.Sin(Math.PI * t) * Math.Sin(t * 5 + k);
                line[i] = new[] { Ground.CentreX + HeartNorth + dn * r + dw * sway, HeartUp + du * r - sag, Ground.CentreZ + HeartWest + dw * r - dn * sway };
                wide[i] = (0.3 + 0.5 * Ground.Random(k, 3, 365)) * (0.65 + 1.5 * Math.Pow(Math.Abs(2 * t - 1), 3));
            }
            all.Add(Shapes.Tube(line, wide, 9, 370 + k, 0.2));
        }
        return all;
    }

    /// <summary>Lamps on the walls: where, and whose.</summary>
    public static IEnumerable<(double west, double north, double up, int crew)> Lamps()
    {
        foreach (var run in Runs)
        {
            if (run.Lamps == 0) continue;
            int side = 1;
            for (double m = 5; m < run.Length - 2; m += run.Lamps == 4 ? 11 : 13, side = -side)
            {
                var p = run.At(m, out double dw, out double dn);
                bool any = false;
                foreach (var gate in Gates) any |= Math.Abs(gate.West - p.west) + Math.Abs(gate.North - p.north) < 5 && Math.Abs(gate.Up - p.up) < 5;
                if (any) continue;
                double off = side * (p.half - 0.55);
                yield return (p.west - dn * off, p.north + dw * off, p.up + (run.Lamps == 4 ? 1.1 : 2.6), run.Lamps);
            }
        }
        foreach (var (w, n, u) in new[] { (-356.0, -448.0, 174.6), (-314.0, -406.0, 175.6), (-316.0, -459.5, 173.2), (-395.0, -466.5, 174.6), (-400.0, -464.0, 138.5), (-426.0, -435.5, 137.2) }) yield return (w, n, u, 1);
    }
}
