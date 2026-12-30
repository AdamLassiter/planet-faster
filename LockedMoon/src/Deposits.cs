using System;
using System.Collections.Generic;

namespace LockedMoon;

/// <summary>Where the ore lies. Only maths, like <see cref="Ground"/>.</summary>
public static class Deposits
{
    public struct Ore { public int Id; public string Group; public float X, Y, Z, Turn; }

    /// <summary>Metres out from the middle: where the near band ends, and where the middle one does.</summary>
    public const double NearBand = 600, MiddleBand = 900;

    /// <summary>Areas in metres west of the centre, negative for east. Each level of suit makes the next band bearable.</summary>
    public static readonly (string name, double from, double to, double reach)[] Areas =
    {
        ("landing place", -240, 240, 240), ("twilight", -Climate.Strip, Climate.Strip, Ground.WallStart),
        ("hot, near", Climate.Strip, NearBand, Ground.WallStart), ("hot, middle", NearBand, MiddleBand, Ground.WallStart), ("hot, deep", MiddleBand, Ground.WallStart, Ground.WallStart),
        ("cold, near", -NearBand, -Climate.Strip, Ground.WallStart), ("cold, middle", -MiddleBand, -NearBand, Ground.WallStart), ("cold, deep", -Ground.WallStart, -MiddleBand, Ground.WallStart),
        ("cold edge of the twilight", -Climate.Strip, -120, Ground.WallStart),
    };

    /// <summary>Patches of each ore in each of the areas above. The names are the game's own ids, spelled as it spells them.</summary>
    static readonly (string group, int[] patches)[] Loose =
    {
        ("Iron",      new[] { 6, 85, 12, 10, 14, 12, 10, 14, 0 }),
        ("Titanium",  new[] { 4, 50,  6,  6,  9,  6,  6,  9, 0 }),
        ("Magnesium", new[] { 4, 50,  6,  6,  9,  6,  6,  9, 0 }),
        ("Silicon",   new[] { 4, 50, 12, 10, 10,  4,  3,  3, 0 }),
        ("Cobalt",    new[] { 3, 40,  0,  0,  0, 16, 10, 12, 0 }),
        ("ice",       new[] { 0,  0,  0,  0,  0, 32, 28, 36, 16 }), // scarce where a new game starts
        ("Aluminium", new[] { 0, 12, 18, 12, 12,  0,  0,  0, 0 }),
        ("Sulfur",    new[] { 0,  0, 26, 16, 20,  0,  0,  0, 0 }),
        ("Iridium",   new[] { 0,  0, 20, 12, 12,  0,  0,  0, 0 }),
        ("Uranim",    new[] { 0,  0,  0, 18, 18,  0,  0,  0, 0 }),
        ("Osmium",    new[] { 0,  0,  0,  0,  0,  0, 24, 20, 0 }),
        ("Zeolite",   new[] { 0,  0,  0,  0,  0,  0,  0, 26, 0 }),
    };

    /// <summary>Saves remember mined pieces by number. Below 200 million is for objects that belong to a scene, and the game's own are 100 to 110 million.
    /// Each ore has its own range and its own random numbers for each area, so new ores or areas at the end, or more patches, leave the rest as they are.
    /// Versions before 0.4 used 150 million, with other places.</summary>
    const int FirstId = 160000000, IdsPerOre = 200000, IdsPerArea = 10000;
    const int PatchSize = 6;
    const double PatchRadius = 9;

    public static int PatchCount { get { int n = 0; foreach (var o in Loose) foreach (int p in o.patches) n += p; return n; } }

    /// <summary>Veins for ore extractors, in metres west and north of the centre. The hot side is west.</summary>
    public static readonly (string group, float west, float north)[] Veins =
    {
        ("Iron", 52, -322), ("Titanium", -180, 465), ("Silicon", 200, -900), ("Magnesium", -150, -1538),
        ("Aluminium", 480, 1125), ("Sulfur", 520, -675), ("Iridium", 500, 188), ("Uranim", 760, 750),
        ("Cobalt", -480, -750), ("ice", -500, 412), ("Osmium", -760, 75), ("Zeolite", -1250, -300),
        (OwnOre.Stillglass, 0, 900), ("Obsidian", 950, -350), ("Alloy", -1150, 520),
    };

    public static List<Ore> All()
    {
        var all = new List<Ore>();
        for (int ore = 0; ore < Loose.Length; ore++)
        {
            var (group, amounts) = Loose[ore];
            for (int area = 0; area < amounts.Length; area++) Scatter(area, amounts[area]);

            void Scatter(int area, int patches)
            {
                var (_, from, to, reach) = Areas[area];
                var random = new Random(7001 + ore * 100 + area); // the same sequence every time
                int id = FirstId + ore * IdsPerOre + area * IdsPerArea;
                for (int tries = 0; patches > 0 && tries < 10000; tries++)
                {
                    double west = from + random.NextDouble() * (to - from), north = (random.NextDouble() * 2 - 1) * reach;
                    // Pieces stay on the side their patch is on.
                    if (west - PatchRadius < from || west + PatchRadius > to || Math.Sqrt(west * west + north * north) + PatchRadius > reach) continue;
                    var patch = new List<Ore>();
                    for (int i = 0; i < 40 && patch.Count < PatchSize; i++)
                    {
                        double angle = random.NextDouble() * 2 * Math.PI, away = Math.Sqrt(random.NextDouble()) * PatchRadius;
                        double w = west + Math.Cos(angle) * away, n = north + Math.Sin(angle) * away, x = Ground.CentreX + n, z = Ground.CentreZ + w;
                        if (Math.Sqrt(w * w + n * n) < 20 || Slope(x, z) > 0.5 || Chasms.Near(x, z, Chasms.Over + 4)) continue;
                        patch.Add(new Ore { Id = id + patch.Count, Group = group, X = (float)x, Y = Ground.Height(x, z), Z = (float)z, Turn = (float)(random.NextDouble() * 360) });
                    }
                    if (patch.Count < PatchSize) continue;
                    all.AddRange(patch);
                    id += PatchSize;
                    patches--;
                }
            }
        }
        return all;
    }

    /// <summary>Versions before 0.2.3 stored every piece in the save, exactly on the ground and upright. Pieces a player drops come to rest otherwise.</summary>
    public static bool IsOldPiece(string group, float x, float y, float z, float tiltX, float tiltZ) =>
        Math.Abs(tiltX) < 1e-4 && Math.Abs(tiltZ) < 1e-4 && Array.Exists(Loose, o => o.group == group) && Math.Abs(y - Ground.Height(x, z)) < 0.02;

    /// <summary>Everything that is there from the start.</summary>
    public static List<Ore> AtStart() { var all = All(); all.RemoveAll(o => Ruins.Taken(o.X, o.Z) || Later.Takes(o.X, o.Z, 0.5) || Wrecks.Near(o.Z - Ground.CentreZ, o.X - Ground.CentreX, 0) || Hollows.InPlug(o.Z - Ground.CentreZ, o.X - Ground.CentreX) || Edits.Covers(o.Z - Ground.CentreZ, o.X - Ground.CentreX)); return all; }

    internal static double Slope(double x, double z)
    {
        double sx = Ground.Height(x + 1, z) - Ground.Height(x - 1, z), sz = Ground.Height(x, z + 1) - Ground.Height(x, z - 1);
        return Math.Sqrt(sx * sx + sz * sz) / 2;
    }
}
