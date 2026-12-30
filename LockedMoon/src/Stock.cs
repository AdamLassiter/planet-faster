using System;

namespace LockedMoon;

/// <summary>Buildings and ships from other places of the game that stand on the moon too, by the scene and the name that they have there. Only names: <see cref="Borrowed"/> fetches them.
/// tools/export-models.py knows the same list, for the map editor.</summary>
public static class Stock
{
    public static readonly (string scene, string[] names)[] Scenes =
    {
        ("Sector-Selenea_City01_Construct", new[] { "P_Small_Base_02", "P_Small_Tower_Room_04", "P_Pipes_Insert_03", "P_Crane_Construct", "P_Wall_Normal_04", "P_Wall_Normal_05", "P_Wall_Normal_Simple_03", "P_Circular_Plateform_02", "P_Metal_Pylon_01", "PlatformForLaunchPad", "BaseScreenSmall" }),
        ("Sector-Selenea_City02_Mine", new[] { "P_Small_Base_01", "Station Controle", "P_Corridor_Small_01", "P_Rover_Mark_01", "P_Drilling_Machine_03", "P_Container_02", "P_Container_03", "P_Char_Barrels_01", "P_Barrel_02", "P_Grid_Plateform_02", "WorldDoorClosed", "WreckPilar", "P_Technical_Cab_02", "Reactor_05_Front", "Bridge" }),
        ("Sector-Selenea_City03_SpatialPort", new[] { "P_Spaceship_Akorn_Mark_2", "P_Spaceship_Akorn_Body_1", "P_Reactor_02" }),
        ("Sector-ParadiseLost-Entry", new[] { "SM_obelisk_4" }),
        ("Ship_B_Interior_Sector", new[] { "Ship_B_Interior_1" }),
        ("Ship_B_Interior_Sector_2", new[] { "Ship_B_Interior_2" }),
    };

    /// <summary>The one whose door is meant to be shut.</summary>
    public const string Gate = "WorldDoorClosed";
    /// <summary>Doors stand open, and things that somebody could take elsewhere aren't there.</summary>
    static readonly string[] Leaves = { "Door_Left", "Door_Right", "Door_Bar", "WorldContainer", "WreckServer", "WreckSafe", "WorldLadder", "Cockpit_Platform" };

    public static bool Has(string name) => Array.Exists(Scenes, s => Array.IndexOf(s.names, name) >= 0);
    /// <summary>What lies about in the ships' doorways and corridors. Desks, tanks and machines along the walls stay. The exporter for the map editor reads this list too.</summary>
    static readonly string[] Litter = { "Wrecks", "Containers", "P_Chair_01", "P_Stool_01", "P_Table_01", "P_Table_02", "P_Yellow_Ladder_02", "P_Char_Double_01", "P_Container_03 (1)", "P_Container_03 (2)", "Pipe_Tube_01 (1)" };
    static bool Junk(string part, string of) => of.StartsWith("Ship_B_Interior", StringComparison.Ordinal) && Array.Exists(Litter, l => part == l || !l.EndsWith(")") && part.StartsWith(l + " (", StringComparison.Ordinal));
    /// <summary>The hull that belongs to a ship's rooms. The game doesn't show both.</summary>
    public static bool Hull(string part) => part == "Ship_B_reference";
    /// <summary>The longest of the game's corridors has a wall at its end. Without its second half it is open at both.</summary>
    static bool End(string part, string of) => of == "P_Corridor_Small_01" && part.EndsWith(" (1)", StringComparison.Ordinal);
    public static bool Leaf(string part, string of) => End(part, of) || Junk(part, of) || of != Gate && Array.Exists(Leaves, l => part.StartsWith(l, StringComparison.Ordinal));
}
