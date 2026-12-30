using System;
using System.Collections.Generic;
using HarmonyLib;
using SpaceCraft;
using Unity.Netcode;
using UnityEngine;

namespace PlanetFaster.Patches;

/// <summary>
/// Auto-crafters stop searching once they have their ingredients, and remember which inventories a building has.
/// The list shown in the auto-crafter's window still comes from vanilla. Only the server crafts, so clients stay vanilla too.
/// </summary>
[HarmonyPatch]
internal static class AutoCrafterPatches
{
    static readonly RecipePicker _picker = new RecipePicker();
    static readonly Action<GameObject, Group> _offer = Offer;
    static bool _listing;
    static List<WorldObject> _toCheck;
    static List<Group> _recipeToCheck;

    [HarmonyPrefix, HarmonyPatch(typeof(MachineAutoCrafter), nameof(MachineAutoCrafter.GetGroupsInRangeForListing))]
    static void Listing() => _listing = true;

    [HarmonyFinalizer, HarmonyPatch(typeof(MachineAutoCrafter), nameof(MachineAutoCrafter.GetGroupsInRangeForListing))]
    static void Listed() => _listing = false;

    [HarmonyPrefix, HarmonyPatch(typeof(MachineAutoCrafter), nameof(MachineAutoCrafter.SetItemsInRange))]
    static bool Collect(MachineAutoCrafter __instance)
    {
        _toCheck = null;
        if (!Settings.AutoCrafters || _listing) return true;
        var net = NetworkManager.Singleton;
        if (net == null || !net.IsServer) return true;
        if (Managers.GetManager<GameSettingsHandler>().GetCurrentGameSettings().GetFreeCraft()) return true;
        var recipe = __instance._worldObjectAssociated.GetWorldObject().GetLinkedGroups()[0].GetRecipe()?.GetIngredientsGroupInRecipe();
        if (recipe == null) return true;

        var picked = MachineAutoCrafter._worldObjectsInRange;
        picked.Clear();
        MachineAutoCrafter._gosInRangeForListing.Clear();
        _picker.Start(recipe, picked);
        var reference = __instance.objectRangeReferencePosition;
        if (__instance.gameObject.activeInHierarchy)
            SearchNearby((reference != null ? reference : __instance.gameObject).transform.position, __instance.range);
        else
            __instance._machineGetInRange.GetGroupsInRange(__instance.range, _offer, reference);
        if (!Settings.Check) return false;
        _toCheck = new List<WorldObject>(picked);
        _recipeToCheck = recipe;
        return true; // vanilla clears the set and fills it again
    }

    [HarmonyPostfix, HarmonyPatch(typeof(MachineAutoCrafter), nameof(MachineAutoCrafter.SetItemsInRange))]
    static void Compare(MachineAutoCrafter __instance)
    {
        if (_toCheck == null) return;
        var expected = RecipePicker.PickVanilla(MachineAutoCrafter._worldObjectsInRange, _recipeToCheck);
        Checks.Report("auto-crafter", Checks.Same(expected, _toCheck), $"at {__instance.transform.position}: {_toCheck.Count} ingredients, vanilla {expected.Count}");
        _toCheck = null;
    }

    static Collider[] _colliders = new Collider[4096];
    static readonly HashSet<GroupNetworkBase> _seen = new HashSet<GroupNetworkBase>();

    /// <summary>The branch of MachineGetInRange.GetGroupsInRange for the planet you are on, ending early.</summary>
    static void SearchNearby(Vector3 center, float range)
    {
        if (_picker.Done) return;
        int n = NearbyObjects.Overlap(center, range, ref _colliders);
        _seen.Clear();
        for (int i = 0; i < n && !_picker.Done; i++)
        {
            var collider = _colliders[i];
            if (collider == null) continue;
            var o = collider.GetComponentInParent<GroupNetworkBase>();
            if (o is null || !_seen.Add(o)) continue; // most buildings have many colliders
            if (!o.IsSpawned || o.GetGroupHash() == 0) continue;
            var group = o.GetGroup();
            if (group != null) Offer(o.gameObject, group);
        }
    }

    /// <summary>MachineAutoCrafter.GetInRange, keeping only what the recipe still needs.</summary>
    static void Offer(GameObject go, Group group)
    {
        if (_picker.Done) return;
        if (group is GroupItem)
        {
            var associated = go.GetComponentInChildren<WorldObjectAssociated>(true);
            if (associated == null) return;
            var wo = associated.GetWorldObject();
            float growth = wo.GetGrowth();
            if (growth > 0f && growth < 100f) return;
            int missing = _picker.Find(wo.GetGroup());
            if (missing >= 0) _picker.Take(wo, missing);
            return;
        }
        var type = group.GetLogisticInterplanetaryType();
        if (type == DataConfig.LogisticInterplanetaryType.Disabled) return;
        foreach (var proxy in InventoriesOf(go))
        {
            if (type == DataConfig.LogisticInterplanetaryType.EnabledOnSecondaryInventories && proxy.GetSecondaryInventoryIndex() == -1) continue;
            var inventory = InventoriesHandler.Instance.GetInventoryById(proxy.GetRequestedInventoryData().Item2);
            if (inventory == null) continue;
            var items = inventory.GetInsideWorldObjects();
            for (int i = 0, count = items.Count; i < count; i++)
            {
                var wo = items[i];
                int missing = _picker.Find(wo.GetGroup());
                if (missing < 0 || (wo.GetIsPlaced() && wo.GetGrowth() != 100f)) continue;
                _picker.Take(wo, missing);
                if (_picker.Done) return;
            }
        }
    }

    struct Known { public InventoryAssociatedProxy[] Proxies; public int Size; }

    static readonly Dictionary<int, Known> _known = new Dictionary<int, Known>();
    static float _forget;

    /// <summary>
    /// The building's inventories, including inactive ones. They are part of its prefab and never added by code, so the list
    /// holds until an object is added to or removed from the building, or an inventory is destroyed.
    /// </summary>
    internal static InventoryAssociatedProxy[] InventoriesOf(GameObject go)
    {
        if (Time.unscaledTime > _forget) { _known.Clear(); _forget = Time.unscaledTime + 60f; } // drops demolished buildings
        int id = go.GetInstanceID(), size = go.transform.hierarchyCount;
        if (_known.TryGetValue(id, out var known) && known.Size == size)
        {
            bool alive = true;
            foreach (var p in known.Proxies) if (p == null) { alive = false; break; }
            if (alive) return known.Proxies;
        }
        known = new Known { Proxies = go.GetComponentsInChildren<InventoryAssociatedProxy>(true), Size = size };
        _known[id] = known;
        return known.Proxies;
    }
}
