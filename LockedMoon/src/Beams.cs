using System;

namespace LockedMoon;

/// <summary>What people built at Lowgate and in the mine, from beams and plates. Only maths. Points are x (north), y (up), z (west), like in the engine.</summary>
static class Beams
{
    static double[] V(double x, double y, double z) => new[] { x, y, z };

    /// <summary>A beam from one point to another. "Flat" is its size sideways, "tall" across that.</summary>
    public static void Beam(this Mesher m, double[] a, double[] b, double flat, double tall)
    {
        double dx = b[0] - a[0], dy = b[1] - a[1], dz = b[2] - a[2], l = Math.Sqrt(dx * dx + dy * dy + dz * dz), level = Math.Sqrt(dx * dx + dz * dz);
        if (l < 1e-6) return;
        dx /= l; dy /= l; dz /= l; level /= l;
        double sx = level > 1e-4 ? dz / level : 1, sz = level > 1e-4 ? -dx / level : 0;
        double ux = dy * sz, uy = dz * sx - dx * sz, uz = -dy * sx;
        double[] P(int end, int s, int t) { var c = end == 0 ? a : b; return V(c[0] + s * flat / 2 * sx + t * tall / 2 * ux, c[1] + t * tall / 2 * uy, c[2] + s * flat / 2 * sz + t * tall / 2 * uz); }
        foreach (int side in new[] { -1, 1 })
        {
            m.Quad(P(0, side, -1), P(0, side, 1), P(1, side, 1), P(1, side, -1), side * sx, 0, side * sz);
            m.Quad(P(0, -1, side), P(0, 1, side), P(1, 1, side), P(1, -1, side), side * ux, side * uy, side * uz);
        }
        m.Quad(P(0, -1, -1), P(0, 1, -1), P(0, 1, 1), P(0, -1, 1), -dx, -dy, -dz);
        m.Quad(P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1), dx, dy, dz);
    }

    static double[] World(double west, double north, double up) => V(Ground.CentreX + north, up, Ground.CentreZ + west);

    /// <summary>The frame over the shaft, and the cable that still hangs into the dark.</summary>
    public static Shapes.Shape Winding()
    {
        var m = new Mesher();
        double r0 = Mine.ShaftHalf + 0.7, top = Mine.ShaftTop;
        foreach (int i in new[] { -1, 1 }) foreach (int j in new[] { -1, 1 }) m.Beam(World(Mine.ShaftWest + i * r0, Mine.ShaftNorth + j * r0, top - 0.2), World(Mine.ShaftWest + i * 0.5, Mine.ShaftNorth + j * 0.9, top + 6.4), 0.26, 0.26);
        m.Beam(World(Mine.ShaftWest - 0.8, Mine.ShaftNorth, top + 6.4), World(Mine.ShaftWest + 0.8, Mine.ShaftNorth, top + 6.4), 0.4, 0.4);
        Wheel(m, World(Mine.ShaftWest, Mine.ShaftNorth, top + 5.4), 0.85, true);
        m.Beam(World(Mine.ShaftWest + 0.85, Mine.ShaftNorth, top + 5.4), World(Mine.ShaftWest + 0.85, Mine.ShaftNorth, Mine.ShaftFoot + 3.2), 0.05, 0.05);
        return m.Done();
    }

    /// <summary>A wheel with spokes that turns around north-south, or around west-east.</summary>
    internal static void Wheel(Mesher m, double[] c, double radius, bool acrossWest)
    {
        const int parts = 16;
        double[] P(int i, double r) { double a = 2 * Math.PI * i / parts; return acrossWest ? V(c[0], c[1] + r * Math.Sin(a), c[2] + r * Math.Cos(a)) : V(c[0] + r * Math.Cos(a), c[1] + r * Math.Sin(a), c[2]); }
        for (int i = 0; i < parts; i++) { m.Beam(P(i, radius), P(i + 1, radius), 0.2, 0.14); if (i % 2 == 0) m.Beam(c, P(i, radius), 0.08, 0.08); }
    }

    /// <summary>The front of the mine: a wall of concrete and steel with an opening. It hides where the ground is cut.</summary>
    public static Shapes.Shape Portal()
    {
        var m = new Mesher();
        var a = Mine.Runs[0].Points[0]; var b = Mine.Runs[0].Points[1];
        double dw = b.west - a.west, dn = b.north - a.north, l = Math.Sqrt(dw * dw + dn * dn); dw /= l; dn /= l;
        double[] P(double side, double up, double into) => World(a.west - dn * side + dw * into, a.north + dw * side + dn * into, a.up + up);
        const double open = 2.35, high = 3.9, wide = 7.4, top = 7.6;
        // Left, right and above. They reach far into the cliff on both sides.
        m.Beam(P(-(wide + open) / 2, top / 2 - 1, -0.1), P(-(wide + open) / 2, top / 2 - 1, 1.6), wide - open, top + 2);
        m.Beam(P((wide + open) / 2, top / 2 - 1, -0.1), P((wide + open) / 2, top / 2 - 1, 1.6), wide - open, top + 2);
        m.Beam(P(0, (top + high) / 2, -0.1), P(0, (top + high) / 2, 1.6), 2 * open, top - high);
        // The frame, buttresses, a ledge, and the threshold.
        foreach (int side in new[] { -1, 1 })
        {
            m.Beam(P(side * (open + 0.2), -0.6, -0.5), P(side * (open + 0.2), high + 0.4, -0.5), 0.5, 0.9);
            m.Beam(P(side * 5.0, -1, -1.5), P(side * 5.0, top - 1, -0.1), 0.7, 0.7);
        }
        m.Beam(P(-open - 0.7, high + 0.35, -0.5), P(open + 0.7, high + 0.35, -0.5), 0.9, 0.7);
        m.Beam(P(-wide, top - 1, -0.3), P(wide, top - 1, -0.3), 0.9, 0.5);
        m.Beam(P(0, 0.0, -2.2), P(0, 0.0, 2.6), 2 * open + 0.6, 0.16);
        return m.Done();
    }

    /// <summary>The steel door over the way down, around the middle of its foot. Sideways is x, and z leads into the tunnel.</summary>
    public static Shapes.Shape Door(double half, double high)
    {
        var m = new Mesher();
        m.Box(0, high / 2 - 0.3, 0, half + 0.9, high / 2 + 0.9, 0.16);
        for (int i = -2; i <= 2; i++) m.Box(i * half * 0.42, high / 2 - 0.2, -0.24, 0.11, high / 2 + 0.6, 0.1);
        foreach (double up in new[] { 0.7, 2.1, 3.5 }) m.Box(0, up, -0.27, half + 0.6, 0.12, 0.12);
        return m.Done();
    }
}
