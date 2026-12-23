using System.Collections.Generic;
using SpaceCraft;
using Unity.Mathematics;
using UnityEngine;

namespace PlanetFaster;

/// <summary>
/// World objects that have a GameObject, per planet, sorted by their slot in WorldObjectsHandler's dictionary. A dictionary
/// enumerates in slot order and an entry keeps its slot until removed, so walking this list gives the same order
/// as walking the dictionary. Order matters: it decides which ingredients an auto-crafter consumes.
/// Leftover entries are harmless, since every hit is checked against the live dictionary.
/// </summary>
internal static class PlacedObjects
{
    /// <summary>Objects whose planet field has one value. Whether they are really placed there is checked per search.</summary>
    sealed class Planet
    {
        public readonly List<int> Slots = new List<int>();
        public readonly List<WorldObject> Objects = new List<WorldObject>();
    }

    struct Place { public int Slot, Planet; }

    static Dictionary<int, WorldObject> _all;
    static readonly Dictionary<int, Planet> _planets = new Dictionary<int, Planet>();
    static readonly Dictionary<WorldObject, Place> _placeOf = new Dictionary<WorldObject, Place>();

    /// <summary>Points the lists at this dictionary, rebuilding if it changed (a new world was loaded).</summary>
    static void Use(Dictionary<int, WorldObject> all)
    {
        if (!ReferenceEquals(all, _all)) Rebuild(all);
    }

    public static void Rebuild(Dictionary<int, WorldObject> all)
    {
        _all = all; _planets.Clear(); _placeOf.Clear();
        foreach (var kv in all)
            if (kv.Value.GetGameObject() is object) Upsert(kv.Value);
    }

    /// <summary>Call after an object was stored in the dictionary or given a GameObject.</summary>
    public static void Update(Dictionary<int, WorldObject> all, WorldObject wo)
    {
        Use(all);
        if (wo.GetGameObject() is object) Upsert(wo); else Remove(wo);
    }

    /// <summary>Call after an object's planet may have changed.</summary>
    public static void Moved(WorldObject wo)
    {
        if (_placeOf.TryGetValue(wo, out var p) && p.Planet != wo._planetHash) Upsert(wo);
    }

    static void Upsert(WorldObject wo)
    {
        int id = wo.GetId();
        if (!_all.TryGetValue(id, out var live) || !ReferenceEquals(live, wo)) return;
        var place = new Place { Slot = Slots<WorldObject>.Find(_all, id), Planet = wo._planetHash };
        if (_placeOf.TryGetValue(wo, out var old))
        {
            if (old.Slot == place.Slot && old.Planet == place.Planet) return;
            Remove(wo);
        }
        if (!_planets.TryGetValue(place.Planet, out var planet)) _planets[place.Planet] = planet = new Planet();
        int i = planet.Slots.BinarySearch(place.Slot);
        if (i >= 0)
        {
            _placeOf.Remove(planet.Objects[i]); // the slot was freed and reused
            planet.Objects[i] = wo;
        }
        else
        {
            planet.Slots.Insert(~i, place.Slot);
            planet.Objects.Insert(~i, wo);
        }
        _placeOf[wo] = place;
    }

    public static void Remove(WorldObject wo)
    {
        if (!_placeOf.TryGetValue(wo, out var place)) return;
        _placeOf.Remove(wo);
        var planet = _planets[place.Planet];
        int i = planet.Slots.BinarySearch(place.Slot);
        if (i < 0 || !ReferenceEquals(planet.Objects[i], wo)) return;
        planet.Slots.RemoveAt(i);
        planet.Objects.RemoveAt(i);
    }

    /// <summary>Same conditions as the server branch of MachineGetInRange.GetGroupsInRange, cheapest first.</summary>
    public static void Find(Dictionary<int, WorldObject> all, WorldObject self, Vector3 center, float range, List<WorldObject> hits)
    {
        int hash = self.GetPlanetHash();
        if (hash == 0) { FindVanilla(all, self, center, range, hits); return; } // would match every unplaced object
        Use(all);
        if (!_planets.TryGetValue(hash, out var planet)) return;
        var objects = planet.Objects;
        float x = center.x, y = center.y, z = center.z, limit = range * range * 1.001f + 0.01f;
        for (int i = 0; i < objects.Count; i++)
        {
            var wo = objects[i];
            // Slightly generous first pass; the game's own distance test decides.
            float dx = wo._position.x - x, dy = wo._position.y - y, dz = wo._position.z - z;
            if (dx * dx + dy * dy + dz * dz > limit) continue;
            if (math.distance(center, wo.GetPosition()) < range && wo.GetPlanetHash() == hash && wo != self
                && wo.GetGameObject() != null && all.TryGetValue(wo.GetId(), out var live) && ReferenceEquals(live, wo))
                hits.Add(wo);
        }
    }

    public static void FindVanilla(Dictionary<int, WorldObject> all, WorldObject self, Vector3 center, float range, List<WorldObject> hits)
    {
        foreach (var kv in all)
        {
            var wo = kv.Value;
            if (self != wo && wo.GetGameObject() != null && wo.GetPlanetHash() == self.GetPlanetHash() && math.distance(center, wo.GetPosition()) < range)
                hits.Add(wo);
        }
    }
}
