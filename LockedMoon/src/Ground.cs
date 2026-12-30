using System;
using System.Threading.Tasks;

namespace LockedMoon;

/// <summary>The shape of the moon. Only maths, so it is the same on every computer and at every landing.
/// Changing it moves the ground under buildings in existing saves.</summary>
public static class Ground
{
    public const float CentreX = 400, CentreZ = 300, Size = 4500, MaxHeight = 600;
    public const int Points = 4097, TexturePoints = 2048; // per side
    public const float MinX = CentreX - Size / 2, MinZ = CentreZ - Size / 2;
    /// <summary>The crater wall around the map begins at the first distance from the centre and is steepest before the second.</summary>
    public const double WallStart = 1770, WallEnd = 2010;
    /// <summary>Behind the wall the ground levels out to this height, where the plain around the map continues it.</summary>
    public const float Outside = 340;
    const double Level = 130, Landing = 45, LandingBlend = 160;
    static readonly double LandingHeight = Natural(CentreX, CentreZ);

    /// <summary>Height in metres.</summary>
    public static float Height(double x, double z) => (float)Hollows.Carve(x, z, Open(x, z));

    /// <summary>The height as it would be without gullies and caves.</summary>
    public static double Open(double x, double z) => Wrecks.Press(x, z, Chasms.Carve(x, z, Surface(x, z)));

    /// <summary>The height as it would be without chasms, gullies and caves.</summary>
    public static float Surface(double x, double z)
    {
        double dx = x - CentreX, dz = z - CentreZ, distance = Math.Sqrt(dx * dx + dz * dz), h = Natural(x, z);
        // Great craters, but none near the landing place.
        double far = Smooth((distance - 900) / 500);
        if (far > 0) h += far * Craters(x, z, 1500, 260, 560, 0.8, 14, 0.13);
        if (distance < LandingBlend) h = LandingHeight + (h - LandingHeight) * Smooth((distance - Landing) / (LandingBlend - Landing));
        h += Valleys.Rise(x, z);
        double wall = Smooth((distance - WallStart) / (WallEnd - WallStart));
        if (wall > 0) h += wall * (210 + 60 * Noise(x / 140, z / 140, 9));
        double edge = Smooth((Math.Max(Math.Abs(dx), Math.Abs(dz)) - WallEnd) / (Size / 2 - 20 - WallEnd));
        h += (Outside - h) * edge;
        return (float)Math.Max(5, Math.Min(MaxHeight - 5, h));
    }

    static double Natural(double x, double z) =>
        Level + 45 * Noise(x / 620, z / 620, 1) + 16 * Noise(x / 210, z / 210, 2) + 3.5 * Noise(x / 55, z / 55, 3) + 0.7 * Noise(x / 13, z / 13, 4)
        + Craters(x, z, 760, 90, 260, 0.75, 11) + Craters(x, z, 260, 25, 85, 0.8, 12) + Craters(x, z, 90, 6, 26, 0.7, 13);

    /// <summary>At most one crater in each cell of a grid. A crater reaches less than one cell beyond its own, so the neighbours are enough.</summary>
    static double Craters(double x, double z, double cell, double minRadius, double maxRadius, double chance, int seed, double steepness = 0.22)
    {
        int cx = (int)Math.Floor(x / cell), cz = (int)Math.Floor(z / cell);
        double h = 0;
        for (int i = cx - 1; i <= cx + 1; i++)
            for (int j = cz - 1; j <= cz + 1; j++)
            {
                if (Random(i, j, seed) > chance) continue;
                double size = Random(i, j, seed + 100), radius = minRadius + (maxRadius - minRadius) * size * size;
                double dx = x - (i + Random(i, j, seed + 200)) * cell, dz = z - (j + Random(i, j, seed + 300)) * cell;
                double d = Math.Sqrt(dx * dx + dz * dz) / radius;
                if (d >= 1.9) continue;
                double depth = radius * steepness, rim = radius * 0.07;
                h += d < 1 ? -depth + (depth + rim) * Smooth((d - 0.25) / 0.75) : rim * (1 - Smooth((d - 1) / 0.9));
            }
        return h;
    }

    /// <summary>Heights from 0 to 1 as the engine wants them: [z, x].</summary>
    public static float[,] Heights()
    {
        var heights = new float[Points, Points];
        const double step = Size / (double)(Points - 1);
        Parallel.For(0, Points, j =>
        {
            for (int i = 0; i < Points; i++) heights[j, i] = (float)(Edits.Calculated(MinX + i * step, MinZ + j * step) + Edits.Raised(i, j)) / MaxHeight;
        });
        return heights;
    }

    /// <summary>How much of each ground texture to show: [z, x, texture]. Texture 0 is the cliff, 1 the plain ground, 2 stone.</summary>
    public static float[,,] Textures(float[,] heights, int layers)
    {
        var result = new float[TexturePoints, TexturePoints, layers];
        double pixel = Size / (double)TexturePoints, step = Size / (double)(Points - 1);
        Parallel.For(0, TexturePoints, j =>
        {
            for (int i = 0; i < TexturePoints; i++)
            {
                int hx = Math.Min(Points - 2, Math.Max(1, i * (Points - 1) / TexturePoints)), hz = Math.Min(Points - 2, Math.Max(1, j * (Points - 1) / TexturePoints));
                double sx = (heights[hz, hx + 1] - heights[hz, hx - 1]) * MaxHeight / (2 * step), sz = (heights[hz + 1, hx] - heights[hz - 1, hx]) * MaxHeight / (2 * step);
                double cliff = layers > 1 ? Smooth((Math.Sqrt(sx * sx + sz * sz) - 0.6) / 0.4) : 1;
                double stone = layers > 2 ? Smooth(Noise((MinX + i * pixel) / 70, (MinZ + j * pixel) / 70, 21) + 0.4) : 0;
                result[j, i, 0] = (float)cliff;
                if (layers > 1) result[j, i, 1] = (float)((1 - cliff) * (1 - stone));
                if (layers > 2) result[j, i, 2] = (float)((1 - cliff) * stone);
            }
        });
        return result;
    }

    /// <summary>A mix of grey and white blotches from 0 to 1 that repeats after each whole number.</summary>
    public static double Mottle(double u, double v)
    {
        double blotches = 0.6 * Repeating(u, v, 5, 31) + 0.35 * Repeating(u, v, 13, 32) + 0.2 * Repeating(u, v, 41, 33);
        return 0.34 + 0.5 * Smooth(blotches * 1.4 + 0.45) + 0.05 * Repeating(u, v, 128, 34);
    }

    internal static double Repeating(double u, double v, int cells, int seed)
    {
        u = (u - Math.Floor(u)) * cells; v = (v - Math.Floor(v)) * cells;
        int i = (int)u, j = (int)v, i1 = (i + 1) % cells, j1 = (j + 1) % cells;
        double a = Random(i, j, seed), b = Random(i1, j, seed), c = Random(i, j1, seed), d = Random(i1, j1, seed), s = Smooth(u - i), t = Smooth(v - j);
        return (a + (b - a) * s + (c - a) * t + (a - b - c + d) * s * t) * 2 - 1;
    }

    internal static double Smooth(double t) => t <= 0 ? 0 : t >= 1 ? 1 : t * t * (3 - 2 * t);

    /// <summary>Smooth noise from -1 to 1.</summary>
    internal static double Noise(double x, double z, int seed)
    {
        double fx = Math.Floor(x), fz = Math.Floor(z);
        int i = (int)fx, j = (int)fz;
        double u = Smooth(x - fx), v = Smooth(z - fz);
        double a = Random(i, j, seed), b = Random(i + 1, j, seed), c = Random(i, j + 1, seed), d = Random(i + 1, j + 1, seed);
        return (a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v) * 2 - 1;
    }

    /// <summary>The same number from 0 to 1 every time for the same place.</summary>
    internal static double Random(int i, int j, int seed)
    {
        unchecked
        {
            uint h = (uint)i * 374761393u + (uint)j * 668265263u + (uint)seed * 2246822519u;
            h = (h ^ (h >> 13)) * 1274126177u;
            h = (h ^ (h >> 16)) * 2654435769u;
            return (h ^ (h >> 15)) / 4294967296.0;
        }
    }
}
