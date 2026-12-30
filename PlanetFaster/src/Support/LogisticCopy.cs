using System;
using System.Collections.Generic;
using SpaceCraft;

namespace PlanetFaster;

/// <summary>What an inventory wants and offers, and its priority. Read and written the way the logistics window does it, so it works for every player.</summary>
internal sealed class LogisticCopy
{
    public List<Group> Demand, Supply;
    public int Priority;

    public bool Empty => Demand.Count == 0 && Supply.Count == 0 && Priority == 0;

    static readonly List<Action> _waiting = new List<Action>();

    /// <summary>Every frame. The game can only fetch one inventory's settings from the host at a time and silently drops the rest.</summary>
    public static void Update()
    {
        while (_waiting.Count > 0)
        {
            var handler = InventoriesHandler.Instance;
            if (handler == null) { _waiting.Clear(); return; }
            if (!handler.IsServer && handler._logisticsCallback != null) return;
            var next = _waiting[0];
            _waiting.RemoveAt(0);
            next();
        }
    }

    public static void Read(Inventory from, Action<LogisticCopy> done) => WithCurrent(from, () =>
    {
        var e = from.GetLogisticEntity();
        done(new LogisticCopy { Demand = new List<Group>(e.GetDemandGroups()), Supply = new List<Group>(e.GetSupplyGroups()), Priority = e.GetPriority() });
    });

    public void Write(Inventory to, Action<int> done = null) => WithCurrent(to, () =>
    {
        var e = to.GetLogisticEntity();
        int before = Demand.Count + Supply.Count;
        var demand = Accepted(to, Demand);
        var supply = Accepted(to, Supply);
        e.ClearDemandGroups();
        e.ClearSupplyGroups();
        e.SetDemandGroups(demand);
        e.SetSupplyGroups(supply);
        e.SetPriority(Priority);
        InventoriesHandler.Instance.UpdateLogisticEntity(to); // refreshes an open window, and tells the host and other players
        done?.Invoke(before - demand.Count - supply.Count);
    });

    static void WithCurrent(Inventory inventory, Action then) => _waiting.Add(() => InventoriesHandler.Instance.RetrieveLogisticEntity(inventory, then));

    static HashSet<Group> Accepted(Inventory inventory, List<Group> groups)
    {
        var allowed = inventory.GetAuthorizedGroups();
        var result = new HashSet<Group>(groups);
        if (allowed != null && allowed.Count > 0) result.IntersectWith(allowed);
        return result;
    }
}
