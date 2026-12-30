using System;
using System.Collections.Generic;

namespace LockedMoon;

/// <summary>Where moss, plants and trees grow, and when. Only maths, so everybody sees the same.</summary>
public static class Plants
{
    public struct Plant
    {
        public int Kind;
        public float X, Y, Z, Turn, Size;
        /// <summary>The terraformation index at which it sprouts. It is grown at twice that.</summary>
        public double From;
    }

    /// <summary>The game's plants they are made from, by the item that grows into them.</summary>
    public static readonly (string model, bool tree)[] Kinds =
    {
        ("Seed0Growable", false), ("Seed1Growable", false), ("Seed3Growable", false), ("Seed5Growable", false),
        ("Tree1Growable", true), ("Tree2Growable", true), ("Tree4Growable", true), ("Tree6Growable", true), ("Tree9Growable", true), ("Tree13Growable", true),
    };
    const int Small = 4, Clumps = 170, Groves = 65, MoreClumps = 170, MoreGroves = 95;

    public static List<Plant> All()
    {
        var all = new List<Plant>();
        Scatter(false, Clumps, 5, 5, Stages.Rain, Stages.Life, 9001);
        Scatter(true, Groves, 4, 22, Stages.Breathable, Stages.Complete * 0.7, 9002);
        // Added later, so that the older ones stay where they are.
        Scatter(false, MoreClumps, 6, 7, Stages.Rain, Stages.Life, 9003);
        Scatter(true, MoreGroves, 4, 24, Stages.Breathable, Stages.Complete * 0.7, 9004);
        all.RemoveAll(p => Later.Takes(p.X, p.Z, p.Kind >= Small ? 2 : 0));
        for (int i = 0; i < all.Count; i++) { var p = all[i]; p.Y += (float)Edits.Lift(p.X, p.Z); all[i] = p; }
        return all;

        void Scatter(bool trees, int groups, int each, double radius, double first, double last, int seed)
        {
            var random = new Random(seed);
            for (int tries = 0; groups > 0 && tries < 20000; tries++)
            {
                double begins = first * Math.Pow(last / first, random.NextDouble()), reach = Math.Min(900, Stages.At(begins).Safe - 60);
                double west = (random.NextDouble() * 2 - 1) * reach, north = (random.NextDouble() * 2 - 1) * (Ground.WallStart - 60);
                if (west * west + north * north > (Ground.WallStart - 60) * (Ground.WallStart - 60)) continue;
                int kind = (trees ? Small : 0) + random.Next(seed == 9004 ? 6 : 4), found = 0;
                for (int i = 0; i < each * 3 && found < each; i++)
                {
                    double angle = random.NextDouble() * 2 * Math.PI, away = Math.Sqrt(random.NextDouble()) * radius;
                    double x = Ground.CentreX + north + Math.Cos(angle) * away, z = Ground.CentreZ + west + Math.Sin(angle) * away, y = Ground.Height(x, z);
                    double turn = random.NextDouble() * 360, size = 0.75 + 0.5 * random.NextDouble(), later = 1 + 0.25 * random.NextDouble();
                    if (!Free(x, y, z, trees ? 60 : 30)) continue;
                    all.Add(new Plant { Kind = kind, X = (float)x, Y = (float)(y - 0.05), Z = (float)z, Turn = (float)turn, Size = (float)size, From = begins * later });
                    found++;
                }
                if (found > 0) groups--;
            }
        }
    }

    static bool Free(double x, double y, double z, double fromLanding)
    {
        double dx = x - Ground.CentreX, dz = z - Ground.CentreZ;
        return dx * dx + dz * dz > fromLanding * fromLanding && Deposits.Slope(x, z) < 0.42 && !Waters.Floods(x, y, z) && !Chasms.Near(x, z, Chasms.Over + 8) && !Ruins.Taken(x, z) && !Hollows.Near(x, z, 4) && !Wrecks.Near(z - Ground.CentreZ, x - Ground.CentreX, 0);
    }

    /// <summary>From 0, not there yet, to 1, grown.</summary>
    public static double Grown(double from, double index) => index < from ? 0 : Math.Min(1, 0.25 + 0.75 * (index - from) / from);

    /// <summary>How much moss a place can have, from 0 to 1. It keeps to the twilight until the moon turns.</summary>
    public static double Moss(double west, double north, bool turned)
    {
        double patches = Ground.Smooth(0.75 + 0.9 * Ground.Noise(west / 170, north / 170, 51) + 0.35 * Ground.Noise(west / 45, north / 45, 52));
        double near = turned ? 1 : 1 - Ground.Smooth((Math.Abs(west) - 700) / 420);
        return patches * near * (1 - Ground.Smooth((Math.Sqrt(west * west + north * north) - Ground.WallStart) / 200));
    }
}
