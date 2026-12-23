using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using PlanetFaster.Patches;
using SpaceCraft;
using Unity.Netcode;
using UnityEngine;

namespace PlanetFaster.Tweaks;

/// <summary>
/// Optional gameplay change, off by default: production fuses in machine optimizers also speed up T2 recycling machines,
/// by the same rules as other machines (nearest first, bonuses add up). Only the host needs it.
/// </summary>
[HarmonyPatch]
internal static class RecyclerFuses
{
    const string RecyclerId = "RecyclingMachine2";

    internal sealed class Speed { public float Multiplier = 1f; public float Running; }

    static readonly ConditionalWeakTable<MachineDisintegrator, Speed> _speeds = new ConditionalWeakTable<MachineDisintegrator, Speed>();
    static readonly HashSet<MachineDisintegrator> _changed = new HashSet<MachineDisintegrator>();

    internal static Speed SpeedOf(MachineDisintegrator d) => _speeds.GetOrCreateValue(d);

    /// <summary>Rounded to whole seconds like MachineGenerator.GetGenerationSpeed, but never below one second.</summary>
    internal static float Period(float seconds, float multiplier) =>
        Mathf.Abs(multiplier - 1f) < 0.001f ? seconds : Mathf.Max(1f, Mathf.Round(seconds / multiplier));

    static bool IsRecycler(WorldObject wo) => wo?.GetGroup()?.GetId() == RecyclerId;

    static void Add(MachineDisintegrator d, float bonus)
    {
        SpeedOf(d).Multiplier += bonus;
        _changed.Add(d);
    }

    /// <summary>Stands in for GetWorldObjectsOfGenerators&lt;MachineGenerator&gt; where production fuses pick their machines.</summary>
    internal static List<GameObject> ProductionMachines(MachineOptimizer o) => OptimizerSearchPatches.Cached(RecyclerId, () => Search(o));

    static List<GameObject> Search(MachineOptimizer o)
    {
        var machines = OptimizerSearchPatches.InRange<MachineGenerator>(o);
        if (!NetworkManager.Singleton.IsServer) return machines; // the host decides
        int before = machines.Count;
        foreach (var go in OptimizerSearchPatches.InRange<MachineDisintegrator>(o))
            if (IsRecycler(go.GetComponent<WorldObjectAssociated>()?.GetWorldObject())) machines.Add(go);
        if (machines.Count == before) return machines;
        var center = o.transform.position;
        machines.Sort((x, y) => Vector3.Distance(x.transform.position, center).CompareTo(Vector3.Distance(y.transform.position, center)));
        return machines;
    }

    [HarmonyPostfix, HarmonyPatch(typeof(MachineOptimizer), nameof(MachineOptimizer.ApplyMultiplierToMachines))]
    static void Apply(List<GameObject> machines, GroupItem fuseGroup, int numberOfMachines)
    {
        if (fuseGroup.GetItemSubCategory() != DataConfig.ItemSubCategory.FuseProduction || !NetworkManager.Singleton.IsServer) return;
        for (int i = 0; i < machines.Count && i < numberOfMachines; i++)
            if (machines[i].TryGetComponent<MachineDisintegrator>(out var d)) Add(d, fuseGroup.GetGroupValue() / 100f);
    }

    /// <summary>Takes recyclers out before vanilla undoes its bonuses, because it expects a MachineGenerator on every entry.</summary>
    [HarmonyPrefix, HarmonyPatch(typeof(MachineOptimizer), nameof(MachineOptimizer.RemovePreviouslySetWorldObjects))]
    static void Undo(MachineOptimizer __instance)
    {
        var modified = __instance._modifiedWorldObjects;
        var fuses = __instance._fuseGroupsForWorldObjects;
        for (int i = modified.Count - 1; i >= 0; i--)
        {
            if (!IsRecycler(modified[i])) continue;
            var go = modified[i].GetGameObject();
            if (go != null && go.TryGetComponent<MachineDisintegrator>(out var d)) Add(d, fuses[i].GetGroupValue() / -100f);
            modified.RemoveAt(i);
            fuses.RemoveAt(i);
        }
    }

    [HarmonyPrefix, HarmonyPatch(typeof(MachineDisintegrator), nameof(MachineDisintegrator.TryToDesintegrate))]
    static void Start(MachineDisintegrator __instance, ref float timeRepeat)
    {
        var s = SpeedOf(__instance);
        s.Running = timeRepeat = Period(timeRepeat, s.Multiplier);
    }

    /// <summary>The time shown when looking at the machine.</summary>
    [HarmonyPostfix, HarmonyPatch(typeof(MachineDisintegrator), nameof(MachineDisintegrator.GetBreakEvery))]
    static void Shown(MachineDisintegrator __instance, ref float __result) => __result = Period(__result, SpeedOf(__instance).Multiplier);

    /// <summary>Once per frame, so removing and re-adding the same bonus doesn't reset a machine's timer.</summary>
    public static void Update()
    {
        if (_changed.Count == 0) return;
        int restarted = 0;
        float shortest = float.MaxValue, longest = 0f;
        foreach (var d in _changed)
        {
            if (d == null || d._coroutine == null || CoroutineHandler.Instance == null) continue; // not started yet: Start applies it
            float period = Period(d.breakEveryXSec, SpeedOf(d).Multiplier);
            if (period == SpeedOf(d).Running) continue;
            CoroutineHandler.Instance.StopCoroutine(d._coroutine);
            d._coroutine = CoroutineHandler.Instance.StartCoroutine(d.TryToDesintegrate(d.breakEveryXSec));
            restarted++;
            shortest = Mathf.Min(shortest, period); longest = Mathf.Max(longest, period);
        }
        _changed.Clear();
        if (restarted > 0) Settings.Log?.LogInfo($"RecyclerFuses: {restarted} recyclers changed speed, now one item every {shortest}-{longest} s.");
    }
}

[HarmonyPatch]
internal static class RecyclerFuseSearchPatch
{
    static MethodBase TargetMethod() => OptimizerSearchPatches.Callback();

    static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> code)
    {
        int replaced = 0;
        foreach (var c in code)
        {
            if (c.operand is MethodInfo m && (m.Name == "GetWorldObjectsOfGenerators" || m.Name == nameof(OptimizerSearchPatches.InRange)) && m.GetGenericArguments()[0] == typeof(MachineGenerator))
            {
                c.opcode = OpCodes.Call;
                c.operand = AccessTools.Method(typeof(RecyclerFuses), nameof(RecyclerFuses.ProductionMachines));
                replaced++;
            }
            yield return c;
        }
        if (replaced != 1) throw new System.InvalidOperationException($"expected one search, found {replaced}");
    }
}
