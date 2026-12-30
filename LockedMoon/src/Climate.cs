using System;

namespace LockedMoon;

public enum Danger { None, Heat, Cold }

/// <summary>The moon doesn't turn: west always faces the sun, east never does. Between them runs a strip of twilight.
/// On the game's map up, or north, is higher x, and west is higher z. "West" here is metres west of the centre.
/// Only maths, like <see cref="Ground"/>.</summary>
public static class Climate
{
    /// <summary>Health lost each second once the gauge is full, besides what the game takes. From full health that leaves about twelve seconds.</summary>
    public const double HurtPerSecond = 6;
    /// <summary>Metres from the middle of the twilight strip to its edges, and to where the light stops changing.</summary>
    public const double Strip = 340, Deepest = 1425;
    /// <summary>Metres from the middle to where the danger begins now. It grows with the stages; the ore stays where it is.</summary>
    public static double Safe = Strip;
    /// <summary>The size of the strip once the moon turns: no place is dangerous any more.</summary>
    public const double Everywhere = 1e6;
    /// <summary>From 0, held still, to 1, turning with normal days.</summary>
    public static float Turned;
    /// <summary>Metres from there to where the danger is greatest.</summary>
    const double Grows = 660;
    /// <summary>Seconds a player lasts without protection at the edge of the strip and at the far side.</summary>
    const double HeatEdge = 50, HeatDeep = 5, ColdEdge = 80, ColdDeep = 8;

    public static Danger SideAt(double west) => west > Safe ? Danger.Heat : west < -Safe ? Danger.Cold : Danger.None;

    /// <summary>Seconds until the gauge is full, without protection.</summary>
    public static double SecondsToLast(double west)
    {
        var side = SideAt(west);
        if (side == Danger.None) return double.PositiveInfinity;
        double depth = Math.Min(1, (Math.Abs(west) - Safe) / Grows);
        // Each step outwards shortens the time by the same share, so it soon gets serious.
        return side == Danger.Heat ? HeatEdge * Math.Pow(HeatDeep / HeatEdge, depth) : ColdEdge * Math.Pow(ColdDeep / ColdEdge, depth);
    }

    /// <summary>From 0, full day, to 1, full night.</summary>
    public static double Night(double west)
    {
        double strip = Math.Min(Safe, 1180); // while the moon starts to turn, it fades from the last stage's light
        double t = Math.Max(0, Math.Min(1, (strip * 1.3 - west) / (strip * 2.9)));
        return t * t * (3 - 2 * t);
    }

    /// <summary>The sun's height above the horizon in degrees. Never low, although it would be
    /// in the twilight: grazing light turns every gentle rise into a bright and a dark band.</summary>
    public static double SunHeight(double west)
    {
        double t = Math.Max(0, Math.Min(1, (west + Strip) / (Deepest + Strip)));
        return 32 + 28 * t;
    }
}
