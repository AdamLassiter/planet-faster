using System;
using System.Collections.Generic;
using HarmonyLib;
using SpaceCraft;
using Unity.Netcode;
using UnityEngine;

namespace PlanetFaster.Patches;

[HarmonyPatch]
internal static class RangeSearchPatches
{
    static List<WorldObject> _spare = new List<WorldObject>();

    static Dictionary<int, WorldObject> All => WorldObjectsHandler.Instance?.GetAllWorldObjects();

    [HarmonyPostfix, HarmonyPatch(typeof(WorldObject), nameof(WorldObject.SetGameObject))]
    static void GameObjectSet(WorldObject __instance)
    {
        var all = All;
        if (all != null) PlacedObjects.Update(all, __instance);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(WorldObject), nameof(WorldObject.SetPositionAndRotation))]
    [HarmonyPatch(typeof(WorldObject), nameof(WorldObject.SetPlanetHash))]
    static void PlanetSet(WorldObject __instance) => PlacedObjects.Moved(__instance);

    [HarmonyPostfix, HarmonyPatch(typeof(WorldObjectsHandler), nameof(WorldObjectsHandler.StoreNewWorldObject))]
    static void Stored(WorldObjectsHandler __instance, WorldObject worldObject) => PlacedObjects.Update(__instance.GetAllWorldObjects(), worldObject);

    [HarmonyPostfix, HarmonyPatch(typeof(WorldObjectsHandler), nameof(WorldObjectsHandler.SetAllWorldObjects))]
    static void AllSet(WorldObjectsHandler __instance) => PlacedObjects.Rebuild(__instance.GetAllWorldObjects());

    [HarmonyPostfix, HarmonyPatch(typeof(WorldObjectsHandler), nameof(WorldObjectsHandler.DestroyWorldObject), typeof(WorldObject), typeof(bool))]
    static void Destroyed(WorldObjectsHandler __instance, WorldObject worldObject)
    {
        if (worldObject != null && __instance.GetWorldObjectViaId(worldObject.GetId()) != worldObject) PlacedObjects.Remove(worldObject);
    }

    [HarmonyPrefix, HarmonyPatch(typeof(MachineGetInRange), nameof(MachineGetInRange.GetGroupsInRange))]
    static bool Search(MachineGetInRange __instance, float range, Action<GameObject, Group> result, GameObject referencePositionObject)
    {
        if (!Settings.RangeSearch) return true;
        // Only the branch for planets nobody is looking at; the physics branch is already cheap.
        var net = NetworkManager.Singleton;
        if (net == null || !net.IsServer || __instance.gameObject.activeInHierarchy) return true;
        var self = __instance.GetComponent<WorldObjectAssociated>().GetWorldObject();
        if (self == null) return true;

        Vector3 center = referencePositionObject != null ? referencePositionObject.transform.position : __instance.transform.position;
        var all = All;
        var hits = _spare ?? new List<WorldObject>();
        _spare = null; // a nested search gets its own list
        try
        {
            PlacedObjects.Find(all, self, center, range, hits);
            if (Settings.Check)
            {
                var expected = new List<WorldObject>();
                PlacedObjects.FindVanilla(all, self, center, range, expected);
                Checks.Report("range search", Checks.Same(expected, hits), $"machine {self.GetId()}: {hits.Count} hits, vanilla {expected.Count}");
                hits.Clear();
                hits.AddRange(expected);
            }
            for (int i = 0; i < hits.Count; i++) result(hits[i].GetGameObject(), hits[i].GetGroup());
        }
        finally
        {
            hits.Clear();
            _spare = hits;
        }
        return false;
    }
}
