using System.Collections.Generic;
using HarmonyLib;
using SpaceCraft;
using Unity.Mathematics;
using UnityEngine;

namespace PlanetFaster.Patches;

[HarmonyPatch]
internal static class DroneStationPatches
{
    [HarmonyPrefix, HarmonyPatch(typeof(MachineDroneStation), nameof(MachineDroneStation.ReturnDroneToStation))]
    static bool Return(MachineDroneStation __instance, ref bool __result)
    {
        // Vanilla looks up the drone's component first, then finds the station full and returns false.
        if (!Settings.DroneStations || !__instance._inventory.IsFull()) return true;
        __result = false;
        return false;
    }

    [HarmonyPrefix, HarmonyPatch(typeof(Drone), nameof(Drone.SetClosestAvailableDroneStation))]
    static bool Closest(Drone __instance, HashSet<MachineDroneStation> allDroneStations, out MachineDroneStation __state)
    {
        __state = null;
        if (!Settings.DroneStations) return true;
        var before = __instance._associatedDroneStation;
        int planet = __instance.GetDronePlanetHash();
        MachineDroneStation closest = null;
        bool any = false, positionRead = false;
        float3 position = default;
        float best = float.MaxValue;
        foreach (var station in allDroneStations)
        {
            if (station.GetPlanetHash() != planet) continue;
            any = true;
            if (station.GetDroneStationInventory().IsFull()) continue;
            if (!positionRead) { position = __instance._droneRoot.transform.position; positionRead = true; }
            float d = math.distancesq(station.gameObject.transform.position, position);
            if (d < best) { best = d; closest = station; }
        }
        var chosen = closest ?? before;
        if (chosen == null && any) return true; // vanilla picks one at random
        if (Settings.Check) { __state = chosen; return true; }
        __instance._associatedDroneStation = chosen;
        return false;
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Drone), nameof(Drone.SetClosestAvailableDroneStation))]
    static void ClosestCheck(Drone __instance, MachineDroneStation __state)
    {
        if (Settings.Check && __state is object)
            Checks.Report("drone station", ReferenceEquals(__state, __instance._associatedDroneStation));
    }
}
