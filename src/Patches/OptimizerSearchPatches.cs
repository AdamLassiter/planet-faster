using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using SpaceCraft;
using UnityEngine;

namespace PlanetFaster.Patches;

/// <summary>
/// Machine optimizers search their surroundings once per update instead of once per fuse, and share what they
/// learn about nearby objects. Nothing moves in between, so every search would find the same machines. While a world loads,
/// all optimizers update in one frame.
/// </summary>
[HarmonyPatch]
internal static class OptimizerSearchPatches
{
    internal sealed class Scope
    {
        public List<KeyValuePair<GameObject, Group>> Hits;
        public readonly Dictionary<object, List<GameObject>> Sorted = new Dictionary<object, List<GameObject>>();
    }

    /// <summary>Results found so far in the optimizer update that is running, or null outside of one.</summary>
    static Scope _scope;

    internal static MethodBase Callback()
    {
        foreach (var t in typeof(MachineOptimizer).GetNestedTypes(BindingFlags.NonPublic | BindingFlags.Public))
            foreach (var m in t.GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly))
                if (m.Name.StartsWith("<ChangeMultiplierDependingOnFuses>")) return m;
        return null;
    }

    static MethodBase TargetMethod() => Callback();

    static void Prefix(out Scope __state)
    {
        __state = _scope;
        _scope = Settings.OptimizerUpdates ? new Scope() : null;
    }

    static void Finalizer(Scope __state) => _scope = __state;

    static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> code)
    {
        int replaced = 0;
        foreach (var c in code)
        {
            if (c.operand is MethodInfo m && m.DeclaringType == typeof(MachineOptimizer))
            {
                MethodInfo with = null;
                if (m.Name == "GetWorldObjectsOfGenerators")
                    with = AccessTools.Method(typeof(OptimizerSearchPatches), nameof(InRange)).MakeGenericMethod(m.GetGenericArguments());
                if (m.Name == "GetWorldObjectsOfMachines") with = AccessTools.Method(typeof(OptimizerSearchPatches), nameof(InRangeByUnit));
                if (with != null) { c.opcode = OpCodes.Call; c.operand = with; replaced++; }
            }
            yield return c;
        }
        if (replaced != 4) throw new InvalidOperationException($"expected 4 searches, found {replaced}");
    }

    /// <summary>MachineOptimizer.GetWorldObjectsOfGenerators.</summary>
    internal static List<GameObject> InRange<T>(MachineOptimizer o) =>
        Find(o, typeof(T), (go, group) => FrameCache.Has<T>(go), () => o.GetWorldObjectsOfGenerators<T>());

    /// <summary>MachineOptimizer.GetWorldObjectsOfMachines.</summary>
    internal static List<GameObject> InRangeByUnit(MachineOptimizer o, DataConfig.WorldUnitType unit) =>
        Find(o, unit, (go, group) => group is GroupConstructible c && c.GetGroupUnitGeneration(unit) > 0f, () => o.GetWorldObjectsOfMachines(unit));

    static List<GameObject> Find(MachineOptimizer o, object key, Func<GameObject, Group, bool> wanted, Func<List<GameObject>> vanilla)
    {
        if (_scope == null) return vanilla();
        if (!_scope.Sorted.TryGetValue(key, out var result))
        {
            if (_scope.Hits == null)
            {
                var hits = new List<KeyValuePair<GameObject, Group>>();
                if (o.gameObject.activeInHierarchy) FrameCache.Search(o.transform.position, o.range, hits);
                else o._machineGetInRange.GetGroupsInRange(o.range, (go, group) => hits.Add(new KeyValuePair<GameObject, Group>(go, group)));
                _scope.Hits = hits;
            }
            var center = o.transform.position;
            var found = new List<KeyValuePair<float, GameObject>>();
            foreach (var hit in _scope.Hits)
                if (wanted(hit.Key, hit.Value)) found.Add(new KeyValuePair<float, GameObject>(Vector3.Distance(hit.Key.transform.position, center), hit.Key));
            _scope.Sorted[key] = result = SortByDistance(found);
        }
        if (Settings.Check)
        {
            var expected = vanilla();
            Checks.Report("optimizer search", Checks.Same(expected, result), $"{key}: {result.Count} machines, vanilla {expected.Count}");
            return expected;
        }
        return new List<GameObject>(result); // the caller may remove entries
    }

    /// <summary>Same sort and comparison as vanilla, so equally distant machines end up in the same order too.</summary>
    internal static List<T> SortByDistance<T>(List<KeyValuePair<float, T>> found)
    {
        found.Sort((x, y) => x.Key.CompareTo(y.Key));
        var result = new List<T>(found.Count);
        foreach (var f in found) result.Add(f.Value);
        return result;
    }

    /// <summary>Lets RecyclerFuses keep its own machine list for the rest of the update.</summary>
    internal static List<GameObject> Cached(object key, Func<List<GameObject>> make)
    {
        if (_scope == null || Settings.Check) return make();
        if (!_scope.Sorted.TryGetValue(key, out var result)) _scope.Sorted[key] = result = make();
        return new List<GameObject>(result);
    }
}
