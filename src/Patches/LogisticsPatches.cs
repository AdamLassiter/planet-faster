using System.Collections;
using HarmonyLib;
using SpaceCraft;

namespace PlanetFaster.Patches;

[HarmonyPatch]
internal static class LogisticsPatches
{
    [HarmonyPostfix]
    [HarmonyPatch(typeof(LogisticEntity), nameof(LogisticEntity.SetSupplyGroups))]
    [HarmonyPatch(typeof(LogisticEntity), nameof(LogisticEntity.AddSupplyGroup))]
    [HarmonyPatch(typeof(LogisticEntity), nameof(LogisticEntity.RemoveSupplyGroup))]
    [HarmonyPatch(typeof(LogisticEntity), nameof(LogisticEntity.ClearSupplyGroups))]
    [HarmonyPatch(typeof(LogisticEntity), nameof(LogisticEntity.SetDemandGroups))]
    [HarmonyPatch(typeof(LogisticEntity), nameof(LogisticEntity.AddDemandGroup))]
    static void SupplyChanged(LogisticEntity __instance) => SupplyIndex.GroupsChanged(__instance);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(LogisticManager), nameof(LogisticManager.SetInventoryStatusInLogistics))]
    [HarmonyPatch(typeof(LogisticManager), nameof(LogisticManager.RemoveInventoryFromLogistics))]
    static void SuppliersChanged(LogisticManager __instance) => SupplyIndex.ListChanged(__instance._supplyInventories);

    [HarmonyPrefix, HarmonyPatch(typeof(LogisticManager), nameof(LogisticManager.SetLogisticTasks))]
    static bool SetTasks(LogisticManager __instance, ref IEnumerator __result)
    {
        if (!Settings.Logistics) return true;
        __result = LogisticTasks.Run(__instance);
        return false;
    }
}
