using System;
using System.Collections.Generic;

namespace LockedMoon;

/// <summary>Collects flat faces for shapes with edges, like a ship's hull. Only maths.</summary>
class Mesher
{
    readonly List<float> _points = new List<float>();
    readonly List<int> _triangles = new List<int>();

    public Shapes.Shape Done() => new Shapes.Shape { Points = _points.ToArray(), Triangles = _triangles.ToArray() };

    /// <summary>A face with four corners in order, seen from the side that a direction points to.</summary>
    public void Quad(double[] a, double[] b, double[] c, double[] d, double ox, double oy, double oz)
    {
        // The two diagonals, so that one side may have no length.
        double ux = c[0] - a[0], uy = c[1] - a[1], uz = c[2] - a[2], vx = d[0] - b[0], vy = d[1] - b[1], vz = d[2] - b[2];
        bool turned = (uy * vz - uz * vy) * ox + (uz * vx - ux * vz) * oy + (ux * vy - uy * vx) * oz < 0;
        int first = _points.Count / 3;
        foreach (var p in new[] { a, b, c, d }) { _points.Add((float)p[0]); _points.Add((float)p[1]); _points.Add((float)p[2]); }
        foreach (int i in turned ? new[] { 0, 2, 1, 0, 3, 2 } : new[] { 0, 1, 2, 0, 2, 3 }) _triangles.Add(first + i);
    }

    /// <summary>A face that can be seen from both sides.</summary>
    public void Both(double[] a, double[] b, double[] c, double[] d) { Quad(a, b, c, d, 0.31, 1, 0.17); Quad(a, b, c, d, -0.31, -1, -0.17); }

    /// <summary>A box from its middle, half its size, and a turn around the forward axis.</summary>
    public void Box(double x, double y, double z, double hx, double hy, double hz, double roll = 0)
    {
        double c = Math.Cos(roll), s = Math.Sin(roll);
        double[] P(int i, int j, int k) => new[] { x + i * hx * c - j * hy * s, y + i * hx * s + j * hy * c, z + k * hz };
        foreach (int side in new[] { -1, 1 })
        {
            Quad(P(side, -1, -1), P(side, 1, -1), P(side, 1, 1), P(side, -1, 1), side * c, side * s, 0);
            Quad(P(-1, side, -1), P(1, side, -1), P(1, side, 1), P(-1, side, 1), -side * s, side * c, 0);
            Quad(P(-1, -1, side), P(1, -1, side), P(1, 1, side), P(-1, 1, side), 0, 0, side);
        }
    }
}
