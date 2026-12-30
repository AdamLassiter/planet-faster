using HarmonyLib;
using SpaceCraft;
using UnityEngine;

namespace PlanetFaster.Patches;

/// <summary>
/// Every optimizer ends its update by cancelling the energy update waiting for the next frame and queueing it again.
/// Repeating that in the same frame changes nothing, unless another energy update was started in between.
/// </summary>
[HarmonyPatch]
internal static class EnergyUpdatePatches
{
    static RequireEnergyHandler _queuedOn;
    static bool _queuedInit;
    static int _queuedFrame = -1;

    [HarmonyPrefix, HarmonyPatch(typeof(RequireEnergyHandler), nameof(RequireEnergyHandler.UpdateAllEnergyRequesterDelayed))]
    static bool Queue(RequireEnergyHandler __instance, bool isInit)
    {
        int frame = Time.frameCount;
        if (Settings.OptimizerUpdates && _queuedFrame == frame && _queuedInit == isInit && ReferenceEquals(_queuedOn, __instance)) return false;
        _queuedOn = __instance; _queuedInit = isInit; _queuedFrame = frame;
        return true;
    }

    [HarmonyPrefix, HarmonyPatch(typeof(RequireEnergyHandler), nameof(RequireEnergyHandler.UpdateAllEnergyRequester))]
    static void StartedDirectly() => _queuedFrame = -1;
}
