using System.Collections.Generic;
using SpaceCraft;
using Unity.Netcode;
using UnityEngine;

namespace PlanetFaster.Tweaks.Overview;

/// <summary>Where every item in the world is. Host only, as other players don't know what containers hold.</summary>
internal sealed class Stock
{
    static Stock _last;
    static float _time;

    /// <summary>Totals per item and planet. Planet 0 is anything that is nowhere, like a player's backpack.</summary>
    public readonly Dictionary<Group, Dictionary<int, int>> Items = new Dictionary<Group, Dictionary<int, int>>();
    /// <summary>The building or vehicle each inventory belongs to.</summary>
    public readonly Dictionary<int, WorldObject> Owners = new Dictionary<int, WorldObject>();
    readonly HashSet<WorldObject> _stored = new HashSet<WorldObject>();

    /// <summary>Counted again when older than the given seconds.</summary>
    public static Stock Get(float maxAge)
    {
        if (_last != null && Time.unscaledTime - _time <= maxAge && Time.unscaledTime >= _time) return _last;
        _last = new Stock();
        _time = Time.unscaledTime;
        return _last;
    }

    public static void Forget() => _last = null;

    Stock()
    {
        var objects = WorldObjectsHandler.Instance.GetAllWorldObjects();
        foreach (var kv in objects)
        {
            var wo = kv.Value;
            if (wo.GetLinkedInventoryId() > 0) Owners[wo.GetLinkedInventoryId()] = wo;
            var others = wo.GetSecondaryInventoriesId();
            if (others != null) foreach (int id in others) Owners[id] = wo;
        }
        foreach (var kv in InventoriesHandler.Instance.GetAllInventories())
        {
            if (kv.Value == null) continue;
            int planet = Owners.TryGetValue(kv.Key, out var owner) ? owner.GetPlanetHash() : 0;
            var items = kv.Value.GetInsideWorldObjects();
            for (int i = 0, n = items.Count; i < n; i++)
                if (_stored.Add(items[i])) Add(items[i].GetGroup(), planet);
        }
        // Lying around in the open. Plants that are still growing don't count.
        foreach (var kv in objects)
        {
            var wo = kv.Value;
            if (Loose(wo) && !_stored.Contains(wo)) Add(wo.GetGroup(), wo.GetPlanetHash());
        }
    }

    static bool Loose(WorldObject wo) => wo.GetGroup() is GroupItem && wo.GetIsPlaced() && (wo.GetGrowth() == 0f || wo.GetGrowth() >= 100f);

    void Add(Group group, int planet)
    {
        if (group == null) return;
        if (!Items.TryGetValue(group, out var planets)) Items[group] = planets = new Dictionary<int, int>();
        planets.TryGetValue(planet, out int n);
        planets[planet] = n + 1;
    }

    public int Total(Group group)
    {
        int total = 0;
        if (Items.TryGetValue(group, out var planets)) foreach (int n in planets.Values) total += n;
        return total;
    }

    /// <summary>Everything on a planet that holds the item, or is it, with the amount.</summary>
    public List<(WorldObject place, int count)> Places(Group group, int planet)
    {
        var counts = new Dictionary<WorldObject, int>();
        foreach (var kv in InventoriesHandler.Instance.GetAllInventories())
        {
            if (kv.Value == null || !Owners.TryGetValue(kv.Key, out var owner) || owner.GetPlanetHash() != planet) continue;
            int n = 0;
            var items = kv.Value.GetInsideWorldObjects();
            for (int i = 0, all = items.Count; i < all; i++) if (items[i].GetGroup() == group) n++;
            if (n == 0) continue;
            counts.TryGetValue(owner, out int before);
            counts[owner] = before + n;
        }
        foreach (var kv in WorldObjectsHandler.Instance.GetAllWorldObjects())
        {
            var wo = kv.Value;
            if (wo.GetGroup() == group && Loose(wo) && wo.GetPlanetHash() == planet && !_stored.Contains(wo)) counts[wo] = 1;
        }
        var places = new List<(WorldObject, int)>();
        foreach (var kv in counts) places.Add((kv.Key, kv.Value));
        return places;
    }

    public static bool Host => NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer && WorldObjectsHandler.Instance != null && InventoriesHandler.Instance != null;

    public static int CurrentPlanet
    {
        get
        {
            var planet = Managers.GetManager<PlanetLoader>()?.GetCurrentPlanetData();
            return planet == null ? 0 : planet.GetPlanetHash();
        }
    }

    public static string PlanetName(int hash)
    {
        if (hash == 0) return "carried";
        var planet = Managers.GetManager<PlanetLoader>().planetList.GetPlanetFromIdHash(hash);
        return planet == null ? "elsewhere" : Readable.GetPlanetLabel(planet);
    }
}
