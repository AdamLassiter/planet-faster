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
    public static bool Autosave = true;
    public static bool Check;

    /// <summary>Graphics. The defaults look exactly like vanilla, except after changing the quality level.</summary>
    public static bool QualityChange = true, SharperTextures;
    public static float DetailDistance = 1f, ShadowDistance = 1f;

    /// <summary>Tweaks. Read once at startup; when one is off, nothing is patched for it.</summary>
    public static bool RecyclerFuses, DroneCargoIcons, DeconstructDroneStations, SpinningParts, PickBuilding, PinnedHotbar, CopyLogistics, ItemsInRange, BottleneckFinder, FindItem, ProductionRates, PlaceNames;
    public static string PickBuildingKey, OverviewKey;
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
        Live(c, "Optimisations", "Autosave", true, v => Autosave = v,
            "Autosaves only pause the game to copy the world, and write the file in the background. Saves you start yourself stay as they are.");
        Live(c, "Graphics", "QualityChange", true, v => QualityChange = v,
            "Fix: after changing the graphics quality in a loaded world, use the new level's detail distance instead of sliding back to the old one, which made objects vanish close by.");
        Live(c, "Graphics", "DetailDistance", 1f, v => DetailDistance = v,
            "How far away objects keep their detail, as a multiple of the current quality level. 1 is vanilla, 1.5 to 2 is a visible improvement in large bases. Costs FPS.");
        Live(c, "Graphics", "ShadowDistance", 1f, v => ShadowDistance = v,
            "How far away shadows are drawn, as a multiple of the current quality level. 1 is vanilla. Higher values cost FPS and make near shadows a little softer.");
        Live(c, "Graphics", "SharperTextures", false, v => SharperTextures = v,
            "Keep more full-size textures in graphics memory (up to a quarter of it), and filter textures seen at an angle as sharply as possible.");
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
        SpinningParts = Tweak(c, "SpinningParts", "Fans, rotors and other spinning parts stand still while they are outside the picture.");
        PickBuilding = Tweak(c, "PickBuilding", "Press a key on a building to start placing the same one. The copy gets its recipe and logistics settings. Normal costs and unlocks apply.");
        Live(c, "Tweaks", "PickBuildingKey", "<Mouse>/middleButton", v => PickBuildingKey = v,
            "Key for PickBuilding, for example <Mouse>/middleButton or <Keyboard>/b. The middle button also switches to the third person view in the game; it still does when you aim at no building.");
        PinnedHotbar = Tweak(c, "PinnedHotbar", "Pinned buildings get the number keys 1 to 9. Pressing one starts placing that building instead of playing an emote.");
        CopyLogistics = Tweak(c, "CopyLogistics", "Ctrl+C and Ctrl+V in a container's window copy its demand, supply and priority to another container.");
        ItemsInRange = Tweak(c, "ItemsInRange", "The auto-crafter window lists the items in range with their amounts instead of the containers. Host only.");
        BottleneckFinder = Tweak(c, "BottleneckFinder", "Overview window: which auto-crafters stand still and why, which demanded items nobody supplies, and where drones are short. Host only.");
        FindItem = Tweak(c, "FindItem", "Overview window: search for an item, see how many each planet has, and mark every container that holds some. Host only.");
        ProductionRates = Tweak(c, "ProductionRates", "Overview window: items made and used per minute, and when they run out. Host only.");
        PlaceNames = Tweak(c, "PlaceNames", "Show the name of a place the first time you come there after loading a world. English only.");
        Live(c, "Tweaks", "OverviewKey", "<Keyboard>/f6", v => OverviewKey = v,
            "Key that opens the overview window of BottleneckFinder, FindItem and ProductionRates.");
    }

    static bool Tweak(ConfigFile c, string name, string description) => c.Bind("Tweaks", name, false, description + " Needs a game restart.").Value;

    /// <summary>Sets the field now and whenever the config file changes.</summary>
    static void Live<T>(ConfigFile c, string section, string name, T byDefault, Action<T> set, string description)
    {
        var entry = c.Bind(section, name, byDefault, description);
        set(entry.Value);
        c.ConfigReloaded += (_, __) => set(entry.Value);
        entry.SettingChanged += (_, __) => set(entry.Value);
    }
}
