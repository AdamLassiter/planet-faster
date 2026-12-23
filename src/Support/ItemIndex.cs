using System.Collections.Generic;
using SpaceCraft;

namespace PlanetFaster;

/// <summary>
/// Which inventories each item was put in. Leftover entries are harmless because lookups check the inventory's
/// live content, so only a missed addition could give a wrong answer.
/// </summary>
internal static class ItemIndex
{
    // Value is an Inventory, or a List<Inventory> for the rare item held by several (a drone mid-delivery).
    static readonly Dictionary<WorldObject, object> _holders = new Dictionary<WorldObject, object>();

    public static int Count => _holders.Count;

    public static void Clear() => _holders.Clear();

    public static void Add(Inventory inventory, WorldObject item)
    {
        if (item == null) return;
        if (!_holders.TryGetValue(item, out var h)) _holders[item] = inventory;
        else if (h is List<Inventory> list) { if (!list.Contains(inventory)) list.Add(inventory); }
        else if (!ReferenceEquals(h, inventory)) _holders[item] = new List<Inventory> { (Inventory)h, inventory };
    }

    public static void Remove(Inventory inventory, WorldObject item)
    {
        if (item == null || !_holders.TryGetValue(item, out var h)) return;
        if (h is List<Inventory> list)
        {
            list.Remove(inventory);
            if (list.Count == 1) _holders[item] = list[0];
            else if (list.Count == 0) _holders.Remove(item);
        }
        else if (ReferenceEquals(h, inventory)) _holders.Remove(item);
    }

    public static void AddAll(Inventory inventory)
    {
        var items = inventory.GetInsideWorldObjects();
        for (int i = 0; i < items.Count; i++) Add(inventory, items[i]);
    }

    /// <summary>The first registered inventory, in dictionary order, that contains the item.</summary>
    public static Inventory Find(Dictionary<int, Inventory> all, WorldObject item)
    {
        if (!_holders.TryGetValue(item, out var h)) return null;
        if (h is Inventory one) return Holds(all, one, item) ? one : null;
        Inventory best = null; int bestSlot = int.MaxValue;
        foreach (var inv in (List<Inventory>)h)
        {
            if (!Holds(all, inv, item)) continue;
            int slot = Slots<Inventory>.Find(all, inv.GetId());
            if (slot < bestSlot) { bestSlot = slot; best = inv; }
        }
        return best;
    }

    static bool Holds(Dictionary<int, Inventory> all, Inventory inv, WorldObject item) =>
        all.TryGetValue(inv.GetId(), out var live) && ReferenceEquals(live, inv) && inv.ContainWorldObject(item);

    public static Inventory FindVanilla(Dictionary<int, Inventory> all, WorldObject item)
    {
        foreach (var kv in all)
            if (kv.Value.GetInsideWorldObjects().Contains(item)) return kv.Value;
        return null;
    }
}
