using System;
using System.Collections.Generic;
using SpaceCraft;
using Unity.Netcode;
using UnityEngine;

namespace LockedMoon;

/// <summary>Finds the buildings that keep players warm or cool, and lets the host use up their supplies.</summary>
class Shelter
{
    /// <summary>The game's own heaters keep players warm this far away, in metres.</summary>
    static readonly Dictionary<string, float> Warmth = new Dictionary<string, float>
    {
        ["Fireplace"] = 8, ["Heater1"] = 10, ["Heater2"] = 14, ["Heater3"] = 18, ["Heater4"] = 24, ["Heater5"] = 30,
    };
    const float FuelStep = 5;

    class Place { public Transform At; public Danger Against; public float Reach; public RequireEnergy Energy; public TextProxy Screen; }

    readonly List<Place> _places = new List<Place>();
    readonly Dictionary<int, Supplies.Store> _stores = new Dictionary<int, Supplies.Store>();
    float _nextLook, _nextFuel;

    /// <summary>Whether a player here is safe. <paramref name="fading"/>: only for a short time.</summary>
    public bool Protects(Danger danger, Vector3 position, out bool fading)
    {
        Look();
        fading = false;
        foreach (var place in _places)
        {
            if (place.Against != danger || place.At == null) continue;
            float strength = place.Screen != null ? Supplies.Strength(place.Screen.GetText())
                : place.Energy == null || place.Energy.previousGlobalEnergy && !place.Energy.previousDisableCauseUnderWater ? 1 : 0;
            float reach = place.Reach * strength;
            if (strength <= 0 || (place.At.position - position).sqrMagnitude > reach * reach) continue;
            fading = strength < 1;
            if (!fading) return true;
        }
        return fading;
    }

    /// <summary>Keeps the look of coolers and burners right, also while nobody needs them.</summary>
    public void Watch() { if (Time.time > _nextLook + 3) Look(); }

    void Look()
    {
        if (Time.time < _nextLook) return;
        _nextLook = Time.time + 2;
        _places.Clear();
        // Not from the list of world objects: only the host has all of those.
        foreach (var proxy in UnityEngine.Object.FindObjectsByType<ConstructibleProxy>(FindObjectsSortMode.None))
        {
            var group = proxy.GetGroup();
            if (group == null) continue;
            if (Warmth.TryGetValue(group.id, out float reach))
                _places.Add(new Place { At = proxy.transform, Against = Danger.Cold, Reach = reach, Energy = proxy.GetComponentInChildren<RequireEnergy>() });
            else if (Find(group.id, out var building))
            {
                SupplyLook.Apply(proxy.gameObject, building, ghost: false);
                var screen = proxy.GetComponent<TextProxy>();
                SupplyLook.Glow(proxy.transform, screen != null && Supplies.Strength(screen.GetText()) > 0);
                _places.Add(new Place { At = proxy.transform, Against = building.Against, Reach = building.Reach, Screen = screen });
            }
        }
    }

    public static bool Find(string id, out Supplies.Building building)
    {
        foreach (var b in Supplies.All) if (b.Id == id) { building = b; return true; }
        building = default;
        return false;
    }

    /// <summary>The host uses up supplies while the moon is loaded.</summary>
    public void UseFuel()
    {
        if (Time.time < _nextFuel || NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;
        float passed = _nextFuel == 0 ? 0 : FuelStep;
        _nextFuel = Time.time + FuelStep;
        var world = WorldObjectsHandler.Instance;
        if (world == null || !world.GetHasLoadedData()) return;
        int planet = Moon.Data.GetPlanetHash();
        List<(WorldObject, Supplies.Building)> found = null;
        foreach (var wo in world.GetConstructedWorldObjects())
            if (wo.GetPlanetHash() == planet && Find(wo.GetGroup().GetId(), out var building)) (found ??= new List<(WorldObject, Supplies.Building)>()).Add((wo, building));
        if (found == null) return;
        foreach (var (wo, building) in found)
        {
            var inventory = InventoriesHandler.Instance.GetInventoryById(wo.GetLinkedInventoryId());
            if (inventory == null) continue;
            var fuel = GroupsHandler.GetGroupViaId(building.Fuel);
            WorldObject piece = null;
            int pieces = 0;
            foreach (var inside in inventory.GetInsideWorldObjects()) if (inside.GetGroup() == fuel) { pieces++; piece = inside; }
            if (!_stores.TryGetValue(wo.GetId(), out var store))
            {
                _stores[wo.GetId()] = store = Supplies.Store.From(wo.GetText(), pieces);
                inventory.SetAuthorizedGroups(new HashSet<Group> { fuel });
            }
            if (store.Pass(passed, pieces))
            {
                InventoriesHandler.Instance.RemoveItemFromInventory(piece, inventory, destroy: true);
                pieces--;
            }
            string text = store.Text(building.FuelName, pieces);
            if (text == wo.GetText()) continue;
            var go = wo.GetGameObject();
            var screen = go != null ? go.GetComponent<TextProxy>() : null;
            if (screen != null && screen.IsSpawned) screen.SetText(text); // also goes to the other players and into the save
            else wo.SetText(text);
        }
    }
}
