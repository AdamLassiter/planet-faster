using System;

namespace LockedMoon;

/// <summary>Names of places, shown to a player who comes there. Only facts and maths.</summary>
public static class Areas
{
    /// <summary>The name of a place, or null.</summary>
    public static string At(double west, double north, double index, Func<int, bool> wet)
    {
        foreach (var site in Ruins.Sites)
            if (site.Level > 0 && Within(site.West, site.North, site.Level + 22)) return site.Name;
        double x = Ground.CentreX + north, z = Ground.CentreZ + west;
        if (Later.At(west, north) is Later.Place place) return place.Name;
        foreach (var chasm in Chasms.All)
            if (index >= chasm.Release && Chasms.Openness(chasm, x, z) > 0.25) return chasm.Name;
        foreach (var water in Waters.All)
            if (Waters.Inside(water, x, z) && Ground.Height(x, z) < water.Full + 3 && wet(water.Number)) return water.Name;
        return null;

        bool Within(double w, double n, double reach) => (west - w) * (west - w) + (north - n) * (north - n) < reach * reach;
    }

    public static string Text(string name) => "LockedMoon_Area_" + name;
}
