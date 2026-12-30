using System;
using System.Collections.Generic;

namespace LockedMoon;

/// <summary>Pieces of ground that rise from the West Chasm when its limb lets go, and then stay where they are.
/// The first five make a way across, above the lava. The rest lead up from the middle one. Tendrils join them (see <see cref="Tendrils.Ways"/>). Only maths.</summary>
public static class Chunks
{
    public struct Chunk
    {
        public int Number;
        public double X, Z, Radius;
        /// <summary>Where the middle of its top ends up.</summary>
        public double Top;
    }

    /// <summary>Where the way crosses, along the chasm, and how far apart its pieces are.</summary>
    const double Crossing = 120, Apart = 25;
    const int Across = 5;

    /// <summary>Along the chasm, across it, height above the way, and radius.</summary>
    static readonly (double along, double across, double up, double radius)[] Higher = { (84, 15, 12, 13), (46, -14, 26, 15), (4, 13, 41, 16), (-40, -12, 56, 17), (-90, 8, 71, 23) };

    public static readonly Chunk[] All = Lay();

    static double[] Rim(int side)
    {
        double across = Chasms.All[1].HalfWidth + 5;
        Chasms.Place(Chasms.All[1], Crossing, side * across, out double x, out double z);
        return new[] { x, (double)Ground.Height(x, z), z };
    }

    static Chunk[] Lay()
    {
        var all = new List<Chunk>();
        double east = Rim(-1)[1], west = Rim(1)[1];
        for (int i = 0; i < Across; i++)
        {
            double across = (i - (Across - 1) / 2.0) * Apart, t = (across / Chasms.All[1].HalfWidth + 1) / 2;
            Chasms.Place(Chasms.All[1], Crossing + (i % 2 == 0 ? 3 : -4), across, out double x, out double z);
            all.Add(new Chunk { Number = i, X = x, Z = z, Radius = 9 + 1.6 * Ground.Random(i, 0, 160), Top = east + (west - east) * t + 2 * Math.Sin(Math.PI * t) });
        }
        double from = all[Across / 2].Top;
        foreach (var (along, across, up, radius) in Higher)
        {
            Chasms.Place(Chasms.All[1], along, across, out double x, out double z);
            all.Add(new Chunk { Number = all.Count, X = x, Z = z, Radius = radius, Top = from + up });
        }
        return all.ToArray();
    }

    /// <summary>What the tendrils join: from rim to rim, and from the middle upwards. Each end lies on level ground.</summary>
    public static IEnumerable<(double[] from, double[] to)> Links
    {
        get
        {
            yield return Link(Rim(-1), 0, All[0]);
            for (int i = 1; i < Across; i++) yield return Link(null, i - 1, All[i]);
            var last = Link(Rim(1), 0, All[Across - 1]); yield return (last.to, last.from);
            yield return Link(null, Across / 2, All[Across]);
            for (int i = Across + 1; i < All.Length; i++) yield return Link(null, i - 1, All[i]);
        }
    }

    static (double[] from, double[] to) Link(double[] rim, int before, Chunk to)
    {
        var from = rim == null ? All[before] : default;
        double ax = rim == null ? from.X : rim[0], ay = rim == null ? from.Top : rim[1], az = rim == null ? from.Z : rim[2];
        double dx = to.X - ax, dz = to.Z - az, d = Math.Sqrt(dx * dx + dz * dz), a = rim == null ? from.Radius * 0.6 : 0, b = to.Radius * 0.6;
        return (new[] { ax + dx / d * a, ay - (rim == null ? 0.26 : 0), az + dz / d * a }, new[] { to.X - dx / d * b, to.Top - 0.26, to.Z - dz / d * b });
    }

    public const int Sides = 28, TopRings = 5, UnderRings = 6;
    public const double RiseSeconds = 90;

    /// <summary>A point on its surface, relative to the middle of its top. Rings go out over the top and back in underneath.</summary>
    public static void Point(Chunk chunk, int ring, int side, out double x, out double y, out double z)
    {
        double angle = 2 * Math.PI * (side % Sides) / Sides, outline = chunk.Radius * (1 + 0.16 * Ground.Noise(Math.Cos(angle) * 1.7 + 5, Math.Sin(angle) * 1.7 + 5, 60 + chunk.Number));
        double r;
        if (ring <= TopRings) { r = (double)ring / TopRings; y = -1.2 * r * r * r; }
        else
        {
            double down = (double)(ring - TopRings) / UnderRings;
            r = 1 - down * down * 0.6 - down * 0.4;
            y = -1.2 - chunk.Radius * (1.05 * down + 0.16 * down * Ground.Noise(angle * 2, down * 4, 70 + chunk.Number));
        }
        x = Math.Cos(angle) * outline * r;
        z = Math.Sin(angle) * outline * r;
    }

    const int FirstId = 171000000;

    /// <summary>The chest on the highest one.</summary>
    public static readonly Ruins.Chest Prize = new Ruins.Chest { Id = 172000300, Gold = true, Loot = new[] { "PulsarQuartz", "PulsarQuartz", "FusionEnergyCell", OwnOre.Stillglass, OwnOre.Stillglass, "Mutagen3", "TerraTokens1000" } };

    /// <summary>The ore on top of a chunk that has settled.</summary>
    public static List<Deposits.Ore> Ore(Chunk chunk)
    {
        var all = new List<Deposits.Ore>();
        var random = new Random(9100 + chunk.Number);
        string[] groups = { "Iridium", "Uranim", OwnOre.Stillglass };
        if (chunk.Number < Across) return all; // a way, and nothing to stumble over
        for (int i = 0; i < 15; i++)
        {
            double angle = random.NextDouble() * 2 * Math.PI, part = Math.Sqrt(random.NextDouble()) * 0.5 + 0.22;
            all.Add(new Deposits.Ore
            {
                Id = FirstId + chunk.Number * 100 + i, Group = groups[i < 7 ? 0 : i < 13 ? 1 : 2], Turn = (float)(random.NextDouble() * 360),
                X = (float)(chunk.X + Math.Cos(angle) * chunk.Radius * part), Z = (float)(chunk.Z + Math.Sin(angle) * chunk.Radius * part), Y = (float)(chunk.Top - 1.2 * part * part * part),
            });
        }
        return all;
    }
}
