using System;
using System.Collections.Generic;
using System.IO;

namespace PlanetFaster;

/// <summary>Where the named places of one planet are, as points at which something of theirs stands. Written by tools/place-names.py.</summary>
internal sealed class PlaceMap
{
    const float Reach = 130f, Side = 65f, Flat = 1.5f; // a difference in height counts more, so that a cave isn't the land above it
    const float Certain = 0.65f;

    struct Point { public short X, Y, Z; public byte Name; }

    string[] _names;
    readonly Dictionary<(int, int), List<Point>> _cells = new Dictionary<(int, int), List<Point>>();

    /// <summary>The map of a planet, or null if it has none.</summary>
    public static PlaceMap Read(Stream file, string planet)
    {
        using (var r = new BinaryReader(file))
        {
            PlaceMap found = null;
            for (int planets = r.ReadInt32(); planets > 0; planets--)
            {
                var map = new PlaceMap();
                bool wanted = r.ReadString() == planet;
                map._names = new string[r.ReadByte()];
                for (int i = 0; i < map._names.Length; i++) map._names[i] = r.ReadString();
                for (int points = r.ReadInt32(); points > 0; points--)
                {
                    var p = new Point { X = r.ReadInt16(), Y = r.ReadInt16(), Z = r.ReadInt16(), Name = r.ReadByte() };
                    if (!wanted) continue;
                    var cell = Cell(p.X, p.Z);
                    if (!map._cells.TryGetValue(cell, out var list)) map._cells.Add(cell, list = new List<Point>());
                    list.Add(p);
                }
                if (wanted) found = map;
            }
            return found;
        }
    }

    static (int, int) Cell(float x, float z) => ((int)Math.Floor(x / Side), (int)Math.Floor(z / Side));

    /// <summary>The place around a spot, or null in the open and on borders. What is close counts most.</summary>
    public string At(float x, float y, float z)
    {
        var weights = new float[_names.Length];
        float all = 0f;
        var (cx, cz) = Cell(x, z);
        for (int i = cx - 2; i <= cx + 2; i++)
            for (int k = cz - 2; k <= cz + 2; k++)
            {
                if (!_cells.TryGetValue((i, k), out var list)) continue;
                foreach (var p in list)
                {
                    float dx = p.X - x, dy = (p.Y - y) * Flat, dz = p.Z - z, d = dx * dx + dy * dy + dz * dz;
                    if (d > Reach * Reach) continue;
                    float w = 1f / (d + 100f);
                    weights[p.Name] += w; all += w;
                }
            }
        int best = 0;
        for (int i = 1; i < weights.Length; i++) if (weights[i] > weights[best]) best = i;
        return all > 0f && weights[best] >= all * Certain ? _names[best] : null;
    }
}
