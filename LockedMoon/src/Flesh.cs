using System;

namespace LockedMoon;

/// <summary>The sleeper's skin: dark purple, wrinkled, with veins under it. Only maths. Repeats without a seam.</summary>
public static class Flesh
{
    public const int Pixels = 1024;

    /// <summary>Colours and bumps, four bytes for each pixel.</summary>
    public static void Make(out byte[] colours, out byte[] bumps)
    {
        var height = new double[Pixels * Pixels];
        byte[] colour = new byte[Pixels * Pixels * 4], bump = new byte[Pixels * Pixels * 4];
        for (int y = 0; y < Pixels; y++)
            for (int x = 0; x < Pixels; x++)
            {
                double u = x / (double)Pixels, v = y / (double)Pixels;
                // Everything is bent a little, so that nothing lies along the squares of the noise.
                double bu = u + 0.035 * Ground.Repeating(u, v, 4, 91) + 0.012 * Ground.Repeating(u, v, 11, 92), bv = v + 0.035 * Ground.Repeating(u, v, 4, 93) + 0.012 * Ground.Repeating(u, v, 11, 94);
                double veins = Math.Max(Ridge(bu, bv, 5, 95, 0.09), 0.7 * Ridge(bu, bv, 11, 96, 0.13)), wrinkles = Ridge(bu, bv, 19, 97, 0.5), pores = Ground.Repeating(bu, bv, 73, 98);
                double patches = 0.5 + 0.5 * Ground.Repeating(bu, bv, 6, 99), h = height[y * Pixels + x] = 1.1 * veins - 0.55 * wrinkles + 0.13 * pores + 0.5 * patches;
                double shade = 0.62 + 0.34 * patches - 0.24 * wrinkles + 0.05 * pores;
                int at = (y * Pixels + x) * 4;
                colour[at] = Byte(shade * (0.25 + 0.07 * patches) + 0.08 * veins); // from violet to the red of raw flesh
                colour[at + 1] = Byte(shade * (0.09 + 0.02 * patches) + 0.02 * veins);
                colour[at + 2] = Byte(shade * (0.29 - 0.05 * patches) + 0.13 * veins);
                colour[at + 3] = 255;
            }
        for (int y = 0; y < Pixels; y++)
            for (int x = 0; x < Pixels; x++)
            {
                double dx = height[y * Pixels + (x + 1) % Pixels] - height[y * Pixels + (x + Pixels - 1) % Pixels], dy = height[(y + 1) % Pixels * Pixels + x] - height[(y + Pixels - 1) % Pixels * Pixels + x];
                double nx = -dx * 7, ny = -dy * 7, length = Math.Sqrt(nx * nx + ny * ny + 1);
                int at = (y * Pixels + x) * 4;
                bump[at] = Byte(nx / length * 0.5 + 0.5); bump[at + 1] = Byte(ny / length * 0.5 + 0.5); bump[at + 2] = Byte(0.5 / length + 0.5); bump[at + 3] = 255;
            }
        colours = colour; bumps = bump;
    }

    /// <summary>1 along winding lines, 0 away from them.</summary>
    static double Ridge(double u, double v, int cells, int seed, double wide) => Ground.Smooth(1 - Math.Abs(Ground.Repeating(u, v, cells, seed)) / wide);

    internal static byte Byte(double v) => (byte)Math.Max(0, Math.Min(255, v * 255));
}
