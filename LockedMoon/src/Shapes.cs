using System;

namespace LockedMoon;

/// <summary>The surfaces of limbs and chunks as points and triangles. Only maths, so the tests can check that they face outwards.</summary>
public static class Shapes
{
    /// <summary>Points as x, y, z after each other. Triangles are clockwise from outside, as the engine wants them.</summary>
    public struct Shape { public float[] Points; public int[] Triangles; }

    /// <summary>In world coordinates.</summary>
    public static Shape Limb(Chasms.Chasm c)
    {
        const double spacing = 3;
        double length = c.HalfLength + Chasms.Over, width = c.HalfWidth + Chasms.Over;
        int along = (int)(2 * length / spacing), across = (int)(2 * width / spacing);
        var points = new float[(along + 1) * (across + 1) * 3];
        for (int i = 0; i <= along; i++)
            for (int j = 0; j <= across; j++)
            {
                Chasms.Limb(c, -length + 2 * length * i / along, -width + 2 * width * j / across, out double x, out double y, out double z);
                Put(points, i * (across + 1) + j, x, y, z);
            }
        return new Shape { Points = points, Triangles = Grid(along, across, across + 1, !c.NorthSouth, false) };
    }

    /// <summary>Relative to the middle of its top.</summary>
    public static Shape Chunk(Chunks.Chunk chunk)
    {
        const int rings = Chunks.TopRings + Chunks.UnderRings, sides = Chunks.Sides;
        var points = new float[(rings + 1) * sides * 3];
        for (int ring = 0; ring <= rings; ring++)
            for (int side = 0; side < sides; side++)
            {
                Chunks.Point(chunk, ring, side, out double x, out double y, out double z);
                Put(points, ring * sides + side, x, y, z);
            }
        return new Shape { Points = points, Triangles = Grid(rings, sides, sides, false, true) };
    }

    /// <summary>One of the eye's two lids: a part of a sphere around the x axis, from below the ground on its side to the top.</summary>
    public static Shape Lid(double radius, bool other)
    {
        const int around = 24, along = 24;
        var points = new float[(around + 1) * (along + 1) * 3];
        for (int i = 0; i <= around; i++)
        {
            double turn = (-60 + 150.0 * i / around) * Math.PI / 180; // 90 is the top
            for (int j = 0; j <= along; j++)
            {
                double from = Math.PI * j / along, r = radius * Math.Sin(from);
                Put(points, i * (along + 1) + j, -radius * Math.Cos(from), r * Math.Sin(turn), (other ? -1 : 1) * r * Math.Cos(turn));
            }
        }
        return new Shape { Points = points, Triangles = Grid(around, along, along + 1, other, false) };
    }

    /// <summary>A bent, rough tube with closed ends, in world coordinates. Its height can be a part of its width.</summary>
    public static Shape Tube(double[][] line, double[] thick, int sides, int seed, double rough, double flat = 1, bool steady = false)
    {
        int rings = line.Length;
        var points = new float[(rings + 2) * sides * 3];
        double[] sx = new double[rings], sy = new double[rings], sz = new double[rings];
        for (int i = 0; i < rings; i++)
        {
            double[] a = line[Math.Max(0, i - 1)], b = line[Math.Min(rings - 1, i + 1)];
            double tx = b[0] - a[0], ty = b[1] - a[1], tz = b[2] - a[2], length = Math.Sqrt(tx * tx + ty * ty + tz * tz), level = Math.Sqrt(tx * tx + tz * tz);
            tx /= length; ty /= length; tz /= length;
            // Sideways is level, and up is across both.
            double x = level > 1e-6 ? tz * length / level : 1, z = level > 1e-6 ? -tx * length / level : 0, y = 0;
            if (steady)
            {
                // From the ring before, so that something that stands up isn't twisted.
                if (i > 0) { x = sx[i - 1]; y = sy[i - 1]; z = sz[i - 1]; } else { x = tz * length; z = -tx * length; if (level < 0.15 * length) { x = 1; z = 0; } }
                double d = x * tx + y * ty + z * tz;
                x -= d * tx; y -= d * ty; z -= d * tz;
                double l = Math.Sqrt(x * x + y * y + z * z);
                x /= l; y /= l; z /= l;
            }
            double ux = ty * z - tz * y, uy = tz * x - tx * z, uz = tx * y - ty * x;
            sx[i] = x; sy[i] = y; sz[i] = z;
            for (int j = 0; j < sides; j++)
            {
                double angle = 2 * Math.PI * j / sides, c = Math.Cos(angle), s = Math.Sin(angle) * flat;
                double r = thick[i] * (1 + rough * (Ground.Noise(i * 0.62 + 9, c * 1.6 + s * 0.7 + 7, seed) + 0.5 * Ground.Noise(i * 1.4 + 3, s * 2.3 + c + 5, seed + 1000)));
                Put(points, (i + 1) * sides + j, line[i][0] + r * (c * x + s * ux), line[i][1] + r * (c * y + s * uy), line[i][2] + r * (c * z + s * uz));
            }
        }
        for (int j = 0; j < sides; j++) { Put(points, j, line[0][0], line[0][1], line[0][2]); Put(points, (rings + 1) * sides + j, line[rings - 1][0], line[rings - 1][1], line[rings - 1][2]); }
        return new Shape { Points = points, Triangles = Grid(rings + 1, sides, sides, false, true) };
    }

    const int RoofAcross = 20;

    /// <summary>What closes a cave above: its upper side, level with the ground around it, or its ceiling and the face over the mouth.</summary>
    public static Shape Roof(Hollows.Hollow h, bool upper)
    {
        // Two rows for each point of the cave, and some beyond its end.
        int rows = (h.Last - h.RoofFrom) * 2 + 9;
        var points = new float[(rows + (upper ? 0 : 1)) * (RoofAcross + 1) * 3];
        for (int i = 0; i < rows; i++)
        {
            double at = h.RoofFrom + i / 2.0;
            int k = Math.Min(h.Last - 1, (int)at);
            var (aw, an) = h.Points[k]; var (bw, bn) = h.Points[k + 1];
            double t = at - k, w = aw + (bw - aw) * t, n = an + (bn - an) * t, dw = bw - aw, dn = bn - an, length = Math.Sqrt(dw * dw + dn * dn);
            dw /= length; dn /= length;
            double half = h.Half[Math.Min(h.Last, (int)Math.Round(at))] + (t <= 1 ? 0 : 1) + Hollows.Wall + 3;
            for (int j = 0; j <= RoofAcross; j++)
            {
                double side = half * (2.0 * j / RoofAcross - 1), west = w - dn * side, north = n + dw * side;
                // The face over the mouth is not a plane.
                if (i == 0) { double lean = 1.2 * Ground.Noise(side / 2.5, h.Number, 170); west -= dw * lean; north -= dn * lean; }
                double x = Ground.CentreX + north, z = Ground.CentreZ + west, top = Ground.Open(x, z) + Edits.Lift(x, z), under = Hollows.CeilingAt(h, west, north);
                double edge = Math.Abs(2.0 * j / RoofAcross - 1);
                top = Math.Max(top, under + 1.2) + (edge > 0.93 || i == rows - 1 ? -0.7 : 0.04);
                if (upper) Put(points, i * (RoofAcross + 1) + j, x, top, z);
                else
                {
                    if (i == 0) Put(points, j, x, top, z);
                    Put(points, (i + 1) * (RoofAcross + 1) + j, x, under + 0.35 * Ground.Noise(x / 2.2, z / 2.2, 171), z);
                }
            }
        }
        return new Shape { Points = points, Triangles = Grid(rows - (upper ? 1 : 0), RoofAcross, RoofAcross + 1, upper, false) };
    }

    /// <summary>What closes the way into a hollow, relative to its foot. A lump from wall to wall.</summary>
    public static Shape Plug(Hollows.Hollow h)
    {
        const int rows = 12, sides = 30;
        int at = h.PlugAt;
        var (aw, an) = h.Points[at - 1]; var (bw, bn) = h.Points[at + 1];
        double dw = bw - aw, dn = bn - an, length = Math.Sqrt(dw * dw + dn * dn); dw /= length; dn /= length;
        double wide = h.Half[at] + Hollows.Wall + (h.Cave ? 1.5 : 5), high = h.Cave ? Hollows.Ceiling(h, at) + 2.5 : 11, rough = h.Closed == Hollows.Plug.Rocks ? 0.26 : 0.17;
        var points = new float[(rows + 2) * sides * 3];
        for (int i = 0; i <= rows + 1; i++)
            for (int j = 0; j < sides; j++)
            {
                double up = Math.Min(1, (double)i / rows), angle = 2 * Math.PI * j / sides, c = Math.Cos(angle), s = Math.Sin(angle), k = i > rows ? 0 : 1 - 0.3 * up * up;
                double r = 1 + rough * (Ground.Noise(c * 2 + 4, s * 2 + up * 5, 180 + h.Number) + 0.6 * Ground.Noise(c * 5 + 4, s * 5 + up * 11, 210 + h.Number));
                double across = wide * c * k * Math.Max(1, r), deep = 3.1 * s * k * r;
                Put(points, i * sides + j, dw * across + dn * deep, -2 + (high + 2) * up * (h.Closed == Hollows.Plug.Ice ? 1 + 0.12 * Ground.Noise(c * 6, 3, 240) : 1), -dn * across + dw * deep);
            }
        return new Shape { Points = points, Triangles = Grid(rows + 1, sides, sides, true, true) };
    }

    /// <summary>The flesh around the eye, relative to the middle of the ball: a rim that holds the lids, folds, and a skirt that runs out into the ground.</summary>
    public static Shape EyeBody()
    {
        const int rings = 34, sides = 72;
        var chasm = Chasms.All[2];
        Chasms.Place(chasm, 0, 0, out double mx, out double mz);
        double foot = Edits.Height(mx, mz);
        var points = new float[(rings + 1) * sides * 3];
        for (int i = 0; i <= rings; i++)
            for (int j = 0; j < sides; j++)
            {
                double angle = 2 * Math.PI * j / sides, c = Math.Cos(angle), s = Math.Sin(angle), u = (double)i / rings, reach = Eye.Body(c, s);
                double r = 11 + (reach - 11) * Math.Pow(u, 1.25), x = mx + r * c, z = mz + r * s;
                // The corners of the eye, north and south, are higher than its sides.
                double crest = 6.4 + 1.9 * c * c + 0.5 * Ground.Noise(c * 3 + 5, s * 3 + 5, 190), y = u < 0.14 ? 1.8 + (crest - 1.8) * Ground.Smooth(u / 0.14) : crest * Math.Pow(1 - (u - 0.14) / 0.86, 1.25);
                double bend = 2.2 * Ground.Noise(c * 2.4 + 5, s * 2.4 + 5, 191), folds = Math.Max(0, 1 - Math.Abs(u - 0.5) / 0.5);
                y += folds * (0.75 * Math.Sin(u * 30 + bend * 2) + 0.7 * Ground.Noise(c * 9 + 9, s * 9 + u * 3, 192));
                Put(points, i * sides + j, r * c, Edits.Height(x, z) - foot + y - 1.3 * Ground.Smooth((u - 0.8) / 0.2) + Eye.Radius * 0.35, r * s);
            }
        return new Shape { Points = points, Triangles = Grid(rings, sides, sides, false, true) };
    }

    internal static void Put(float[] points, int index, double x, double y, double z)
    {
        points[index * 3] = (float)x; points[index * 3 + 1] = (float)y; points[index * 3 + 2] = (float)z;
    }

    internal static int[] Grid(int rows, int columns, int perRow, bool flip, bool closed)
    {
        var triangles = new int[rows * columns * 6];
        int t = 0;
        for (int i = 0; i < rows; i++)
            for (int j = 0; j < columns; j++)
            {
                int next = closed ? (j + 1) % columns : j + 1;
                int a = i * perRow + j, b = i * perRow + next, c = (i + 1) * perRow + next, d = (i + 1) * perRow + j;
                triangles[t++] = a; triangles[t++] = flip ? c : b; triangles[t++] = flip ? b : c;
                triangles[t++] = a; triangles[t++] = flip ? d : c; triangles[t++] = flip ? c : d;
            }
        return triangles;
    }
}
