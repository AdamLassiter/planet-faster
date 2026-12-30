using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace LockedMoon;

[BepInPlugin("lockedmoon", "LockedMoon", "0.25.0")]
public class Plugin : BaseUnityPlugin
{
    internal static ManualLogSource Log;
    internal static ConfigEntry<bool> AllSaves;
    internal static ConfigEntry<float> GroundCover;

    void Awake()
    {
        Log = Logger;
        AllSaves = Config.Bind("General", "AllSaves", false,
            "Offer the moon as a rocket destination in every save. A save that has visited the moon no longer loads without this mod. " +
            "When off, only saves that started on the moon or have \"moon\" in their name can go there.");
        GroundCover = Config.Bind("Graphics", "GroundCover", 1f, new ConfigDescription(
            "How much lies and grows on the ground near you: stones, frost, puddles, grass. 0 turns it off. Only changes what you see, so players can have different values.", new AcceptableValueRange<float>(0, 1)));
        // All or nothing: half of these patches would be worse than none.
        var harmony = new Harmony("lockedmoon");
        try { harmony.PatchAll(typeof(Plugin).Assembly); Log.LogInfo("The moon is ready."); }
        catch (System.Exception e) { harmony.UnpatchSelf(); Log.LogError($"Turned off, probably because of a game update. {e}"); }
    }
}
