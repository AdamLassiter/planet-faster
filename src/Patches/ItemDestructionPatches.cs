using System.Collections.Generic;
using System.Collections.ObjectModel;
using HarmonyLib;
using SpaceCraft;
using UnityEngine;

namespace PlanetFaster.Patches;

[HarmonyPatch]
internal static class ItemDestructionPatches
{
    [HarmonyPostfix, HarmonyPatch(typeof(Inventory), MethodType.Constructor, typeof(int), typeof(int), typeof(List<WorldObject>), typeof(HashSet<Group>), typeof(HashSet<Group>), typeof(int))]
    static void Created(Inventory __instance) => ItemIndex.AddAll(__instance);

    [HarmonyPrefix, HarmonyPatch(typeof(Inventory), nameof(Inventory.ClearContent))]
    static void Clearing(Inventory __instance)
    {
        var items = __instance.GetInsideWorldObjects();
        for (int i = 0; i < items.Count; i++) ItemIndex.Remove(__instance, items[i]);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Inventory), nameof(Inventory.AddItemInInventory))]
    static void Added(Inventory __instance, WorldObject worldObject, bool __result)
    {
        if (__result) ItemIndex.Add(__instance, worldObject);
    }

    // A save could list an item twice, so only forget it once it is really gone.
    static void Gone(Inventory inventory, WorldObject item)
    {
        if (!inventory.ContainWorldObject(item)) ItemIndex.Remove(inventory, item);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Inventory), nameof(Inventory.RemoveItem))]
    static void Removed(Inventory __instance, WorldObject worldObject, bool __result)
    {
        if (__result) Gone(__instance, worldObject);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Inventory), nameof(Inventory.RemoveItems), typeof(ReadOnlyCollection<WorldObject>))]
    static void RemovedMany(Inventory __instance, ReadOnlyCollection<WorldObject> worldObjects, bool __result)
    {
        if (!__result) return;
        for (int i = 0; i < worldObjects.Count; i++) Gone(__instance, worldObjects[i]);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Inventory), nameof(Inventory.DropObjectsIfNotEnoughSpace))]
    static void Dropped(Inventory __instance, List<WorldObject> __result)
    {
        foreach (var wo in __result) Gone(__instance, wo);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(InventoriesHandler), nameof(InventoriesHandler.SetAllWorldInventories))]
    static void AllSet(InventoriesHandler __instance)
    {
        foreach (var kv in __instance.GetAllInventories()) ItemIndex.AddAll(kv.Value);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(InventoriesHandler), nameof(InventoriesHandler.OnDestroy))]
    static void WorldClosed() => ItemIndex.Clear();

    [HarmonyPrefix, HarmonyPatch(typeof(InventoriesHandler), nameof(InventoriesHandler.DestroyInventory))]
    static void Destroying(InventoriesHandler __instance, int inventoryId, out Inventory __state) => __state = __instance.GetInventoryById(inventoryId);

    [HarmonyPostfix, HarmonyPatch(typeof(InventoriesHandler), nameof(InventoriesHandler.DestroyInventory))]
    static void DestroyedInventory(Inventory __state)
    {
        if (__state == null) return;
        var items = __state.GetInsideWorldObjects();
        for (int i = 0; i < items.Count; i++) ItemIndex.Remove(__state, items[i]);
    }

    [HarmonyPrefix, HarmonyPatch(typeof(InventoriesHandler), nameof(InventoriesHandler.RemoveFromInventoryWhenDeleted))]
    static bool RemoveDeleted(InventoriesHandler __instance, WorldObject worldObject)
    {
        if (!Settings.ItemDestruction) return true;
        var all = __instance.GetAllInventories();
        var found = ItemIndex.Find(all, worldObject);
        if (Settings.Check)
        {
            var expected = ItemIndex.FindVanilla(all, worldObject);
            Checks.Report("item lookup", ReferenceEquals(expected, found), $"item {worldObject.GetId()}: inventory {found?.GetId()}, vanilla {expected?.GetId()}");
            found = expected;
        }
        if (found != null) __instance.RemoveItemFromInventory(worldObject, found);
        return false;
    }
}
