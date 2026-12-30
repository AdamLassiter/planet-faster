using System;

namespace LockedMoon;

/// <summary>Limbs that the sleeper lays across a chasm for whoever has warmed it there, so that there is a path. Only facts and maths.</summary>
public static class Bridges
{
    public class Bridge
    {
        /// <summary>The container whose gifts it answers.</summary>
        public int Slot;
        public Chasms.Chasm Over;
        /// <summary>Where along the chasm it lies. Both chasms run from north to south, so it runs from east to west.</summary>
        public double Along;
    }

    public const double HalfWide = 7, HalfHigh = 5, Beyond = 26;
    const int Parts = 72, Sides = 16;

    static Bridge[] _all;
    /// <summary>The first call takes a moment.</summary>
    public static Bridge[] All => _all ??= new[] { Lay(Ending.WarmWest, Chasms.All[1]), Lay(Ending.WarmEast, Chasms.All[2]) };

    public static string Flag(Bridge bridge) => "LockedMoon_Bridge_" + bridge.Slot;

    /// <summary>The place that is easiest to walk, away from ruins, the eye and floating ground.</summary>
    static Bridge Lay(int slot, Chasms.Chasm chasm)
    {
        Bridge best = null;
        double least = double.MaxValue;
        for (double along = -200; along <= 200; along += 5)
        {
            var bridge = new Bridge { Slot = slot, Over = chasm, Along = along };
            if (Math.Abs(along) < Eye.Radius + 25 || !Clear(bridge)) continue;
            double steep = Steepest(bridge);
            if (steep < least) { least = steep; best = bridge; }
        }
        return best ?? throw new InvalidOperationException($"no place for a path across the {chasm.Name}");
    }

    static bool Clear(Bridge bridge)
    {
        for (int i = 0; i <= Parts; i += 2)
        {
            Top(bridge, (double)i / Parts, out double x, out double y, out double z);
            foreach (var site in Ruins.Sites)
            {
                double dx = x - Ground.CentreX - site.North, dz = z - Ground.CentreZ - site.West, reach = site.Level + HalfWide + 8;
                if (dx * dx + dz * dz < reach * reach) return false;
            }
            foreach (var chunk in Chunks.All)
            {
                double dx = x - chunk.X, dz = z - chunk.Z, reach = chunk.Radius * 1.2 + HalfWide + 2, under = chunk.Top - 1.2 - 1.25 * chunk.Radius;
                if (dx * dx + dz * dz < reach * reach && under < y + 5) return false; // room to walk below it
            }
        }
        return true;
    }

    public static double Steepest(Bridge bridge)
    {
        double steepest = 0;
        for (int i = 1; i <= Parts; i++)
        {
            Top(bridge, (i - 1.0) / Parts, out double x, out double y, out double z);
            Top(bridge, (double)i / Parts, out double x2, out double y2, out double z2);
            steepest = Math.Max(steepest, Math.Abs(y2 - y) / Math.Sqrt((x2 - x) * (x2 - x) + (z2 - z) * (z2 - z)));
        }
        return steepest;
    }

    /// <summary>The middle of its upper side, from 0 at the one end to 1 at the other. The ends go into the ground.</summary>
    public static void Top(Bridge bridge, double t, out double x, out double y, out double z)
    {
        double reach = bridge.Over.HalfWidth + Beyond;
        Chasms.Place(bridge.Over, bridge.Along, (2 * t - 1) * reach, out x, out z);
        Chasms.Place(bridge.Over, bridge.Along, -reach, out double x0, out double z0);
        Chasms.Place(bridge.Over, bridge.Along, reach, out double x1, out double z1);
        double line = Ground.Height(x0, z0) * (1 - t) + Ground.Height(x1, z1) * t + 2.5 * Math.Sin(Math.PI * t), ground = Ground.Height(x, z);
        double end = Ground.Smooth(Math.Min(t, 1 - t) / 0.07);
        y = Math.Max(line, ground + 0.6) * end + (ground - 1.2) * (1 - end);
    }

    /// <summary>In world coordinates. A closed tube, flat enough above to walk on.</summary>
    public static Shapes.Shape Shape(Bridge bridge)
    {
        var points = new float[(Parts + 1) * Sides * 3];
        for (int i = 0; i <= Parts; i++)
        {
            Top(bridge, (double)i / Parts, out double x, out double y, out double z);
            double thick = 1 + 0.12 * Math.Sin(i * 0.9);
            for (int side = 0; side < Sides; side++)
            {
                double a = 2 * Math.PI * side / Sides, up = Math.Sin(a);
                Shapes.Put(points, i * Sides + side, x + HalfWide * thick * Math.Cos(a), y - HalfHigh + HalfHigh * Math.Sign(up) * Math.Pow(Math.Abs(up), 0.4), z);
            }
        }
        return new Shapes.Shape { Points = points, Triangles = Shapes.Grid(Parts, Sides, Sides, false, true) };
    }

    /// <summary>Whether something at this place would be in its way.</summary>
    public static bool Blocks(Bridge bridge, double px, double py, double pz)
    {
        for (int i = 0; i <= Parts; i++)
        {
            Top(bridge, (double)i / Parts, out double x, out double y, out double z);
            if ((px - x) * (px - x) + (pz - z) * (pz - z) < 14 * 14 && py > y - 2 * HalfHigh - 6 && py < y + 12) return true;
        }
        return false;
    }
}
