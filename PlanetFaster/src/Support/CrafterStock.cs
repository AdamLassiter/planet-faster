using System;
using System.Collections.Generic;
using PlanetFaster.Patches;
using SpaceCraft;
using UnityEngine;

namespace PlanetFaster;

/// <summary>Counts the items an auto-crafter can use, by the rules of MachineAutoCrafter.GetInRange. Host only.</summary>
internal static class CrafterStock
{
    static Dictionary<Group, int> _counts;
    static readonly Action<GameObject, Group> _count = Count;

    public static void Count(MachineAutoCrafter crafter, Dictionary<Group, int> counts)
    {
        counts.Clear();
        _counts = counts;
        crafter._machineGetInRange.GetGroupsInRange(crafter.range, _count, crafter.objectRangeReferencePosition);
        _counts = null;
    }

    static void Count(GameObject go, Group group)
    {
        if (group is GroupItem)
        {
            var associated = go.GetComponentInChildren<WorldObjectAssociated>(true);
            var wo = associated == null ? null : associated.GetWorldObject();
            if (wo == null || (wo.GetGrowth() > 0f && wo.GetGrowth() < 100f)) return;
            Add(wo.GetGroup());
            return;
        }
        var type = group.GetLogisticInterplanetaryType();
        if (type == DataConfig.LogisticInterplanetaryType.Disabled) return;
        foreach (var proxy in AutoCrafterPatches.InventoriesOf(go))
        {
            if (type == DataConfig.LogisticInterplanetaryType.EnabledOnSecondaryInventories && proxy.GetSecondaryInventoryIndex() == -1) continue;
            var items = InventoriesHandler.Instance.GetInventoryById(proxy.GetRequestedInventoryData().Item2)?.GetInsideWorldObjects();
            if (items == null) continue;
            for (int i = 0, n = items.Count; i < n; i++)
                if (!items[i].GetIsPlaced() || items[i].GetGrowth() == 100f) Add(items[i].GetGroup());
        }
    }

    static void Add(Group group)
    {
        _counts.TryGetValue(group, out int n);
        _counts[group] = n + 1;
    }

    /// <summary>How many of each item one craft takes.</summary>
    public static Dictionary<Group, int> Needs(Group product)
    {
        var needs = new Dictionary<Group, int>();
        var recipe = product?.GetRecipe()?.GetIngredientsGroupInRecipe();
        if (recipe != null)
            foreach (var g in recipe) { needs.TryGetValue(g, out int n); needs[g] = n + 1; }
        return needs;
    }
}
