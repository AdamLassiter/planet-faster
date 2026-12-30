using System;

namespace LockedMoon;

/// <summary>Single plants out of the game's own buildings and tree groups. They are as high as their size says, in metres. Only names: <see cref="NatureScene"/> fetches them.
/// tools/export-models.py reads the same list, for the map editor.</summary>
public static class Nature
{
    /// <summary>What it is called here, whose model it comes from, and the name of that part of it.</summary>
    public static readonly (string name, string from, string part)[] All =
    {
        ("Nature_Grass", "Farm1", "SM_grass_field_11"),
        ("Nature_Fern", "FrogDisplayer1", "Fern1"),
        ("Nature_Leaves", "FrogDisplayer1", "Plant_9"),
        ("Nature_LowFern", "ButterflyFarm1", "Fern_A"),
        ("Nature_Blossom", "ButterflyFarm1", "Flower5"),
        ("Nature_Bloom", "ButterflyFarm1", "Flower1"),
        ("Nature_Coral", "FishFarm2", "Coral_15_2"),
        ("Nature_Tubes", "FishFarm2", "Coral2_1"),
        ("Nature_Mushroom", "Tree9Growable", "ShroomTree_01_3_PC"),
        ("Nature_TallMushroom", "Tree9Growable", "ShroomTree_01_1_PC"),
        ("Nature_RedTree", "Tree13Growable", "P_RedTree_01"),
        ("Nature_RedBush", "Tree13Growable", "P_RedTree_Small_01"),
        ("Nature_OldTree", "Tree8Growable", "Tree_07"),
        ("Nature_Trunk", "Tree14Growable", "Dead _trunk_01"),
        ("Nature_Spikes", "Tree2Growable", "Plant_10_1"),
        ("Nature_Bulb", "Tree4Growable", "Plant_16"),
    };

    public static bool Has(string name) => name != null && Array.Exists(All, n => n.name == name);
}
