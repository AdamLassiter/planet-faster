using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using SpaceCraft;
using UnityEngine;

namespace PlanetFaster.Patches;

/// <summary>
/// Changing a machine's speed restarts its timer, and stopping a timer makes Unity walk a list of all running ones.
/// Optimizers do that once per fuse and machine. Here each machine restarts once, at the end of the same frame. A wait counts
/// from the time of the frame, so it runs out at the same moment.
/// </summary>
[HarmonyPatch]
internal static class MachineTimerPatches
{
    static readonly HashSet<MachineGenerator> _generators = new HashSet<MachineGenerator>();
    static readonly HashSet<MachineRocketBackAndForth> _rockets = new HashSet<MachineRocketBackAndForth>();
    static bool _changingRocket;

    [HarmonyPrefix, HarmonyPatch(typeof(MachineGenerator), nameof(MachineGenerator.AddToGenerationSpeedMultiplier))]
    static bool GeneratorSpeed(MachineGenerator __instance, float speedMultiplierToAdd)
    {
        if (!Settings.OptimizerUpdates || CoroutineHandler.Instance == null || __instance._coroutine == null) return true;
        __instance._speedMultiplier += speedMultiplierToAdd;
        _generators.Add(__instance);
        return false;
    }

    [HarmonyPrefix, HarmonyPatch(typeof(MachineRocketBackAndForth), nameof(MachineRocketBackAndForth.AddToRocketBackAndForthSpeedMultiplier))]
    static void RocketSpeed() => _changingRocket = Settings.OptimizerUpdates;

    [HarmonyFinalizer, HarmonyPatch(typeof(MachineRocketBackAndForth), nameof(MachineRocketBackAndForth.AddToRocketBackAndForthSpeedMultiplier))]
    static void RocketSpeedDone() => _changingRocket = false;

    [HarmonyPrefix, HarmonyPatch(typeof(MachineRocketBackAndForth), nameof(MachineRocketBackAndForth.StartGrowth))]
    static bool RocketTimer(MachineRocketBackAndForth __instance)
    {
        if (!_changingRocket) return true;
        _rockets.Add(__instance);
        return false;
    }

    // The old timer may be due in this very frame. Vanilla has stopped it by now, so it must end without doing anything.

    static readonly FieldInfo _generatorOf = Owner(typeof(MachineGenerator), nameof(MachineGenerator.TryToGenerate));
    static readonly FieldInfo _rocketOf = Owner(typeof(MachineRocketBackAndForth), nameof(MachineRocketBackAndForth.UpdateGrowth));

    static FieldInfo Owner(Type type, string coroutine) =>
        AccessTools.Field(AccessTools.EnumeratorMoveNext(AccessTools.Method(type, coroutine)).DeclaringType, "<>4__this");

    [HarmonyPrefix, HarmonyPatch(typeof(MachineGenerator), nameof(MachineGenerator.TryToGenerate), MethodType.Enumerator)]
    static bool OldGeneratorTimer(object __instance, ref bool __result)
    {
        if (_generators.Count == 0 || !_generators.Contains((MachineGenerator)_generatorOf.GetValue(__instance))) return true;
        __result = false;
        return false;
    }

    [HarmonyPrefix, HarmonyPatch(typeof(MachineRocketBackAndForth), nameof(MachineRocketBackAndForth.UpdateGrowth), MethodType.Enumerator)]
    static bool OldRocketTimer(object __instance, ref bool __result)
    {
        if (_rockets.Count == 0 || !_rockets.Contains((MachineRocketBackAndForth)_rocketOf.GetValue(__instance))) return true;
        __result = false;
        return false;
    }

    static readonly List<MachineGenerator> _generatorsNow = new List<MachineGenerator>();
    static readonly List<MachineRocketBackAndForth> _rocketsNow = new List<MachineRocketBackAndForth>();

    /// <summary>Runs after all timers and updates of the frame.</summary>
    public static void LateUpdate()
    {
        if (_generators.Count == 0 && _rockets.Count == 0) return;
        _generatorsNow.AddRange(_generators); _rocketsNow.AddRange(_rockets);
        _generators.Clear(); _rockets.Clear(); // the new timers must not be taken for old ones
        var timers = CoroutineHandler.Instance;
        if (timers != null)
        {
            foreach (var g in _generatorsNow)
            {
                if (g == null || g._coroutine == null) continue; // destroyed meanwhile
                timers.StopCoroutine(g._coroutine);
                g._coroutine = timers.StartCoroutine(g.TryToGenerate(g.GetGenerationSpeed()));
            }
            foreach (var r in _rocketsNow)
                if (r != null) r.StartGrowth();
        }
        _generatorsNow.Clear(); _rocketsNow.Clear();
    }
}
