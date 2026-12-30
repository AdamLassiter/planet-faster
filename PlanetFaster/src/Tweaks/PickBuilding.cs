using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using SpaceCraft;
using UnityEngine;

namespace PlanetFaster.Tweaks;

/// <summary>
/// Middle mouse button on a building starts placing the same one. The placed copy gets its recipe and logistics settings.
/// Normal costs and unlocks apply. The game's own use of that button, the third person view, still works when no building is aimed at.
/// </summary>
[HarmonyPatch]
internal static class PickBuilding
{
    sealed class Template
    {
        public Group Building;
        public List<Group> Recipe; // null: this building has none to choose
        public readonly Dictionary<int, LogisticCopy> Logistics = new Dictionary<int, LogisticCopy>(); // by inventory
    }

    /// <summary>A placed copy that still waits for its recipe or inventories to exist.</summary>
    sealed class Copy
    {
        public Template From;
        public GameObject Building;
        public float Start, GiveUp;
        public bool RecipeDone;
        public readonly HashSet<int> Asked = new HashSet<int>();
    }

    static readonly Hotkey _key = new Hotkey(() => Settings.PickBuildingKey);
    static readonly List<Copy> _copies = new List<Copy>();
    static Template _template;

    public static void Update()
    {
        for (int i = _copies.Count - 1; i >= 0; i--)
            if (Finished(_copies[i])) _copies.RemoveAt(i);
        if (!_key.Pressed()) return;
        var player = Hotkey.FreePlayer();
        var aimed = player == null ? null : Aimed(player);
        if (aimed == null) return;
        _template = null;
        BuildStarter.Start(player, aimed.GetGroup());
        _template = Read(aimed);
    }

    static GroupNetworkBase Aimed(PlayerMainController player)
    {
        var aim = player.GetAimController();
        if (!Physics.Raycast(aim.GetAimRay(), out var hit, 12f, aim._maskNormalWithoutWater, QueryTriggerInteraction.Ignore)) return null;
        var building = hit.collider.GetComponentInParent<GroupNetworkBase>();
        return building != null && building.IsSpawned && building.GetGroupHash() != 0 && building.GetGroup() is GroupConstructible ? building : null;
    }

    static Template Read(GroupNetworkBase building)
    {
        var t = new Template { Building = building.GetGroup() };
        var recipe = building.GetComponentInChildren<LinkedGroupsProxy>(true);
        if (recipe != null && building.GetComponentInChildren<ActionGroupSelector>(true) != null) t.Recipe = recipe.GetLinkedGroups().Where(g => g != null).ToList();
        foreach (var proxy in building.GetComponentsInChildren<InventoryAssociatedProxy>(true))
        {
            int index = proxy.GetSecondaryInventoryIndex();
            proxy.GetInventory((inventory, _) =>
            {
                if (inventory != null) LogisticCopy.Read(inventory, copy => { if (!copy.Empty) t.Logistics[index] = copy; });
            });
        }
        return t;
    }

    /// <summary>The key's normal use, switching to the third person view, is skipped when a building is picked.</summary>
    [HarmonyPrefix, HarmonyPatch(typeof(PlayerInputDispatcher), nameof(PlayerInputDispatcher.OnSwitchThirdPersonView))]
    static bool SwitchView()
    {
        if (!_key.Down()) return true;
        var player = Hotkey.FreePlayer();
        return player == null || Aimed(player) == null;
    }

    [HarmonyPrefix, HarmonyPatch(typeof(UiWindowConstruction), nameof(UiWindowConstruction.Construct))]
    static void ChosenInMenu() => Forget();

    [HarmonyPrefix, HarmonyPatch(typeof(PlayerBuilder), nameof(PlayerBuilder.SetNewGhost))]
    static void OtherBuilding(Group groupConstructible)
    {
        if (_template != null && _template.Building != groupConstructible) Forget();
    }

    /// <summary>The next building placed is a plain one.</summary>
    public static void Forget() => _template = null;

    [HarmonyPostfix, HarmonyPatch(typeof(PlayerBuilder), nameof(PlayerBuilder.OnConstructed))]
    static void Placed(PlayerBuilder __instance, GameObject result)
    {
        if (_template == null || result == null || __instance._ghostGroupConstructible != _template.Building) return;
        // Its inventories are created right after it, so give it a moment.
        _copies.Add(new Copy { From = _template, Building = result, Start = Time.time + 0.3f, GiveUp = Time.time + 20f });
    }

    static bool Finished(Copy c)
    {
        if (Time.time < c.Start) return false;
        if (c.Building == null || Time.time > c.GiveUp) return true;
        try
        {
            if (!c.RecipeDone) c.RecipeDone = SetRecipe(c);
            bool all = true;
            foreach (var kv in c.From.Logistics)
            {
                if (c.Asked.Contains(kv.Key)) continue;
                all = false;
                foreach (var proxy in c.Building.GetComponentsInChildren<InventoryAssociatedProxy>(true))
                    if (proxy.GetSecondaryInventoryIndex() == kv.Key && proxy.IsSpawned && Exists(proxy))
                    {
                        c.Asked.Add(kv.Key);
                        var settings = kv.Value;
                        proxy.GetInventory((inventory, _) => { if (inventory != null) settings.Write(inventory); });
                        break;
                    }
            }
            // The settings of the original may still be on their way from the host.
            return c.RecipeDone && all && Time.time > c.Start + 3f;
        }
        catch (Exception e)
        {
            Settings.Log?.LogError($"PickBuilding: could not copy all settings. {e}");
            return true;
        }
    }

    /// <summary>Only the host can look; for other players the host answers once it is there.</summary>
    static bool Exists(InventoryAssociatedProxy proxy)
    {
        if (!proxy.IsServer) return true;
        var associated = proxy.GetSecondaryInventoryIndex() < 0 ? proxy.GetComponentInChildren<WorldObjectAssociated>(true) : proxy.GetComponentInParent<WorldObjectAssociated>(true);
        var wo = associated == null ? null : associated.GetWorldObject();
        if (wo == null) return false;
        int index = proxy.GetSecondaryInventoryIndex();
        if (index >= 0 && (wo.GetSecondaryInventoriesId() == null || wo.GetSecondaryInventoriesId().Count <= index)) return false;
        return InventoriesHandler.Instance.GetInventoryById(proxy.GetRequestedInventoryData().Item2) != null;
    }

    static bool SetRecipe(Copy c)
    {
        if (c.From.Recipe == null || c.From.Recipe.Count == 0) return true;
        var proxy = c.Building.GetComponentInChildren<LinkedGroupsProxy>(true);
        if (proxy == null) return true;
        if (!proxy.IsSpawned) return false;
        // An extractor may only be set to what its own vein holds, which it finds out a few seconds after being placed.
        var extractor = c.Building.GetComponentInChildren<ActionGroupSelectorVeinExtractor>(true);
        if (extractor != null && !c.From.Recipe.All(g => extractor.groupsForSelection.Contains(g as GroupItem))) return false;
        proxy.SetLinkedGroups(c.From.Recipe);
        return true;
    }
}
