using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using HarmonyLib;
using PlanetFaster.Patches;
using PlanetFaster.Tweaks;
using PlanetFaster.Tweaks.Overview;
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
        // Independent parts, which run.py runs side by side. Everything above is run by each of them, as the patches must be in place.
        var parts = new Dictionary<string, Action> { ["small"] = () => { Rates(); Small(); Places(); }, ["save"] = Saves };
        for (int i = 1; i <= 6; i++) { int seed = i; parts["items" + i] = () => Items(seed); parts["placed" + i] = () => Placed(seed); parts["supplies" + i] = () => Supplies(seed); parts["recipes" + i] = () => Recipes(seed); }
        parts["speed"] = Speed;
        var only = Environment.GetEnvironmentVariable("PLANETFASTER_PARTS")?.Split(',');
        foreach (var name in only ?? new string[0]) Check(name == "" || parts.ContainsKey(name), "unknown part " + name);
        foreach (var part in parts)
        {
            if (only != null && !only.Contains(part.Key)) continue;
            var time = System.Diagnostics.Stopwatch.StartNew();
            part.Value();
            Out($"part {part.Key}: {time.Elapsed.TotalSeconds:F1} s");
        }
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

    /// <summary>Things whose place and coordinates the wiki gives.</summary>
    static readonly (string planet, string place, float x, float y, float z)[] Known =
    {
        ("Prime", "Starting Valley", 260, 27, 487), ("Prime", "Steep Hill", 291, 162, 1008), ("Prime", "Aluminum Hills", 1023, 17, 7), ("Prime", "Iridium Mine", 834, 40, 1194),
        ("Prime", "Cracked Spires", 400, 5, -246), ("Prime", "Central Plateau", 922, 19, 357), ("Prime", "Labyrinth Canyons", 1481, 13, 650), ("Prime", "Sand Falls", 463, 66, 1567),
        ("Prime", "The Grand Rift", 2157, 3, 242), ("Prime", "The Highlands", 1749, 1, 1993), ("Prime", "Gate Desert", 928, 86, -776), ("Prime", "Sand Falls", 707, 155, 1888),
        ("Prime", "Mushroom River", -422, -56, 111), ("Prime", "Waterfall", -142, 181, 784), ("Prime", "Ancient City", 642, 24, 2087), ("Prime", "Lost Paradise", 1102, 124, 2933),
        ("Prime", "Lost Paradise", 1102, 124, 2933), ("Prime", "Waterfall", -855, 285, 595), ("Prime", "Waterfall", -715, 52, 289), ("Prime", "Waterfall", -979, 46, 646),
        ("Prime", "Cenote", -183, 73, 1934), ("Prime", "Volcano", -1060, 66, -128), ("Prime", "Cascades", -1060, 67, 1928), ("Prime", "Rainbow Caves", 2111, 36, 1844),
        ("Prime", "Red Falls", 2461, 126, -601), ("Prime", "Lush Desert", -648, 66, -1248), ("Prime", "Toxic Caves", -1036, 44, -1272), ("Prime", "Waterfall", -585, 53, 100),
        ("Prime", "Beach", -1371, 78, 1336), ("Toxicity", "Sulfur Canyon", 1855, 364, -12), ("Toxicity", "Toxic Plains", 1481, 423, -261), ("Toxicity", "Toxic Plains", 1266, 516, -1227),
        ("Toxicity", "Train Cave", 722, 468, -260), ("Toxicity", "Extraction Vehicles", 459, 510, -376), ("Toxicity", "Extraction Vehicles", 527, 539, -1027), ("Toxicity", "Extraction Vehicles", -693, 439, -759),
        ("Toxicity", "White Quarry", 484, 512, -1691), ("Toxicity", "Amber Dead Forest", 448, 571, 221), ("Toxicity", "Mycelium Caves", 130, 476, 435), ("Toxicity", "Mycelium Caves", 291, 184, 283),
        ("Toxicity", "Research Center", -979, 181, -430), ("Toxicity", "Little Lake", -1918, 405, -930), ("Toxicity", "Organic Platforms", -1728, 375, 808), ("Toxicity", "Purification Complex", -1373, 325, 1574),
        ("Toxicity", "Dam", -618, 272, 1907), ("Toxicity", "Mangrove", -258, 301, 1481), ("Toxicity", "Spore Tower", 633, 284, 2473), ("Toxicity", "Prison", 818, 301, 1376),
        ("Toxicity", "Prison", 863, 307, 1454), ("Toxicity", "Prison", 858, 307, 1456), ("Toxicity", "Fungus Rift", 266, 164, 1076), ("Toxicity", "Fungus Rift", 81, 253, 796),
        ("Humble", "Coral Valley", -10, 212, 3), ("Humble", "Coral Valley", 449, 153, 28), ("Humble", "Black Rift", 723, 222, -703), ("Humble", "Dune Crater", 880, 64, 213),
        ("Humble", "Black Rift", 979, 150, -1268), ("Humble", "Coral Caverns", 245, 65, 461), ("Humble", "Frozen Caverns", 342, 199, 911), ("Humble", "Sulfur Waterfalls", 264, 332, -692),
        ("Humble", "Frozen Plateau", 1511, 363, 873), ("Humble", "Frozen Caverns", 164, 353, 1187), ("Humble", "Underground Caverns", -201, -4, -375), ("Humble", "Crystal Field", 2191, 184, 128),
        ("Humble", "Sea of Fog", -1350, -3, 114), ("Humble", "Volcano", -767, 386, -663), ("Humble", "Frozen Caverns", -153, 154, 857), ("Humble", "Dark Cavern", 934, 38, 511),
        ("Humble", "Sea of Fog", -346, -101, 253), ("Humble", "Frozen Caverns", 20, 157, 933), ("Humble", "Golden Tree Cavern", 563, 4, 287), ("Humble", "Volcano", 295, 192, -1269),
        ("Humble", "Volcano Caverns", -380, 338, -1466), ("Humble", "Zeolite Crater", 883, 163, 481), ("Humble", "Forest Crater", 2322, 264, -1097), ("Humble", "Rocky Beach", -1544, -70, 1166),
        ("Humble", "Purple Biome", -1267, -101, -988), ("Aqualis", "Low Platforms", 2764, 152, 520), ("Aqualis", "Low Platforms", 2807, 149, 205), ("Aqualis", "Rising Reefs", -1278, 288, 181),
        ("Aqualis", "Rising Reefs", -1277, 164, 407), ("Aqualis", "Sulfuric Islands", 1779, 86, -2159), ("Aqualis", "Eroded Arches", 609, 397, -2240), ("Aqualis", "Eroded Arches", 494, 31, -1969),
        ("Aqualis", "Frontier Islands", 2072, 240, 2422), ("Aqualis", "Frontier Islands", 1857, 149, 2731), ("Aqualis", "Giant Shells", -1003, 251, 2594), ("Aqualis", "Giant Shells", -859, 48, 2219),
        ("Aqualis", "Tower Islands", -962, 244, -592), ("Aqualis", "Tower Islands", -874, 343, -712), ("Aqualis", "Tower Islands", -394, 235, -746), ("Selenea", "Silent Plains", 2601, 191, 1288),
        ("Selenea", "Blazar Mine", 711, 91, 1337), ("Selenea", "Aether Peak", 1482, 356, 288), ("Selenea", "Whisper Valley", 802, 147, -1598), ("Prime", "Starting Valley", 599, 1, 683),
        ("Humble", "Coral Valley", -152, 163, 123),
    };

    static void Places()
    {
        var maps = new Dictionary<string, PlaceMap>();
        PlaceMap Map(string planet) => PlaceMap.Read(typeof(PlaceMap).Assembly.GetManifestResourceStream("Places.bin"), planet);
        int named = 0;
        foreach (var (planet, place, x, y, z) in Known)
        {
            if (!maps.TryGetValue(planet, out var map)) maps[planet] = map = Map(planet);
            string found = map.At(x, y, z);
            if (found == place) named++; else Out($"{planet} {x} {y} {z}: {found ?? "no name"}, not {place}");
        }
        Out($"places: {named} of {Known.Length} as on the wiki");
        Check(named >= Known.Length * 0.9, "places have the names from the wiki");
        foreach (string planet in new[] { "Skeo", "Magnetaris", "Selenea" }) Check(Map(planet) != null, planet + " has places");
        Check(Map("LockedMoon") == null, "a planet of another mod has no places");
        Check(maps["Prime"].At(20000, 0, 20000) == null, "nothing far outside");
        var clock = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < 1000; i++) maps["Prime"].At(600 + i, 10, 700);
        Out($"places: {clock.Elapsed.TotalMilliseconds / 1000:F3} ms for each look");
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

    static void Rates()
    {
        // Against a plain list of everything that happened.
        var r = new System.Random(3);
        var rates = new ItemRates<string>();
        var log = new List<(string item, bool made, float time)>();
        float now = 100f, start = now;
        for (int step = 0; step < 20000; step++)
        {
            now += r.Next(400) == 0 ? r.Next(700) : (float)r.NextDouble();
            var item = "i" + r.Next(4); bool made = r.Next(3) != 0;
            if (step == 0) start = now; // counting starts with the first item
            rates.Add(item, made, now); log.Add((item, made, now));
            if (step % 50 != 0) continue;
            long last = (long)((now - start) / 10f);
            float from = last < 30 ? 0f : (last - 29) * 10f, minutes = (now - start - from) / 60f;
            Check(Math.Abs(rates.Minutes(now) - minutes) < 0.001f && minutes <= 5.001f, "rate window");
            var shown = rates.PerMinute(now).ToDictionary(x => x.item);
            if (minutes < 0.05f) continue;
            foreach (var g in log.Where(x => (long)((x.time - start) / 10f) > last - 30).GroupBy(x => x.item))
                Check(Math.Abs(shown[g.Key].made * minutes - g.Count(x => x.made)) < 0.1f && Math.Abs(shown[g.Key].used * minutes - g.Count(x => !x.made)) < 0.1f, $"rates step {step}");
            if (log.Count > 4000) log.RemoveRange(0, 2000);
        }
        Check(!rates.PerMinute(now + 1000f).Any(), "old rates are forgotten");
        Check(ItemRates<string>.Left(100, 10, 30) == 5f && float.IsInfinity(ItemRates<string>.Left(100, 30, 30)), "time left");
        Check(RatesPage.Forecast(5.2f) == "runs out in 5 min" && RatesPage.Forecast(float.PositiveInfinity) == "", "forecast text");
    }

    static void Small()
    {
        Check(FindPage.Matches("Super Alloy", "all sup") && !FindPage.Matches("Super Alloy", "iron") && FindPage.Matches("Iron", " "), "item search");
        var g = Enumerable.Range(0, 5).Select(i => { var x = NewGroup(); Set(x, "id", "g" + i); return x; }).ToArray();
        var needs = new Dictionary<Group, int> { [g[3]] = 2, [g[4]] = 1 };
        var has = new Dictionary<Group, int> { [g[2]] = 5, [g[0]] = 1, [g[3]] = 1 };
        Check(ItemsInRange.Order(has, needs, x => x.id).SequenceEqual(new[] { g[3], g[4], g[0], g[2] }), "items in range order");
        Check(BottleneckPage.Missing(needs, has, x => x.id) == "g3, g4", "missing ingredients");
        has[g[3]] = 2; has[g[4]] = 1;
        Check(BottleneckPage.Missing(needs, has, x => x.id) == null, "nothing missing");
        // A camera at the origin looking along -z, 90 degrees wide, seeing 1 to 100 m.
        var m = Matrix4x4.zero; m.m00 = 1; m.m11 = 1; m.m22 = -101f / 99f; m.m23 = -200f / 99f; m.m32 = -1;
        SpinningParts.Planes(m);
        Check(!SpinningParts.Outside(new Vector3(0, 0, -50), 0) && SpinningParts.Outside(new Vector3(0, 0, 50), 5) && SpinningParts.Outside(new Vector3(80, 0, -50), 5)
            && !SpinningParts.Outside(new Vector3(52, 0, -50), 5) && SpinningParts.Outside(new Vector3(0, -80, -50), 5) && SpinningParts.Outside(new Vector3(0, 0, -130), 5), "picture sides");
    }

    /// <summary>Loads a real save the way the game does, writes it again, and compares the text. Set PLANETFASTER_SAVE to a copy of a save file.</summary>
    static void Saves()
    {
        var path = Environment.GetEnvironmentVariable("PLANETFASTER_SAVE");
        if (string.IsNullOrEmpty(path)) { Out("save comparison skipped, PLANETFASTER_SAVE is not set"); return; }
        var parts = System.IO.File.ReadAllText(path).Split('@');
        var groups = new Dictionary<string, Group>();
        Group G(string id) { if (!groups.TryGetValue(id, out var x)) { groups[id] = x = NewGroup(); Set(x, "id", id); } return x; }
        List<Group> Gs(string ids) => string.IsNullOrEmpty(ids) ? new List<Group>() : ids.Split(',').Select(G).ToList();
        var field = new System.Text.RegularExpressions.Regex("\"(\\w+)\":(?:\"((?:[^\"\\\\]|\\\\.)*)\"|([^,}]+))");
        Dictionary<string, string> Fields(string line) => field.Matches(line).Cast<System.Text.RegularExpressions.Match>().ToDictionary(x => x.Groups[1].Value, x => x.Groups[2].Success ? x.Groups[2].Value : x.Groups[3].Value);
        var lines = parts[3].Trim('\r').Split(new[] { "|\n" }, StringSplitOptions.None).ToList();
        int all = lines.Count;
        lines.RemoveAll(l => l.Contains("\"hunger\"") || (l.Contains("\"text\"") && System.Text.RegularExpressions.Regex.IsMatch(Fields(l)["text"], "[^ -~]|[/<>&'\\\\]"))); // written by Unity, which isn't here
        var objects = new Dictionary<int, WorldObject>();
        foreach (var l in lines)
        {
            var f = Fields(l);
            string S(string k) => f.TryGetValue(k, out var v) ? v : ""; int I(string k) => f.TryGetValue(k, out var v) ? int.Parse(v) : 0;
            objects.Add(I("id"), new WorldObject(I("id"), G(S("gId")), DataTreatments.StringToVector3(S("pos")), DataTreatments.StringToQuaternion(S("rot")), I("planet"), I("liPlanet"), DataTreatments.StringToColor(S("color")),
                S("text"), Gs(S("liGrps")), I("liId"), DataTreatments.StringToIntList(S("siIds")), DataTreatments.StringToIntList(S("pnls")), I("grwth"), I("set"), I("trtInd"), I("trtVal"), 0f, DataTreatments.StringToVector2Int(S("count")), I("linkedWo")));
        }
        var invLines = parts[4].Trim('\r').Split(new[] { "|\n" }, StringSplitOptions.None);
        var inventories = new Dictionary<int, Inventory>();
        foreach (var l in invLines)
        {
            var f = Fields(l);
            string S(string k) => f.TryGetValue(k, out var v) ? v : "";
            inventories.Add(int.Parse(f["id"]), new Inventory(int.Parse(f["id"]), int.Parse(f["size"]), S("woIds").Split(',').Where(x => x != "").Select(x => objects.TryGetValue(int.Parse(x), out var w) ? w : new WorldObject(int.Parse(x), null)).ToList(),
                new HashSet<Group>(Gs(S("supplyGrps"))), new HashSet<Group>(Gs(S("demandGrps"))), int.Parse(f.TryGetValue("priority", out var p) ? p : "0")));
        }
        var writer = new SaveWriter();
        var time = System.Diagnostics.Stopwatch.StartNew();
        writer.Copy(objects, inventories);
        double first = time.Elapsed.TotalMilliseconds; time.Restart();
        writer.Copy(objects, inventories);
        double copy = time.Elapsed.TotalMilliseconds;
        // The whole file through the real writing code, twice: a new file, and one that replaces another.
        string file = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "planetfaster-test-" + System.Diagnostics.Process.GetCurrentProcess().Id + ".json");
        string expected = "\r" + string.Join("|\n", lines) + "\r@" + parts[4] + "@";
        for (int i = 0; i < 2; i++)
        {
            var job = new AutosavePatches.Job { Path = file, Parts = new Action<System.IO.TextWriter>[] { writer.WriteObjects, writer.WriteInventories } };
            AutosavePatches.Run(job);
            Check(job.Error == null, "writing: " + job.Error);
            Check(System.IO.File.ReadAllText(file) == expected && !System.IO.File.Exists(file + ".unfinished"), "the written save is the same");
            Check(System.IO.File.ReadAllBytes(file)[0] == 0xEF, "byte order mark");
            if (i == 1) Out($"save: {lines.Count} of {all} objects and {invLines.Length} inventories written the same; copying took {first:F0} ms, then {copy:F0} ms, writing {job.ThreadMs:F0} ms");
        }
        // A write that fails must leave the last save alone.
        var failing = new AutosavePatches.Job { Path = file, Parts = new Action<System.IO.TextWriter>[] { writer.WriteObjects, _ => throw new System.IO.IOException("disk full") } };
        AutosavePatches.Run(failing);
        Check(failing.Error is System.IO.IOException && System.IO.File.ReadAllText(file) == expected, "a failed save keeps the last one");
        System.IO.File.Delete(file); System.IO.File.Delete(file + ".unfinished");
    }

    static void Speed()
    {
        // Sizes from the profiled save: 138k objects, 15k placed, 12k inventories holding 107k items.
        var handler = WorldObjectsHandler.Instance = Blank<WorldObjectsHandler>(); var all = new Dictionary<int, WorldObject>(); Set(handler, "_allWorldObjects", all);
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
