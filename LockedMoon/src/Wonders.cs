using System;
using System.Collections.Generic;

namespace LockedMoon;

/// <summary>What moves in the land and in the sky, and how the ground changes its colour, a little with every step. Only maths, so everybody sees the same.</summary>
public static class Wonders
{
    public struct Vent { public double West, North, Y; }

    static List<Vent> _vents;
    public const double VentEvery = 170, VentSeconds = 11;

    /// <summary>Cracks in the valleys where steam comes up now and then.</summary>
    public static List<Vent> Vents()
    {
        if (_vents != null) return _vents;
        var all = new List<Vent>();
        var random = new Random(7700);
        for (int tries = 0; tries < 6000 && all.Count < 16; tries++)
        {
            double angle = random.NextDouble() * 2 * Math.PI, far = 200 + 1300 * Math.Sqrt(random.NextDouble()), w = far * Math.Cos(angle), n = far * Math.Sin(angle), x = Ground.CentreX + n, z = Ground.CentreZ + w, away = Valleys.Away(x, z), y = Ground.Height(x, z);
            if (away > -5 || away < -18 || Before.Share(w, n) > 0 || Waters.Floods(x, y, z) || Chasms.Near(x, z, 25) || Ruins.Taken(x, z) || Hollows.Near(x, z, 6)) continue;
            if (all.Exists(v => (v.West - w) * (v.West - w) + (v.North - n) * (v.North - n) < 220 * 220)) continue;
            all.Add(new Vent { West = w, North = n, Y = y + Edits.Lift(x, z) });
        }
        all.RemoveAll(v => Later.Takes(Ground.CentreX + v.North, Ground.CentreZ + v.West, 2));
        return _vents = all;
    }

    /// <summary>From 0 to 1: how hard steam comes out of a crack now. They begin with the first stir, and rest once the moon is alive.</summary>
    public static double Steam(int vent, double time, double index)
    {
        if (index < Stages.FirstStir || index > Stages.Complete) return 0;
        double t = (time + vent * 61.8) % VentEvery;
        return t > VentSeconds ? 0 : Math.Min(1, Math.Min(t / 1.5, (VentSeconds - t) / 3));
    }

    /// <summary>From 0 to 1: how bright the light in the sky of the dark side is.</summary>
    public static double Aurora(double index) => index < Stages.FirstStir ? 0 : 0.25 + 0.75 * Ground.Smooth(Math.Log(index / Stages.FirstStir) / Math.Log(Stages.Loosened / Stages.FirstStir));

    /// <summary>What the colours of the ground are multiplied with: pale and cold at first, darker once it is wet, then earth, then green.</summary>
    static readonly (double index, double r, double g, double b)[] Colours =
    {
        (1e5, 0.84, 0.89, 1.0), (Stages.FirstStir, 0.94, 0.93, 0.95), (Stages.Thaw, 0.9, 0.84, 0.8), (Stages.Rain, 0.78, 0.71, 0.66), (Stages.Eye, 0.74, 0.66, 0.55),
        (Stages.Breathable, 0.66, 0.68, 0.48), (Stages.Life, 0.56, 0.7, 0.42), (Stages.Complete, 0.5, 0.72, 0.38),
    };

    public static (double r, double g, double b) Colour(double index)
    {
        var c = Colours;
        if (index <= c[0].index) return (c[0].r, c[0].g, c[0].b);
        for (int i = 1; i < c.Length; i++)
        {
            if (index > c[i].index) continue;
            double t = Math.Log(index / c[i - 1].index) / Math.Log(c[i].index / c[i - 1].index);
            return (c[i - 1].r + (c[i].r - c[i - 1].r) * t, c[i - 1].g + (c[i].g - c[i - 1].g) * t, c[i - 1].b + (c[i].b - c[i - 1].b) * t);
        }
        var last = c[c.Length - 1];
        return (last.r, last.g, last.b);
    }

    /// <summary>How far a limb rises and falls as it breathes, in metres. More when it is about to let go.</summary>
    public static double Breath(double time, double index, double release)
    {
        double near = Ground.Smooth((index / release - 0.35) / 0.65);
        return (0.1 + 0.45 * near) * Math.Sin(2 * Math.PI * time / (40 - 22 * near));
    }

    /// <summary>A crust with cracks between its plates, 256 pixels square: bright yellow to dark red for lava, white to blue for nitrogen. Repeats without a seam.</summary>
    public static byte[] Surface(bool hot, bool cold)
    {
        const int n = 256;
        var pixels = new byte[n * n * 4];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                double u = x / (double)n, v = y / (double)n, bu = u + 0.05 * Ground.Repeating(u, v, 5, 200) + 0.02 * Ground.Repeating(u, v, 13, 201), bv = v + 0.05 * Ground.Repeating(u, v, 5, 202) + 0.02 * Ground.Repeating(u, v, 13, 203);
                double cracks = Math.Max(Ground.Smooth(1 - Math.Abs(Ground.Repeating(bu, bv, 4, 204)) / 0.24), 0.75 * Ground.Smooth(1 - Math.Abs(Ground.Repeating(bu, bv, 9, 205)) / 0.22)), grain = 0.5 + 0.5 * Ground.Repeating(u, v, 47, 206);
                int at = (y * n + x) * 4;
                double r, g, b, a = 1;
                if (hot && cold) { r = g = b = 0.07 + 0.05 * grain + 0.05 * cracks; } // hardened
                else if (hot) { r = 0.16 + 0.05 * grain + 0.95 * cracks; g = 0.035 + 0.55 * cracks * cracks + 0.02 * grain; b = 0.02 + 0.12 * cracks * cracks * cracks; }
                else { r = 0.36 + 0.42 * cracks + 0.05 * grain; g = 0.62 + 0.3 * cracks + 0.05 * grain; b = 0.86 + 0.14 * cracks; a = 0.8; }
                pixels[at] = Flesh.Byte(r); pixels[at + 1] = Flesh.Byte(g); pixels[at + 2] = Flesh.Byte(b); pixels[at + 3] = Flesh.Byte(a);
            }
        return pixels;
    }
}
