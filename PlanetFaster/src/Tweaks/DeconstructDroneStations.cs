using HarmonyLib;
using SpaceCraft;

namespace PlanetFaster.Tweaks;

/// <summary>
/// Lets a drone station be deconstructed with drones inside while its planet has another station. Every station has its own
/// inventory, and vanilla destroys a deconstructed machine's contents, so the drones are released first.
/// </summary>
[HarmonyPatch]
internal static class DeconstructDroneStations
{
    /// <summary>Runs on the host for every player's request.</summary>
    [HarmonyPostfix, HarmonyPatch(typeof(ActionDeconstructible), nameof(ActionDeconstructible.CheckDeconstructOnServer))]
    static void Allow(ActionDeconstructible __instance, ref DeconstructStatus __result)
    {
        if (__result != DeconstructStatus.InventoryNotEmpty) return;
        if (!__instance.gameObjectRoot.TryGetComponent<MachineDroneStation>(out var station) || station._inventory == null) return;
        if (station.GetNumberOfDronesInStation() != station._inventory.GetInsideWorldObjects().Count) return; // something else inside
        if (HasOtherStation(station)) __result = DeconstructStatus.Ok;
    }

    static bool HasOtherStation(MachineDroneStation station)
    {
        foreach (var other in Managers.GetManager<LogisticManager>()._allDroneStations)
        {
            if (other == null || other == station || other.GetPlanetHash() != station.GetPlanetHash()) continue;
            var network = other.GetComponentInParent<GroupNetworkBase>(true);
            if (network == null || !network._isDestroying) return true; // two being deconstructed together don't count for each other
        }
        return false;
    }

    /// <summary>Right before the station is destroyed, so no drone can dock again in between.</summary>
    [HarmonyPrefix, HarmonyPatch(typeof(GroupNetworkBase), nameof(GroupNetworkBase.FinalDeconstructServer))]
    static void ReleaseDrones(GroupNetworkBase __instance)
    {
        if (!__instance.TryGetComponent<MachineDroneStation>(out var station) || station._inventory == null) return;
        var logistics = Managers.GetManager<LogisticManager>();
        logistics.RemoveDroneStation(station); // released drones must not pick this one
        int released = 0;
        for (int i = station._inventory.GetInsideWorldObjects().Count; i > 0; i--)
        {
            var go = station.TryToReleaseOneDrone();
            if (go == null) break;
            released++;
            var drone = go.GetComponentInChildren<Drone>(true);
            drone._associatedDroneStation = null;
            drone.AddDroneToFleet();
            if (drone.GetLogisticTask() == null) drone.SetLogisticTask(null, logistics._allDroneStations);
        }
        int left = station._inventory.GetInsideWorldObjects().Count;
        if (left > 0) Settings.Log?.LogError($"DeconstructDroneStations: {left} drones could not be released.");
        else if (released > 0) Settings.Log?.LogInfo($"DeconstructDroneStations: released {released} drones.");
    }

    /// <summary>A drone already on its way here must not enter once the station is gone from the list.</summary>
    [HarmonyPrefix, HarmonyPatch(typeof(MachineDroneStation), nameof(MachineDroneStation.ReturnDroneToStation))]
    static bool KeepOut(MachineDroneStation __instance, ref bool __result)
    {
        if (Managers.GetManager<LogisticManager>()._allDroneStations.Contains(__instance)) return true;
        __result = false;
        return false;
    }
}
