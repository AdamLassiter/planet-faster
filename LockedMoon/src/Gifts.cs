using System;
using System.Collections.Generic;

namespace LockedMoon;

/// <summary>Stillglass that the sleeper leaves for whoever is kind to it. Only facts and maths.</summary>
public static class Gifts
{
    /// <summary>Written into saves when a piece is taken. Never change it.</summary>
    const int FirstId = 173000000;

    /// <summary>What has to have happened, and where it leaves something: at a button or container, in metres around it.</summary>
    static readonly (string flag, int pieces, double near, double far)[] Plan =
    {
        (Ending.Beaten, 6, 2.5, 5.5), (Ending.Flag(Ending.WarmWest), 8, 3, 7), (Ending.Flag(Ending.WarmEast), 8, 3, 7), (Ending.Flag(Outcome.Waking), 16, 3, 8),
    };

    public static int Count => Plan.Length;
    public static string Flag(int number) => Plan[number].flag;

    public static List<Deposits.Ore> At(int number)
    {
        var (flag, pieces, near, far) = Plan[number];
        double west = 0, north = 0; bool found = false;
        foreach (var site in Ruins.Sites)
        {
            if (flag == Ending.Beaten) foreach (var (starts, w, n) in site.Buttons) if (starts == Outcome.None) { west = site.West + w; north = site.North + n; found = true; }
            foreach (var (slot, w, n) in site.Slots)
                if (Ending.Flag(slot) == flag || slot == Ending.Feeding && flag == Ending.Flag(Outcome.Waking)) { west = site.West + w; north = site.North + n; found = true; }
        }
        if (!found) throw new InvalidOperationException("no place for " + flag);
        var random = new Random(8200 + number);
        var all = new List<Deposits.Ore>();
        for (int i = 0; i < pieces; i++)
        {
            double angle = 2 * Math.PI * (i + 0.6 * random.NextDouble()) / pieces, away = near + (far - near) * random.NextDouble();
            double x = Ground.CentreX + north + Math.Sin(angle) * away, z = Ground.CentreZ + west + Math.Cos(angle) * away;
            all.Add(new Deposits.Ore { Id = FirstId + number * 100 + i, Group = OwnOre.Stillglass, X = (float)x, Y = Ground.Height(x, z), Z = (float)z, Turn = (float)(random.NextDouble() * 360) });
        }
        return all;
    }
}
