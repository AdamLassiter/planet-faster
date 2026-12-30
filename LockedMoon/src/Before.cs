using System;

namespace LockedMoon;

/// <summary>The high ground as version 0.16 had it, for the places where people had built on it. There it may not move. Only maths.</summary>
static class Before
{
    static readonly (double west, double north, double radius)[] Spots = { (-267, -11, 72), (-1041, 79, 14) };
    const double Blend = 34;

    /// <summary>The corners of the valleys near those spots, which ran straight, and half their widths.</summary>
    static readonly (double aw, double an, double bw, double bn, double half)[] Lines =
    {
        (0, 0, 52, -140, 40), (52, -140, 10, -280, 40), (0, 0, 130, 30, 42), (0, 0, -70, 170, 36), (-70, 170, 45, 390, 36), (10, -280, -170, -375, 38), (-170, -375, -345, -255, 38), (-345, -255, -560, -385, 38),
        (-800, -310, -745, -90, 32), (-745, -90, -900, 90, 32), (-900, 90, -1090, 214, 32), (-1090, 214, -960, 380, 32),
    };

    /// <summary>How much of the old ground to show, from 0 to 1.</summary>
    public static double Share(double west, double north)
    {
        double share = 0;
        foreach (var s in Spots) share = Math.Max(share, 1 - Ground.Smooth((Math.Sqrt((west - s.west) * (west - s.west) + (north - s.north) * (north - s.north)) - s.radius) / Blend));
        return share;
    }

    // The old distances were kept on a grid, and what lay between its points was drawn straight.
    static double Away(double x, double z)
    {
        double u = (x - Ground.MinX) / Valleys.Step, v = (z - Ground.MinZ) / Valleys.Step;
        int i = (int)u, j = (int)v; u -= i; v -= j;
        double a = Exactly(i, j), b = Exactly(i + 1, j), c = Exactly(i, j + 1), d = Exactly(i + 1, j + 1);
        return (a + (b - a) * u) * (1 - v) + (c + (d - c) * u) * v;
    }

    static double Exactly(int i, int j)
    {
        double west = Ground.MinZ + j * Valleys.Step - Ground.CentreZ, north = Ground.MinX + i * Valleys.Step - Ground.CentreX, least = 9999;
        foreach (var p in Valleys.Places) least = Math.Min(least, Math.Sqrt((west - p.west) * (west - p.west) + (north - p.north) * (north - p.north)) - p.level - 22);
        foreach (var l in Lines)
        {
            double dw = l.bw - l.aw, dn = l.bn - l.an, t = Math.Max(0, Math.Min(1, ((west - l.aw) * dw + (north - l.an) * dn) / (dw * dw + dn * dn))), w = west - l.aw - t * dw, n = north - l.an - t * dn;
            least = Math.Min(least, Math.Sqrt(w * w + n * n) - l.half);
        }
        return Math.Min(least, Valleys.Lakes(west, north));
    }

    public static double Rise(double x, double z)
    {
        double away = Away(x, z);
        if (away <= 0) return 0;
        away += Math.Min(1, away / 14) * (13 * Ground.Noise(x / 85, z / 85, 71) + 5 * Ground.Noise(x / 27, z / 27, 72));
        if (away <= 0) return 0;
        double ramp = Ground.Smooth((Ground.Noise(x / 150, z / 150, 73) - 0.22) / 0.25), first = Ground.Smooth(away / (17 + 95 * ramp));
        double high = Ground.Smooth((Ground.Noise(x / 330, z / 330, 74) + 0.42) / 0.3), ramp2 = Ground.Smooth((Ground.Noise(x / 140, z / 140, 75) - 0.18) / 0.25);
        double second = Ground.Smooth((away - 78 - 30 * Ground.Noise(x / 120, z / 120, 76)) / (20 + 100 * ramp2)) * high;
        double peaks = Ground.Smooth((away - 190) / 120) * Math.Max(0, Ground.Noise(x / 210, z / 210, 77) - 0.1) * 75;
        return first * 44 * (0.8 + 0.35 * Ground.Noise(x / 260, z / 260, 78)) + second * 46 + peaks;
    }
}
