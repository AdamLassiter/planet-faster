using System.Collections.Generic;
using SpaceCraft;

namespace PlanetFaster;

/// <summary>Positions in LogisticManager's supply list, by supplied item, in list order. Rebuilt when any supply setting changes.</summary>
internal static class SupplyIndex
{
    static readonly Dictionary<Group, List<int>> _byGroup = new Dictionary<Group, List<int>>();
    static readonly List<int> _none = new List<int>();
    static List<Inventory> _source;
    static int _version, _built = -1;

    static readonly HashSet<LogisticEntity> _entities = new HashSet<LogisticEntity>();
    static int _count;

    /// <summary>Call after an inventory's supply groups changed. Ones not in the indexed list don't matter.</summary>
    public static void GroupsChanged(LogisticEntity entity)
    {
        if (_entities.Contains(entity)) _version++;
    }

    /// <summary>Call after each single add to or removal from the supply list, or an attempt at one.</summary>
    public static void ListChanged(List<Inventory> supplies)
    {
        if (supplies.Count != _count) _version++;
    }

    public static List<int> Get(List<Inventory> supplies, Group group)
    {
        if (_built != _version || !ReferenceEquals(_source, supplies))
        {
            _byGroup.Clear();
            _entities.Clear();
            for (int i = 0; i < supplies.Count; i++)
            {
                var entity = supplies[i].GetLogisticEntity();
                _entities.Add(entity);
                foreach (var g in entity.GetSupplyGroups())
                {
                    if (g == null) continue; // Next handles null the vanilla way
                    if (!_byGroup.TryGetValue(g, out var l)) _byGroup[g] = l = new List<int>();
                    l.Add(i);
                }
            }
            _source = supplies; _built = _version; _count = supplies.Count;
        }
        return _byGroup.TryGetValue(group, out var r) ? r : _none;
    }

    /// <summary>First supplier of the group at position k or later, or -1.</summary>
    public static int Next(List<Inventory> supplies, Group group, int k)
    {
        if (group == null) return NextVanilla(supplies, group, k);
        var l = Get(supplies, group);
        int i = l.BinarySearch(k);
        if (i < 0) i = ~i;
        return i < l.Count ? l[i] : -1;
    }

    public static int NextVanilla(List<Inventory> supplies, Group group, int k)
    {
        for (; k < supplies.Count; k++)
            if (supplies[k].GetLogisticEntity().GetSupplyGroups().Contains(group)) return k;
        return -1;
    }
}
