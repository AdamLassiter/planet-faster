using System;
using System.Collections.Generic;

namespace LockedMoon;

/// <summary>What lies and grows on the ground everywhere: stones, crusts, frost, puddles, grass and small lights. It is worked out a square at a time around whoever walks there.
/// The same for everybody, and never saved. Only maths; <see cref="CoverScene"/> shows it.</summary>
public static class Cover
{
    public enum Kind { Pebble, Shard, Crust, Needle, Drift, Stalk, Cap, Puddle, Grass, LowFern, Fern, Leaves, Bloom, Blossom, Coral }
    public enum Look { Stone, Dark, Sulfur, Frost, Dry, Glow, Water }
    /// <summary>From here on, kinds are plants of the game.</summary>
    public const Kind FirstPlant = Kind.Grass;
    public const double Tile = 20;

    public struct Item
    {
        public Kind Kind;
        public double X, Y, Z, Turn, Size;
        /// <summary>How the ground slopes there.</summary>
        public double SlopeX, SlopeZ;
        public int Seed;
        /// <summary>When it is there, by the terraformation index. 0 for from the start, and for ever.</summary>
        public double From, Until;
        public bool There(double index) => index >= From && (Until <= 0 || index < Until);
    }

    static readonly int[] Most = { 120, 44, 24, 46, 26, 34, 44, 18, 44, 13, 6, 3, 16, 16, 12 };

    public static string Model(Kind kind) => "Nature_" + kind;

    static double Hat(double v, double from, double to) => Ground.Smooth((v - from) / (to - from));

    /// <summary>How much of a kind there is at a place, from 0 to 1. The slope is its rise per metre.</summary>
    public static double Much(Kind kind, double west, double north, double slope)
    {
        double patch(double size, int seed) => Ground.Smooth(0.5 + 1.1 * Ground.Noise(west / size, north / size, seed));
        double flat = 1 - Hat(slope, 0.35, 0.7), green = Plants.Moss(west, north, false) * flat;
        switch (kind)
        {
            // Stones gather at the foot of slopes.
            case Kind.Pebble: return 0.16 + 0.65 * patch(14, 901) * patch(60, 902) + 0.35 * Hat(slope, 0.12, 0.3) * (1 - Hat(slope, 0.6, 1));
            case Kind.Shard: return Hat(west, 330, 800) * patch(17, 903) * flat;
            case Kind.Crust: return Hat(west, 480, 900) * Hat(patch(38, 904), 0.45, 0.9) * flat;
            case Kind.Needle: return Hat(-west, 300, 750) * Hat(patch(19, 905), 0.3, 0.9);
            case Kind.Drift: return Hat(-west, 220, 600) * Hat(patch(33, 906), 0.4, 0.9) * (1 - Hat(slope, 0.2, 0.4));
            case Kind.Stalk: return (1 - Hat(Math.Abs(west), 380, 620)) * Hat(patch(27, 907), 0.35, 0.9) * flat;
            // Life begins where there is no light.
            case Kind.Cap: return Hat(-west, 60, 420) * Hat(patch(23, 908), 0.4, 0.85);
            case Kind.Puddle: return (1 - Hat(slope, 0.05, 0.13)) * Hat(patch(30, 909), 0.4, 0.8) * (1 - Hat(Math.Abs(west), 600, 900));
            case Kind.Grass: return green * (0.15 + 0.85 * Hat(patch(21, 910), 0.2, 0.75));
            case Kind.LowFern: return green * Hat(patch(16, 911), 0.4, 0.9);
            case Kind.Fern: return green * Hat(patch(24, 912), 0.5, 0.95);
            case Kind.Leaves: return green * Hat(patch(26, 913), 0.5, 0.95);
            case Kind.Bloom: return green * Hat(patch(18, 914), 0.45, 0.9);
            case Kind.Blossom: return green * Hat(patch(18, 915), 0.45, 0.9);
            default: return 0; // corals only grow by the water
        }
    }

    /// <summary>When the first and the last of a kind come, and when they go.</summary>
    public static (double first, double last, double goes, double gone) Times(Kind kind) => kind switch
    {
        Kind.Needle => (0, 0, Stages.Rain, Stages.Life),
        Kind.Drift => (0, 0, Stages.Thaw, Stages.Eye),
        Kind.Stalk => (0, 0, Stages.Eye, Stages.Life),
        Kind.Crust => (0, 0, Stages.Loosened, Stages.Complete * 2),
        Kind.Cap => (Stages.FirstStir, Stages.Loosened, 0, 0),
        Kind.Puddle => (Stages.Thaw, Stages.Rain * 2, 0, 0),
        Kind.Grass => (Stages.Rain, Stages.Breathable, 0, 0),
        Kind.LowFern => (Stages.Rain * 2, Stages.Life, 0, 0),
        Kind.Fern => (Stages.Rain * 4, Stages.Life, 0, 0),
        Kind.Leaves => (Stages.Eye, Stages.Life, 0, 0),
        Kind.Bloom => (Stages.Eye, Stages.Complete, 0, 0),
        Kind.Blossom => (Stages.Loosened, Stages.Complete, 0, 0),
        Kind.Coral => (Stages.Eye, Stages.Life, 0, 0),
        _ => (0, 0, 0, 0),
    };

    static double Between(double a, double b, double t) => a * Math.Pow(b / a, t);

    /// <summary>All that will ever be in one square. The numbers count squares from the landing place, to the west and to the north.</summary>
    public static List<Item> Of(int i, int j)
    {
        var all = new List<Item>();
        double middleWest = (i + 0.5) * Tile, middleNorth = (j + 0.5) * Tile;
        if (Math.Sqrt(middleWest * middleWest + middleNorth * middleNorth) > Ground.WallStart - 20) return all;
        int square = (i + 500) * 1009 + (j + 500);
        for (int k = 0; k < Most.Length; k++)
        {
            var kind = (Kind)k;
            for (int c = 0; c < Most[k]; c++)
            {
                double R(int q) => Ground.Random(square, k * 4096 + c * 16 + q, 900);
                double west = (i + R(1)) * Tile, north = (j + R(2)) * Tile, rank = R(3);
                double x = Ground.CentreX + north, z = Ground.CentreZ + west;
                bool plant = kind >= FirstPlant, wet = false;
                if (kind == Kind.Coral)
                {
                    foreach (var water in Waters.All) if (!water.Sea && Waters.Inside(water, x, z, 14)) { double y = Edits.Height(x, z); wet |= y > water.Full - 2.5 && y < water.Full + 0.7; }
                    if (!wet) continue;
                }
                double most = wet ? 0.9 : Much(kind, west, north, 0);
                if (rank >= most) continue; // before the ground is asked, which takes longest
                double up = Edits.Height(x, z), sx = (Edits.Height(x + 0.8, z) - up) / 0.8, sz = (Edits.Height(x, z + 0.8) - up) / 0.8, slope = Math.Sqrt(sx * sx + sz * sz);
                if (!wet) most = Much(kind, west, north, slope);
                if (rank >= most || slope > 1.3) continue;
                if (Math.Abs(west - Mine.GateWest) < 9 && Math.Abs(north - Mine.GateNorth) < 17) continue; // the ground is open there
                double road = Valleys.Away(x, z);
                // Roads are kept clear by those who use them.
                if (road < -2 && (kind == Kind.Puddle ? R(4) > 0.5 : kind == Kind.Pebble ? R(4) > 0.4 : R(4) > 0.12)) continue;
                if (Later.Takes(x, z, plant ? 0 : -1) || Chasms.Near(x, z, 6) && plant || Under(x, up, z)) continue;
                var (first, last, goes, gone) = Times(kind);
                double t = rank / most, big = R(5), size = kind switch
                {
                    Kind.Pebble => 0.07 + 0.34 * big * big * big, Kind.Shard => 0.15 + 0.4 * big * big, Kind.Crust => 0.35 + 0.95 * big * big, Kind.Needle => 0.25 + 0.55 * big, Kind.Drift => 0.9 + 1.5 * big, Kind.Stalk => 0.4 + 0.7 * big,
                    Kind.Cap => 0.14 + 0.32 * big * big, Kind.Puddle => 0.5 + 1.2 * big, Kind.Grass => 0.32 + 0.4 * big, Kind.LowFern => 0.25 + 0.3 * big, Kind.Fern => 0.6 + 0.7 * big, Kind.Leaves => 0.5 + 0.6 * big, Kind.Bloom => 0.25 + 0.25 * big, Kind.Blossom => 0.2 + 0.2 * big, _ => 0.4 + 0.5 * big,
                };
                if (kind == Kind.Crust || kind == Kind.Drift || kind == Kind.Puddle)
                {
                    // They are flat, so the ground has to be, too.
                    double a = Edits.Height(x + size, z), b = Edits.Height(x - size, z), d = Edits.Height(x, z + size), e = Edits.Height(x, z - size);
                    sx = (a - b) / (2 * size); sz = (d - e) / (2 * size);
                    double bend = Math.Max(Math.Max(Math.Abs((a + b) / 2 - up), Math.Abs((d + e) / 2 - up)), 0);
                    if (bend > 0.07 || Math.Sqrt(sx * sx + sz * sz) > (kind == Kind.Puddle ? 0.13 : 0.45)) continue;
                }
                all.Add(new Item
                {
                    Kind = kind, X = x, Y = up, Z = z, Turn = 360 * R(6), Size = size, SlopeX = sx, SlopeZ = sz, Seed = (int)(R(7) * 1000),
                    From = first > 0 ? Between(first, last, t) : 0, Until = goes > 0 ? Between(goes, gone, 1 - t) : 0,
                });
            }
        }
        return all;
    }

    /// <summary>Whether water that is there or will come covers it. Seas come long after everything else, and take what is in their way.</summary>
    static bool Under(double x, double y, double z)
    {
        foreach (var water in Waters.All) if (!water.Sea && Waters.Inside(water, x, z) && y < water.Full - 0.4) return true;
        foreach (var pool in Pools.All) { double n = x - Ground.CentreX - pool.North, w = z - Ground.CentreZ - pool.West; if (Math.Abs(n) < pool.HalfNorth && Math.Abs(w) < pool.HalfWest && y < pool.Level + 0.3) return true; }
        return false;
    }

    public static Look LookOf(Kind kind, bool second) => kind switch
    {
        Kind.Shard => Look.Dark, Kind.Crust => Look.Sulfur, Kind.Needle => Look.Frost, Kind.Drift => Look.Frost, Kind.Stalk => Look.Dry, Kind.Cap => second ? Look.Dry : Look.Glow, Kind.Puddle => Look.Water, _ => Look.Stone,
    };

    /// <summary>The small things of a square as one surface for each look, in world coordinates.</summary>
    public static Dictionary<Look, Shapes.Shape> Merge(List<Item> items, double index)
    {
        var points = new Dictionary<Look, List<float>>(); var triangles = new Dictionary<Look, List<int>>();
        foreach (var item in items)
        {
            if (item.Kind >= FirstPlant || !item.There(index)) continue;
            double turn = item.Turn * Math.PI / 180, c = Math.Cos(turn), s = Math.Sin(turn), size = item.Size;
            double R(int q) => Ground.Random(item.Seed, q, 920);
            bool soft = item.Kind == Kind.Puddle || item.Kind == Kind.Drift || item.Kind == Kind.Crust; // with a round edge
            // Rings around an upright line, given as distance and height, both in parts of its size.
            void Lathe(Look look, int sides, double rough, double leanX, double leanZ, double atX, double atZ, params (double r, double h)[] rings)
            {
                if (!points.TryGetValue(look, out var p)) { points[look] = p = new List<float>(); triangles[look] = new List<int>(); }
                var list = triangles[look]; int first = p.Count / 3;
                for (int i = 0; i < rings.Length; i++)
                    for (int k = 0; k < sides; k++)
                    {
                        double a = 2 * Math.PI * k / sides, r = rings[i].r * (soft ? 1 + rough * (Math.Sin(a * 2 + 6.28 * R(90)) + 0.6 * Math.Sin(a * 3 + 6.28 * R(91)) + 0.35 * Math.Sin(a * 5 + 6.28 * R(92))) : 1 + rough * (R(i * 13 + k) - 0.5) * 2), px = atX + r * Math.Cos(a) + leanX * rings[i].h, pz = atZ + r * Math.Sin(a) + leanZ * rings[i].h;
                        double x = size * (px * c - pz * s), z = size * (px * s + pz * c);
                        p.Add((float)(item.X + x)); p.Add((float)(item.Y + x * item.SlopeX + z * item.SlopeZ + size * rings[i].h * (soft ? 1 : 1 + rough * (R(i * 17 + k + 50) - 0.5)))); p.Add((float)(item.Z + z));
                    }
                for (int i = 0; i + 1 < rings.Length; i++)
                    for (int k = 0; k < sides; k++)
                    {
                        int a = first + i * sides + k, b = first + i * sides + (k + 1) % sides, d = a + sides, e = b + sides;
                        list.Add(a); list.Add(d); list.Add(b); list.Add(b); list.Add(d); list.Add(e);
                    }
            }
            switch (item.Kind)
            {
                case Kind.Pebble: Lathe(Look.Stone, 6, 0.24, 0, 0, 0, 0, (0.8, -0.3), (1, 0.15), (0.72, 0.6), (0.02, 0.75)); break;
                case Kind.Shard:
                    for (int k = 0; k < 3; k++) Lathe(Look.Dark, 4, 0.3, 1.6 * (R(k + 90) - 0.5), 1.6 * (R(k + 95) - 0.5), 0.8 * (R(k + 80) - 0.5), 0.8 * (R(k + 85) - 0.5), (0.26, -0.3), (0.2, 0.3), (0.01, 0.8 + 0.6 * R(k + 70)));
                    break;
                case Kind.Crust: Lathe(Look.Sulfur, 13, 0.16, 0, 0, 0, 0, (1, -0.08), (0.86, 0.05), (0.7, 0.035), (0.6, 0.07), (0.3, 0.045), (0.01, 0.06)); break;
                case Kind.Needle:
                    for (int k = 0; k < 6; k++) { double a = k * 2.4, l = 0.35 + 0.75 * R(k + 60); Lathe(Look.Frost, 4, 0.1, 0.8 * Math.Cos(a) * R(k + 65), 0.8 * Math.Sin(a) * R(k + 65), 0.16 * Math.Cos(a), 0.16 * Math.Sin(a), (0.07, -0.15), (0.05, l * 0.6), (0.004, l)); }
                    break;
                case Kind.Drift: Lathe(Look.Frost, 18, 0.12, 0, 0, 0, 0, (1.05, -0.05), (0.8, 0.045), (0.45, 0.1), (0.01, 0.115)); break;
                case Kind.Stalk:
                    for (int k = 0; k < 4; k++) { double a = k * 1.9; Lathe(Look.Dry, 3, 0.2, 0.5 * Math.Cos(a), 0.5 * Math.Sin(a), 0.05 * Math.Cos(a), 0.05 * Math.Sin(a), (0.028, -0.1), (0.018, 0.5), (0.003, 0.7 + 0.4 * R(k + 40))); }
                    break;
                case Kind.Cap:
                    for (int k = 0; k < 1 + item.Seed % 4; k++)
                    {
                        double a = k * 2.2, away = k == 0 ? 0 : 1.1, tall = k == 0 ? 1 : 0.45 + 0.4 * R(k + 30), wide = 0.42 * tall, ax = away * Math.Cos(a), az = away * Math.Sin(a);
                        Lathe(Look.Dry, 4, 0.1, 0.1, 0, ax, az, (0.09, -0.2), (0.06, tall * 0.8));
                        Lathe(Look.Glow, 8, 0.06, 0.1, 0, ax, az, (0.02, tall * 0.72), (wide, tall * 0.68), (wide * 0.8, tall * 0.9), (0.01, tall));
                    }
                    break;
                case Kind.Puddle: Lathe(Look.Water, 20, 0.16, 0, 0, 0, 0, (1, 0.0), (0.93, 0.022), (0.01, 0.022)); break;
            }
        }
        var made = new Dictionary<Look, Shapes.Shape>();
        foreach (var pair in points) made[pair.Key] = new Shapes.Shape { Points = pair.Value.ToArray(), Triangles = triangles[pair.Key].ToArray() };
        return made;
    }

    /// <summary>Fine hairs beside the limbs that lie over the land. They are gone when their limb is.</summary>
    public static List<Item> Hairs()
    {
        var all = new List<Item>();
        for (int t = 0; t < Tendrils.Land.Count; t++)
        {
            var one = Tendrils.Land[t];
            for (int i = 2; i + 2 < one.Line.Length; i++)
                for (int side = -2; side <= 2; side++)
                {
                    double R(int q) => Ground.Random(t * 100 + i, q + side + 2, 930);
                    if (side == 0 || R(10) < 0.2) continue;
                    double[] a = one.Line[i - 1], b = one.Line[i + 1], at = one.Line[i];
                    double dx = b[0] - a[0], dz = b[2] - a[2], l = Math.Sqrt(dx * dx + dz * dz), off = Math.Sign(side) * (one.Thick[i] + 0.5 + 3.2 * R(20));
                    double x = at[0] - dz / l * off + 3 * (R(30) - 0.5), z = at[2] + dx / l * off + 3 * (R(40) - 0.5), y = Edits.Height(x, z);
                    if (at[1] - y > one.Thick[i] + 2 || Later.Takes(x, z, 0) || Valleys.Away(x, z) < -4) continue;
                    all.Add(new Item { X = x, Y = y - 0.05, Z = z, Turn = 360 * R(50), Size = 0.9 + 1.5 * R(60) * R(61), Seed = (int)(R(70) * 1000), Until = one.Release });
                }
        }
        return all;
    }

    /// <summary>A tuft of them, a metre high.</summary>
    public static Shapes.Shape Tuft(int kind)
    {
        var points = new List<float>(); var triangles = new List<int>();
        for (int h = 0; h < 13; h++)
        {
            double R(int q) => Ground.Random(kind * 50 + h, q, 931);
            double a = h * 2.399963, away = 0.07 * Math.Sqrt(h), tall = 0.55 + 0.45 * R(1), bend = 0.12 + 0.3 * R(2);
            int first = points.Count / 3;
            for (int i = 0; i <= 5; i++)
            {
                double t = i / 5.0, r = 0.013 * (1 - 0.8 * t), x = Math.Cos(a) * (away + bend * t * t), z = Math.Sin(a) * (away + bend * t * t);
                for (int k = 0; k < 3; k++) { double b = k * 2 * Math.PI / 3; points.Add((float)(x + r * Math.Cos(b))); points.Add((float)(tall * t)); points.Add((float)(z + r * Math.Sin(b))); }
                if (i == 0) continue;
                for (int k = 0; k < 3; k++) { int p = first + (i - 1) * 3 + k, q = first + (i - 1) * 3 + (k + 1) % 3; triangles.AddRange(new[] { p, p + 3, q, q, p + 3, q + 3 }); }
            }
        }
        return new Shapes.Shape { Points = points.ToArray(), Triangles = triangles.ToArray() };
    }
}
