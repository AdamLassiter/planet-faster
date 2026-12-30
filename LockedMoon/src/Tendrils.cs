using System;
using System.Collections.Generic;

namespace LockedMoon;

/// <summary>The sleeper's thin limbs. They wind over the land from the start, in and out of the ground, and let go as it warms. Others hold the risen ground together. Only maths.</summary>
public static class Tendrils
{
    public class Tendril
    {
        public double[][] Line;
        public double[] Thick;
        /// <summary>The terraformation index at which it lets go.</summary>
        public double Release;
        public double[] Middle => Line[Line.Length / 2];
    }

    const double Step = 5;
    static List<Tendril> _land;
    static readonly object Lock = new object();

    /// <summary>Those that lie over the land. The first call takes a moment.</summary>
    public static List<Tendril> Land { get { lock (Lock) return _land ??= Grow(); } }

    static List<Tendril> Grow()
    {
        var all = new List<Tendril>();
        var random = new Random(6600);
        double[] let = { Stages.Eye, Stages.Loosened, Stages.Breathable };
        for (int c = 0; c < 3; c++)
        {
            var chasm = Chasms.All[c];
            for (int i = 0, tries = 0; i < 7 && tries < 400; tries++)
            {
                int side = tries % 2 * 2 - 1;
                double along = (random.NextDouble() * 1.7 - 0.85) * chasm.HalfLength;
                Chasms.Place(chasm, along, side * (chasm.HalfWidth + 4), out double x, out double z);
                double heading = chasm.NorthSouth ? side > 0 ? 0 : Math.PI : side > 0 ? Math.PI / 2 : -Math.PI / 2;
                var one = Try(z - Ground.CentreZ, x - Ground.CentreX, heading + (random.NextDouble() - 0.5), 3.2 + 2.2 * random.NextDouble(), 26 + random.Next(26), random);
                if (one == null) continue;
                one.Release = let[c] * (0.55 + 0.45 * random.NextDouble());
                all.Add(one); i++;
            }
        }
        for (int i = 0, tries = 0; i < 16 && tries < 2000; tries++)
        {
            double angle = random.NextDouble() * 2 * Math.PI, far = 330 + 1200 * random.NextDouble();
            var one = Try(far * Math.Cos(angle), far * Math.Sin(angle), random.NextDouble() * 6.28, 2.2 + 2.4 * random.NextDouble(), 22 + random.Next(26), random);
            if (one == null) continue;
            one.Release = Stages.Life * (0.4 + 0.6 * random.NextDouble());
            all.Add(one); i++;
        }
        return all;
    }

    static Tendril Try(double west, double north, double heading, double thick, int steps, Random random)
    {
        var line = new double[steps + 1][]; var radius = new double[steps + 1];
        int seed = random.Next(1000), hidden = 0;
        for (int i = 0; i <= steps; i++)
        {
            double x = Ground.CentreX + north, z = Ground.CentreZ + west, r = thick * (1 - 0.95 * Math.Pow((double)i / steps, 1.6));
            if (!Free(west, north, r)) return null;
            // In and out of the ground, and always under a road.
            double wave = Math.Sin(i * Step / (8 + 2.2 * thick) + seed), up = r * (0.15 + 0.95 * wave), road = Ground.Smooth((Valleys.Away(x, z) + 6) / 12);
            up = up * road - (r * 1.6 + 1.5) * (1 - road);
            if (up < -r * 0.7) hidden++;
            line[i] = new[] { x, Edits.Height(x, z) + up, z }; radius[i] = r;
            heading += 0.26 * Ground.Noise(i * 0.35, seed, 150);
            west += Step * Math.Cos(heading); north += Step * Math.Sin(heading);
        }
        if (hidden > steps / 2) return null;
        // Cliffs would tear it, so it takes them in a curve.
        for (int pass = 0; pass < 3; pass++) for (int i = 1; i < steps; i++) line[i][1] = Math.Max(line[i][1], (line[i - 1][1] + line[i + 1][1]) / 2 - radius[i] * 0.8);
        return new Tendril { Line = line, Thick = radius };
    }

    static bool Free(double west, double north, double r)
    {
        double x = Ground.CentreX + north, z = Ground.CentreZ + west, d = Math.Sqrt(west * west + north * north);
        if (d < 230 || d > 1690 || Before.Share(west, north) > 0) return false;
        foreach (var p in Valleys.Places) if (Math.Sqrt((west - p.west) * (west - p.west) + (north - p.north) * (north - p.north)) < p.level + 24 + r) return false;
        foreach (var site in Ruins.Sites) if (Math.Sqrt((west - site.West) * (west - site.West) + (north - site.North) * (north - site.North)) < site.Level + 9 + r) return false;
        return !Hollows.Near(x, z, 6 + r) && !Wrecks.Near(west, north, 4 + r);
    }

    public static Shapes.Shape Shape(Tendril one, int seed) => Shapes.Tube(one.Line, one.Thick, 14, 700 + seed, 0.16);

    /// <summary>The ways from the west rim to the risen ground, from piece to piece, and to the east rim. Broad and flat enough to walk on.</summary>
    public static List<Shapes.Shape> Ways()
    {
        var all = new List<Shapes.Shape>();
        foreach (var (from, to) in Chunks.Links)
        {
            const int parts = 16;
            var line = new double[parts + 1][]; var thick = new double[parts + 1];
            for (int i = 0; i <= parts; i++)
            {
                double t = (double)i / parts, wave = Math.Sin(Math.PI * t);
                thick[i] = 2.3 + 0.7 * Math.Pow(2 * t - 1, 2);
                // Its back is level with the ground at both ends.
                line[i] = new[] { from[0] + (to[0] - from[0]) * t, from[1] + (to[1] - from[1]) * t - thick[i] * WayFlat + 0.12 - 0.5 * wave, from[2] + (to[2] - from[2]) * t };
            }
            all.Add(Shapes.Tube(line, thick, 16, 760 + all.Count, 0.1, WayFlat));
        }
        return all;
    }

    public const double WayFlat = 0.6;

    /// <summary>The limbs that lie around the eye and up the walls of its chasm. None where the glass is asked for.</summary>
    public static List<Shapes.Shape> AroundEye()
    {
        var all = new List<Shapes.Shape>();
        var chasm = Chasms.All[2];
        for (int i = 0; i < 15; i++)
        {
            double angle = 2 * Math.PI * (i + 0.6 * Ground.Random(i, 0, 151)) / 15;
            // Along the chasm south is -1.
            if (Math.Cos(angle) < -0.72) continue;
            int steps = 16 + (int)(9 * Ground.Random(i, 1, 151));
            var line = new double[steps + 1][]; var thick = new double[steps + 1];
            double along = 15 * Math.Cos(angle), across = 15 * Math.Sin(angle), heading = angle, big = 2.6 + 1.7 * Ground.Random(i, 2, 151);
            for (int k = 0; k <= steps; k++)
            {
                Chasms.Place(chasm, along, across, out double x, out double z);
                double r = big * (1 - 0.95 * Math.Pow((double)k / steps, 1.6)), ground = Edits.Height(x, z), low = k < 3 ? 2.6 - k * 0.6 : 0;
                line[k] = new[] { x, ground + low + r * (0.25 + 0.5 * Math.Sin(k * 0.75 + i)), z }; thick[k] = r;
                heading += 0.3 * Ground.Noise(k * 0.4, i, 152);
                along += 3.6 * Math.Cos(heading); across += 3.6 * Math.Sin(heading);
            }
            for (int pass = 0; pass < 4; pass++) for (int k = 1; k < steps; k++) line[k][1] = Math.Max(line[k][1], (line[k - 1][1] + line[k + 1][1]) / 2 - 0.6);
            all.Add(Shapes.Tube(line, thick, 14, 780 + i, 0.18));
        }
        return all;
    }
}
