using System;
using BepInEx.Configuration;
using BepInEx.Logging;

namespace PlanetFaster;

/// <summary>Values from the config file. The fast paths re-read these fields, so edits to the file apply without a restart.</summary>
internal static class Settings
{
    public static bool RangeSearch = true;
    public static bool ItemDestruction = true;
    public static bool DroneStations = true;
    public static bool SoloNetworkSync = true;
    public static bool Logistics = true;
    public static bool ObjectHiding = false;
    public static bool VehicleWake = true;
    public static bool OptimizerUpdates = true;
    public static bool AutoCrafters = true;
    public static bool Check;

    /// <summary>Tweaks. Read once at startup; when one is off, nothing is patched for it.</summary>
    public static bool RecyclerFuses, DroneCargoIcons, DeconstructDroneStations;
    public static float DroneCargoIconSize = 1f;

    public static ManualLogSource Log;

    public static void Bind(ConfigFile c)
    {
        Live(c, "Optimisations", "RangeSearch", true, v => RangeSearch = v,
            "Auto-crafters and optimizers on planets you are not on search a list of placed objects instead of every object in the save.");
        Live(c, "Optimisations", "ItemDestruction", true, v => ItemDestruction = v,
            "Find the inventory holding a destroyed item through an index instead of scanning every inventory.");
        Live(c, "Optimisations", "DroneStations", true, v => DroneStations = v,
            "Make a drone's attempt to dock at a full station cheap.");
        Live(c, "Optimisations", "SoloNetworkSync", true, v => SoloNetworkSync = v,
            "Skip position sync while no other player is connected.");
        Live(c, "Optimisations", "Logistics", true, v => Logistics = v,
            "Look up suppliers by item instead of scanning all of them for each demand.");
        Live(c, "Optimisations", "ObjectHiding", false, v => ObjectHiding = v,
            "While you move, run the ray checks that decide which buildings are hidden behind others as one batch on all cores.");
        Live(c, "Optimisations", "VehicleWake", true, v => VehicleWake = v,
            "Remove the freeze when you come near a parked vehicle: skip its search of the whole world for an object that was never created.");
        Live(c, "Optimisations", "OptimizerUpdates", true, v => OptimizerUpdates = v,
            "Machine optimizers search once per update instead of once per fuse, share what they find with their neighbours, and restart each machine's timer and the energy update once. Mostly shortens world loading.");
        Live(c, "Optimisations", "AutoCrafters", true, v => AutoCrafters = v,
            "Auto-crafters stop searching once they have their ingredients, and remember which inventories each building has.");
        Live(c, "Debug", "CheckMode", false, v => Check = v,
            "Run the vanilla and fast versions together, use the vanilla result and log any difference. Slower than vanilla.");
        RecyclerFuses = c.Bind("Tweaks", "RecyclerFuses", false,
            "NOT VANILLA: production fuses in machine optimizers also speed up T2 recycling machines in range. They count towards the machines each fuse can affect. Needs a game restart.").Value;
        DroneCargoIcons = c.Bind("Tweaks", "DroneCargoIcons", false,
            "Show the item each drone is carrying in front of it on the map. Host only. Needs a game restart.").Value;
        Live(c, "Tweaks", "DroneCargoIconSize", 1f, v => DroneCargoIconSize = v,
            "Size of those icons. Applies the next time the map is opened.");
        DeconstructDroneStations = c.Bind("Tweaks", "DeconstructDroneStations", false,
            "NOT VANILLA: a drone station with drones inside can be deconstructed while the planet has another one. Its drones fly out first. Needs a game restart.").Value;
    }

    /// <summary>Sets the field now and whenever the config file changes.</summary>
    static void Live<T>(ConfigFile c, string section, string name, T byDefault, Action<T> set, string description)
    {
        var entry = c.Bind(section, name, byDefault, description);
        set(entry.Value);
        c.ConfigReloaded += (_, __) => set(entry.Value);
        entry.SettingChanged += (_, __) => set(entry.Value);
    }
}
