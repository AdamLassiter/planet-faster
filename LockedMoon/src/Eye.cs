using System;

namespace LockedMoon;

/// <summary>When the sleeper's eye opens, and where it looks. Only maths, from the time all players share, so everyone sees the same.</summary>
public static class Eye
{
    public const double Radius = 13;
    /// <summary>One, a wait, two, a wait.</summary>
    public const double BeatSeconds = 7;
    public static readonly double[] Beats = { 0.5, 3.5, 4.1 };
    /// <summary>How far the flesh around it reaches.</summary>
    public const double Widest = 37;

    /// <summary>How far it reaches in one direction, north and west. To the south it is narrow, where glass is asked for.</summary>
    public static double Body(double north, double west) => 23 + 11 * Ground.Smooth((north + 0.88) / 0.5) + 3 * Ground.Smooth((north + 0.8) / 0.4) * Ground.Noise(north * 2.6 + 8, west * 2.6 + 8, 193);

    const double Slot = 90, Shift = 30, Lids = 0.35;

    /// <summary>From 0, closed, to 1, open. It opens for one or two seconds and then stays closed for one or two minutes.</summary>
    public static double Open(double time, out double turn, out double tilt)
    {
        int slot = (int)Math.Floor(time / Slot);
        double start = slot * Slot + Shift * Ground.Random(slot, 0, 51), length = 1 + Ground.Random(slot, 1, 51), t = time - start;
        turn = 360 * Ground.Random(slot, 2, 51);
        tilt = 28 * Ground.Random(slot, 3, 51);
        return t < 0 || t > length + 2 * Lids ? 0 : Math.Min(1, Math.Min(t, length + 2 * Lids - t) / Lids);
    }
}
