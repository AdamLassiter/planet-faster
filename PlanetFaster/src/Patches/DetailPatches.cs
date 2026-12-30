using System.Collections.Generic;
using GameOptionsUtility;
using HarmonyLib;
using SpaceCraft;
using UnityEngine;

namespace PlanetFaster.Patches;

/// <summary>
/// The game remembers the detail distance of the quality level it was loaded with, and after changing the quality it slides
/// back to that. So a world loaded on Low and switched to Maximum kept Low's distances, where small objects vanish close by.
/// This uses the value that belongs to the current quality level, times the DetailDistance setting.
/// </summary>
[HarmonyPatch]
internal static class DetailPatches
{
    static readonly Dictionary<int, float> _original = new Dictionary<int, float>();
    static MeshOccluderHandler _handler;
    static (bool fix, float distance) _applied = (false, 1f);

    /// <summary>Detail distance of the current quality level as the game shipped it. Must be asked before anything changes it.</summary>
    static float Original()
    {
        int level = QualitySettings.GetQualityLevel();
        if (!_original.TryGetValue(level, out float bias)) _original[level] = bias = QualitySettings.lodBias;
        return bias;
    }

    static bool Active => Settings.QualityChange || Settings.DetailDistance != 1f;
    static float Wanted => Original() * Mathf.Clamp(Settings.DetailDistance, 0.25f, 5f);

    static void Apply()
    {
        float original = Original(); // always, so that the first value seen of every level is known
        bool wasActive = _applied.fix || _applied.distance != 1f;
        _applied = (Settings.QualityChange, Settings.DetailDistance);
        if (!Active && !wasActive) return;
        float bias = Active ? Wanted : original;
        if (_handler != null) _handler._initialLODBias = _handler._targetLODBias = bias;
        QualitySettings.lodBias = bias;
    }

    /// <summary>Every frame: follows changes of the settings.</summary>
    public static void Update()
    {
        if (_applied.fix != Settings.QualityChange || _applied.distance != Settings.DetailDistance) Apply();
    }

    [HarmonyPostfix, HarmonyPatch(typeof(GraphicOption), nameof(GraphicOption.Apply))]
    static void QualityChanged() => Apply();

    [HarmonyPostfix, HarmonyPatch(typeof(MeshOccluderHandler), nameof(MeshOccluderHandler.Start))]
    static void WorldLoaded(MeshOccluderHandler __instance) { _handler = __instance; Apply(); }

    /// <summary>With the game's adaptive detail option on, vanilla picks a distance from the number of objects in view.</summary>
    [HarmonyPostfix, HarmonyPatch(typeof(MeshOccluderHandler), nameof(MeshOccluderHandler.AllRenderersProcessed))]
    static void Adaptive(MeshOccluderHandler __instance)
    {
        if (Settings.DetailDistance == 1f || !GameOption.Get<GraphicOption>().adaptiveLODBias) return;
        __instance._targetLODBias *= Mathf.Clamp(Settings.DetailDistance, 0.25f, 5f);
    }
}
