using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using HarmonyLib;
using PlanetFaster.Patches;
using PlanetFaster.Tweaks;
using SpaceCraft;
using Unity.Mathematics;
using UnityEngine;

namespace PlanetFaster.Tests;

/// <summary>Runs inside the game's Mono runtime without Unity, so only code that needs no engine calls is covered here.</summary>
public static class Tests
{
    static int _failures;
    static void Out(object o) { Console.WriteLine(o); Console.Out.Flush(); }
    static void Check(bool ok, string what) { if (!ok && ++_failures <= 10) Out("FAIL " + what); }

    static T Blank<T>() => (T)FormatterServices.GetUninitializedObject(typeof(T));
    static readonly FieldInfo Ptr = typeof(UnityEngine.Object).GetField("m_CachedPtr", BindingFlags.Instance | BindingFlags.NonPublic);
    static GameObject Go(bool alive = true) { var g = Blank<GameObject>(); if (alive) Ptr.SetValue(g, new IntPtr(1)); return g; }
    static void Set(object o, string field, object v) => (AccessTools.Field(o.GetType(), field) ?? AccessTools.Field(o.GetType(), $"<{field}>k__BackingField")).SetValue(o, v);
    static Group NewGroup() => (Group)FormatterServices.GetUninitializedObject(typeof(GroupItem));

    public static int Run()
    {
        try { RunAll(); } catch (Exception e) { Out(e); _failures++; }
        Out(_failures == 0 ? "ALL PASSED" : _failures + " FAILURES");
        return _failures;
    }

    static void RunAll()
    {
        foreach (var f in Features.All)
            foreach (var (type, method, hash) in f.ReliesOn)
            {
                var m = FeatureLoader.Resolve(type, method);
                string h = m == null ? "missing" : Fingerprint.Of(m);
                Out($"HASH {f.Name}|{type.Name}|{method}|{h}|{(h == hash ? "ok" : "CHANGED")}");
                Check(h == hash, $"fingerprint {type.Name}.{method}");
            }
        foreach (var f in Features.All)
        {
            try { foreach (var patches in f.Patches) new Harmony("test." + f.Name).PatchAll(patches); Out("patched " + f.Name); }
            catch (Exception e) { Check(false, $"patching {f.Name}: {e.GetBaseException()}"); }
        }
        Recyclers();
        // Sorting by distances computed up front must order ties exactly like vanilla's sort, which computes them as it goes.
        var rnd = new System.Random(5);
        for (int n = 0; n < 2000; n++)
        {
            var items = Enumerable.Range(0, rnd.Next(120)).Select(_ => new object()).ToList();
            var distance = items.ToDictionary(x => x, _ => (float)rnd.Next(15));
            var vanilla = new List<object>(items); vanilla.Sort((x, y) => distance[x].CompareTo(distance[y]));
            Check(OptimizerSearchPatches.SortByDistance(items.Select(x => new KeyValuePair<float, object>(distance[x], x)).ToList()).SequenceEqual(vanilla), "distance sort");
        }
        // A vehicle may only skip its search while no ground material manager was ever created.
        Check(!VehicleWakePatches.Created, "no manager created yet");
        try { new EVP.GroundMaterialManager(); } catch (Exception e) { Out("manager constructor: " + e.GetBaseException().Message); }
        Check(VehicleWakePatches.Created, "manager creation is noticed");
        for (int seed = 1; seed <= 6; seed++) { Items(seed); Placed(seed); Supplies(seed); Recipes(seed); }
        Speed();
    }

    // Separate method: compiled after patching, like the game's own callers, so nothing unpatched is inlined.
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static void Recyclers()
    {
        // Recycler timing: whole seconds, at least one; the coroutine and the displayed time both use it.
        Check(RecyclerFuses.Period(10, 1) == 10 && RecyclerFuses.Period(10, 3) == 3 && RecyclerFuses.Period(10, 71) == 1, "recycler period");
        var recycler = Blank<MachineDisintegrator>(); recycler.breakEveryXSec = 12;
        Check(recycler.GetBreakEvery() == 12, "recycler without fuses is unchanged");
        RecyclerFuses.SpeedOf(recycler).Multiplier += 2;
        recycler.TryToDesintegrate(recycler.breakEveryXSec);
        Check(recycler.GetBreakEvery() == 4 && RecyclerFuses.SpeedOf(recycler).Running == 4, "recycler with fuses");
        Out($"recycler: shown {recycler.GetBreakEvery()} s, running {RecyclerFuses.SpeedOf(recycler).Running} s");
    }

    static void Items(int seed)
    {
        ItemIndex.Clear();
        var r = new System.Random(seed);
        var all = new Dictionary<int, Inventory>();
        var items = new List<WorldObject>();
        int nextInv = 1, nextId = 1, compared = 0, found = 0, multi = 0;
        WorldObject New() { var w = new WorldObject(nextId++, null); items.Add(w); return w; }
        for (int step = 0; step < 60000; step++)
        {
            int op = r.Next(100);
            var inv = all.Count == 0 ? null : all.Values.ElementAt(r.Next(all.Count));
            if (inv == null || op < 3 && all.Count < 60)
            {
                var start = new List<WorldObject>();
                for (int i = r.Next(6); i > 0; i--) start.Add(r.Next(4) == 0 && items.Count > 0 ? items[r.Next(items.Count)] : New());
                if (start.Count > 1 && r.Next(5) == 0) start.Add(start[0]); // duplicate in a save
                var made = new Inventory(nextInv, 4 + r.Next(12), start);
                if (r.Next(10) != 0) all[nextInv] = made; // some are never registered
                nextInv++;
            }
            else if (op < 40) inv.AddItem(New());
            else if (op < 55 && items.Count > 0) inv.AddItem(items[r.Next(3) == 0 ? r.Next(items.Count) : Math.Max(0, items.Count - 1 - r.Next(200))]); // may end up in several inventories
            else if (op < 70 && inv.GetInsideWorldObjects().Count > 0) inv.RemoveItem(inv.GetInsideWorldObjects()[r.Next(inv.GetInsideWorldObjects().Count)]);
            else if (op < 74) inv.RemoveItems(new List<Group> { null });
            else if (op < 78) inv.RemoveItems(new ReadOnlyCollection<WorldObject>(inv.GetInsideWorldObjects().Distinct().Take(3).ToList()));
            else if (op < 80) inv.ClearContent(4 + r.Next(12));
            else if (op < 82) inv.DestroyAllItemsInside(false);
            else if (op < 85) { inv.SetSize(1 + r.Next(6)); inv.DropObjectsIfNotEnoughSpace(Vector3.zero, true); inv.SetSize(12); }
            else if (op < 87) all.Remove(inv.GetId());
            for (int q = 0; q < 2 && items.Count > 0; q++)
            {
                // Half the lookups are for items added recently, which are the ones held by several inventories.
                var w = q == 0 ? items[r.Next(items.Count)] : items[Math.Max(0, items.Count - 1 - r.Next(200))];
                var expected = ItemIndex.FindVanilla(all, w);
                compared++; if (expected != null) found++;
                if (all.Values.Count(x => x.ContainWorldObject(w)) > 1) multi++;
                Check(ReferenceEquals(ItemIndex.Find(all, w), expected), $"items seed {seed} step {step}");
            }
        }
        Out($"items seed {seed}: {compared} lookups, {found} found, {multi} in several inventories");
        Check(found > 1000 && multi > 20 && found < compared, "item test covers all cases");
    }

    static void Placed(int seed)
    {
        var r = new System.Random(seed);
        var handler = Blank<WorldObjectsHandler>();
        var all = new Dictionary<int, WorldObject>();
        Set(handler, "_allWorldObjects", all);
        AccessTools.Field(typeof(WorldObjectsHandler), "Instance").SetValue(null, handler);
        var known = new List<WorldObject>();
        Vector3 Pos() => new Vector3(r.Next(1, 100), r.Next(1, 10), r.Next(1, 100));
        int hitsTotal = 0;
        for (int step = 0; step < 30000; step++)
        {
            int op = r.Next(100);
            if (known.Count < 50 || op < 30)
            {
                int id = r.Next(20) == 0 && known.Count > 0 ? known[r.Next(known.Count)].GetId() : r.Next(1, 1 << 30); // sometimes replaces an id
                var w = new WorldObject(id, null);
                if (r.Next(3) == 0) w.SetGameObject(Go());
                w.SetPositionAndRotation(Pos(), Quaternion.identity, r.Next(1, 4));
                all[id] = w; known.Add(w);
                PlacedObjects.Update(all, w); // what the StoreNewWorldObject hook does
            }
            else
            {
                var w = known[r.Next(known.Count)];
                if (op < 50) w.SetGameObject(Go(r.Next(8) != 0));
                else if (op < 58) w.SetGameObject(null);
                else if (op < 82) { if (all.TryGetValue(w.GetId(), out var l) && l == w) all.Remove(w.GetId()); if (r.Next(2) == 0) PlacedObjects.Remove(w); if (r.Next(3) != 0) known.Remove(w); }
                else if (op < 90) w.SetPositionAndRotation(Pos(), Quaternion.identity, r.Next(1, 4));
                else if (op < 91) w.SetPlanetHash(r.Next(0, 4));
                else if (op < 93) w.ResetPositionAndRotation();
                else if (op < 95 && w.GetGameObject() is object) Ptr.SetValue(w.GetGameObject(), IntPtr.Zero); // destroyed by Unity
            }
            if (step % 5 == 0 && known.Count > 0)
            {
                var self = known[r.Next(known.Count)];
                var fast = new List<WorldObject>(); var slow = new List<WorldObject>();
                var c = Pos(); float range = r.Next(5, 90);
                PlacedObjects.Find(all, self, c, range, fast);
                PlacedObjects.FindVanilla(all, self, c, range, slow);
                hitsTotal += slow.Count;
                Check(fast.SequenceEqual(slow), $"placed seed {seed} step {step}: {fast.Count} vs {slow.Count}");
            }
        }
        Out($"placed seed {seed}: {hitsTotal} hits compared in order, {all.Count} objects");
        Check(hitsTotal > 5000, "placed test covers hits");
    }

    static void Supplies(int seed)
    {
        var r = new System.Random(seed);
        var groups = Enumerable.Range(0, 12).Select(_ => NewGroup()).ToArray();
        for (int i = 0; i < groups.Length; i++) { Set(groups[i], "id", "g" + i); Set(groups[i], "stableHashCode", i + 1); }
        var supplies = new List<Inventory>();
        int compared = 0;
        for (int step = 0; step < 4000; step++)
        {
            int op = r.Next(10);
            if (supplies.Count < 5 || op < 2) { supplies.Insert(r.Next(supplies.Count + 1), new Inventory(step, 5, null, new HashSet<Group>(groups.Where(_ => r.Next(5) == 0)))); SupplyIndex.ListChanged(supplies); }
            else
            {
                var e = supplies[r.Next(supplies.Count)].GetLogisticEntity(); // these rely on the entity hooks alone
                if (op < 4) e.AddSupplyGroup(groups[r.Next(12)]);
                else if (op < 5) e.RemoveSupplyGroup(groups[r.Next(12)]);
                else if (op < 6) e.AddDemandGroup(groups[r.Next(12)]);
                else if (op < 7) e.SetSupplyGroups(new HashSet<Group>(groups.Where(_ => r.Next(5) == 0)));
                else if (op < 8 && r.Next(4) == 0) e.ClearSupplyGroups();
                else if (op < 9 && supplies.Count > 40) { supplies.RemoveAt(r.Next(supplies.Count)); SupplyIndex.ListChanged(supplies); }
            }
            foreach (var g in groups)
            {
                int k = r.Next(supplies.Count + 1); compared++;
                Check(SupplyIndex.Next(supplies, g, k) == SupplyIndex.NextVanilla(supplies, g, k), $"supplies seed {seed} step {step}");
            }
        }
        Out($"supplies seed {seed}: {compared} compared");
    }

    /// <summary>The picker against vanilla's own steps: collect everything into a HashSet, then walk it.</summary>
    static void Recipes(int seed)
    {
        var r = new System.Random(seed);
        var groups = Enumerable.Range(0, 8).Select(_ => NewGroup()).ToArray();
        var picker = new RecipePicker(); var inRange = new HashSet<WorldObject>(); var picked = new HashSet<WorldObject>();
        int complete = 0;
        for (int n = 0; n < 20000; n++)
        {
            var pool = Enumerable.Range(1, 1 + r.Next(40)).Select(i => new WorldObject(i, groups[r.Next(groups.Length)])).ToList();
            var offered = Enumerable.Range(0, r.Next(60)).Select(_ => pool[r.Next(pool.Count)]).ToList(); // with repeats
            var recipe = Enumerable.Range(0, r.Next(10)).Select(_ => groups[r.Next(groups.Length)]).ToList();
            inRange.Clear(); foreach (var w in offered) inRange.Add(w);
            picked.Clear(); picker.Start(recipe, picked); // the set is reused, like the game's
            foreach (var w in offered)
            {
                if (picker.Done) break;
                int missing = picker.Find(w.GetGroup());
                if (missing >= 0) picker.Take(w, missing);
            }
            var vanilla = RecipePicker.PickVanilla(inRange, recipe);
            Check(picked.SequenceEqual(vanilla), $"recipe picks, seed {seed} round {n}");
            Check(picker.Done == (vanilla.Count == recipe.Count), $"recipe complete, seed {seed} round {n}");
            // The game walks the picked set again to choose from it.
            Check(RecipePicker.PickVanilla(picked, recipe).SequenceEqual(vanilla), $"recipe second walk, seed {seed} round {n}");
            if (picker.Done) complete++;
        }
        Out($"recipes seed {seed}: 20000 compared, {complete} complete");
    }

    static void Speed()
    {
        // Sizes from the profiled save: 138k objects, 15k placed, 12k inventories holding 107k items.
        var handler = WorldObjectsHandler.Instance; var all = new Dictionary<int, WorldObject>(); Set(handler, "_allWorldObjects", all);
        var r = new System.Random(1); ItemIndex.Clear();
        var invs = new Dictionary<int, Inventory>(); var inside = new List<WorldObject>();
        for (int i = 1; i <= 138000; i++)
        {
            var w = new WorldObject(i, null); all[i] = w;
            if (i % 9 == 0) { w.SetPositionAndRotation(new Vector3(r.Next(1, 3000), 5, r.Next(1, 3000)), Quaternion.identity, 1 + i % 6); w.SetGameObject(Go()); }
            else if (inside.Count < 107000) { int id = inside.Count / 9 + 1; if (!invs.TryGetValue(id, out var v)) invs[id] = v = new Inventory(id, 20); v.AddItem(w); inside.Add(w); }
        }
        var hits = new List<WorldObject>(); var sw = new System.Diagnostics.Stopwatch();
        double Time(int n, Action a) { a(); sw.Restart(); for (int i = 0; i < n; i++) a(); return sw.Elapsed.TotalMilliseconds / n; }
        var self = all[9];
        double sv = Time(30, () => { hits.Clear(); PlacedObjects.FindVanilla(all, self, self.GetPosition(), 100, hits); });
        double sf = Time(300, () => { hits.Clear(); PlacedObjects.Find(all, self, self.GetPosition(), 100, hits); });
        double iv = Time(60, () => ItemIndex.FindVanilla(invs, inside[r.Next(inside.Count)]));
        double jf = Time(20000, () => ItemIndex.Find(invs, inside[r.Next(inside.Count)]));
        Out($"SPEED range search {sv:F3} ms -> {sf:F3} ms; item lookup {iv:F3} ms -> {jf:F5} ms");
    }
}
