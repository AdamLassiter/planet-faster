using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using SpaceCraft;
using TMPro;
using UnityEngine;

namespace PlanetFaster.Tweaks.Overview;

/// <summary>What keeps the factory from running: auto-crafters that can't craft and why, wanted items nobody supplies, and planets short of drones.</summary>
internal sealed class BottleneckPage : Page
{
    sealed class Problem { public Group Icon; public string What, Why; public int Planet, Count; public Color Color; public readonly List<WorldObject> Machines = new List<WorldObject>(); }

    UiList _list;
    TextMeshProUGUI _status;
    readonly Dictionary<string, Problem> _problems = new Dictionary<string, Problem>();
    MachineAutoCrafter[] _crafters = new MachineAutoCrafter[0];
    int _next, _running;
    bool _done = true;

    public BottleneckPage() { Feature = "BottleneckFinder"; Title = "Bottlenecks"; }

    public override void Build(RectTransform area)
    {
        _status = Ui.Text(Ui.Box(area, "Status").Top(0, 0, 1000, 40), "", 20);
        ((RectTransform)Ui.ButtonBox(area, "Check again", Opened).transform).Top(1060, 0, 200, 40);
        _list = new UiList(Ui.Box(area, "List").Fill(0, 50, 0, 0), 5f, 7f, 2.2f);
    }

    public override void Opened()
    {
        _problems.Clear();
        _next = _running = 0;
        _done = false;
        _crafters = Object.FindObjectsByType<MachineAutoCrafter>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Drones();
        Demands();
        _list.ToTop();
        Refresh();
    }

    public override void Update()
    {
        if (_done) return;
        var time = Stopwatch.StartNew(); // a few milliseconds per frame, so the game keeps running smoothly
        while (_next < _crafters.Length && time.Elapsed.TotalMilliseconds < 4) Check(_crafters[_next++]);
        if (_next >= _crafters.Length) { _done = true; _crafters = new MachineAutoCrafter[0]; }
        Refresh();
    }

    readonly Dictionary<Group, int> _inRange = new Dictionary<Group, int>();

    void Check(MachineAutoCrafter crafter)
    {
        var wo = crafter == null || crafter._worldObjectAssociated == null ? null : crafter._worldObjectAssociated.GetWorldObject();
        if (wo == null || wo.GetPlanetHash() == 0) return; // being placed
        var linked = wo.GetLinkedGroups();
        var product = linked != null && linked.Count > 0 ? linked[0] : null;
        string name = Readable.GetGroupName(product ?? wo.GetGroup());
        if (!crafter._hasEnergy) { Report(wo, product ?? wo.GetGroup(), name, "no power"); return; }
        if (product == null) { Report(wo, wo.GetGroup(), name, "no recipe chosen"); return; }
        if (crafter._autoCrafterInventory != null && crafter._autoCrafterInventory.IsFull()) { Report(wo, product, name, "output is full", Ui.Grey); return; }
        if (Managers.GetManager<GameSettingsHandler>().GetCurrentGameSettings().GetFreeCraft()) { _running++; return; }
        CrafterStock.Count(crafter, _inRange);
        string missing = Missing(CrafterStock.Needs(product), _inRange, Readable.GetGroupName);
        if (missing == null) _running++;
        else Report(wo, product, name, "waiting for " + missing);
    }

    /// <summary>The ingredients there are too few of, or null.</summary>
    internal static string Missing(Dictionary<Group, int> needs, Dictionary<Group, int> has, System.Func<Group, string> name)
    {
        var parts = new List<string>();
        foreach (var kv in needs)
        {
            has.TryGetValue(kv.Key, out int n);
            if (n < kv.Value) parts.Add(name(kv.Key));
        }
        return parts.Count == 0 ? null : string.Join(", ", parts);
    }

    void Report(WorldObject machine, Group icon, string what, string why, Color? color = null)
    {
        int planet = machine.GetPlanetHash();
        string key = $"{planet}|{what}|{why}";
        if (!_problems.TryGetValue(key, out var p)) _problems[key] = p = new Problem { Icon = icon, What = what, Why = why, Planet = planet, Color = color ?? Color.white };
        p.Count++;
        p.Machines.Add(machine);
    }

    void Drones()
    {
        var logistics = Managers.GetManager<LogisticManager>();
        if (logistics == null || !logistics.GetGlobalLogisticsEnabled()) return;
        var docked = new Dictionary<int, int>();
        var flying = new Dictionary<int, int>();
        var waiting = new Dictionary<int, int>();
        void Add(Dictionary<int, int> to, int planet, int n) { to.TryGetValue(planet, out int before); to[planet] = before + n; }
        foreach (var station in logistics._allDroneStations)
            if (station != null) Add(docked, station.GetPlanetHash(), station.GetNumberOfDronesInStation());
        foreach (var drone in logistics._droneFleet)
            if (drone != null && drone._droneWorldObject != null) Add(flying, drone.GetDronePlanetHash(), 1);
        foreach (var task in logistics._allLogisticTasks.Values)
            if (task.GetTaskState() == LogisticData.TaskState.NotAttributed) Add(waiting, task.GetPlanetHash(), 1);
        foreach (var kv in waiting)
        {
            docked.TryGetValue(kv.Key, out int free);
            flying.TryGetValue(kv.Key, out int busy);
            if (free > 0) continue;
            string why = busy == 0 ? $"no drones, {kv.Value} deliveries are waiting" : $"all {busy} drones are busy, {kv.Value} deliveries are waiting";
            _problems["drones" + kv.Key] = new Problem { What = "Drones", Why = why, Planet = kv.Key, Color = Ui.Red, Count = kv.Value };
        }
    }

    void Demands()
    {
        var logistics = Managers.GetManager<LogisticManager>();
        if (logistics == null || !logistics.GetGlobalLogisticsEnabled()) return;
        // Per planet: which items are offered by some container, and which of them are really there.
        var offered = new HashSet<(int, Group)>();
        var there = new HashSet<(int, Group)>();
        foreach (var inventory in logistics._supplyInventories)
        {
            var e = inventory.GetLogisticEntity();
            int planet = e.GetPlanetHash();
            var supplies = e.GetSupplyGroups();
            foreach (var g in supplies) offered.Add((planet, g));
            var items = inventory.GetInsideWorldObjects();
            for (int i = 0, n = items.Count; i < n; i++)
                if (supplies.Contains(items[i].GetGroup())) there.Add((planet, items[i].GetGroup()));
        }
        foreach (var wo in WorldObjectsHandler.Instance.GetPickablesByDronesWorldObjects())
            if (wo != null && wo.GetIsPlaced()) there.Add((wo.GetPlanetHash(), wo.GetGroup()));
        foreach (var inventory in logistics._demandInventories)
        {
            if (inventory.IsFull()) continue;
            var e = inventory.GetLogisticEntity();
            var owner = e.GetWorldObject();
            int planet = e.GetPlanetHash();
            if (owner == null || planet == 0) continue;
            foreach (var g in e.GetDemandGroups())
                if (!there.Contains((planet, g)))
                    Report(owner, g, Readable.GetGroupName(g), offered.Contains((planet, g)) ? "wanted, but all suppliers are empty" : "wanted, but nothing supplies it");
        }
    }

    void Refresh()
    {
        _status.text = _done ? $"{_running} auto-crafters are running, {_problems.Values.Where(p => p.Why != "output is full").Sum(p => p.Machines.Count)} machines or containers are waiting. Click a line to mark them."
            : $"Checking auto-crafter {_next} of {_crafters.Length}...";
        if (!_done && Time.frameCount % 15 != 0) return;
        int here = Stock.CurrentPlanet;
        var lines = new List<UiList.Line>();
        foreach (var p in _problems.Values.OrderByDescending(p => p.Machines.Count == 0).ThenBy(p => p.Why == "output is full").ThenByDescending(p => p.Planet == here).ThenByDescending(p => p.Count).Take(200))
        {
            var problem = p;
            lines.Add(new UiList.Line
            {
                Icon = p.Icon?.GetImage(), Color = p.Color, Columns = new[] { p.Machines.Count > 1 ? $"{p.Count}× {p.What}" : p.What, p.Why, Stock.PlanetName(p.Planet) },
                Clicked = p.Planet == here && p.Machines.Count > 0 ? () => Mark(problem) : (System.Action)null,
            });
        }
        if (_done && lines.Count == 0) lines.Add(new UiList.Line { Color = Color.white, Columns = new[] { "Everything is running", "", "" } });
        _list.Show(lines);
    }

    static void Mark(Problem p)
    {
        int n = Markers.Show(p.Icon?.GetImage(), p.Machines.Select(m => (m.GetPosition(), p.Why)));
        OverviewWindow.Close();
        Ui.Say(n < p.Machines.Count ? $"Marked the nearest {n} of {p.Machines.Count}" : $"Marked {n}");
    }
}
