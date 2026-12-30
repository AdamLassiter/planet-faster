using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PlanetFaster.Tweaks;

/// <summary>Longer shadows and sharper textures than the highest quality level offers. Only for this player, and undone when switched off.</summary>
internal static class BetterGraphics
{
    sealed class Level { public float TextureBudget; public AnisotropicFiltering Filtering; }

    static readonly Dictionary<UniversalRenderPipelineAsset, float> _shadows = new Dictionary<UniversalRenderPipelineAsset, float>();
    static readonly Dictionary<int, Level> _levels = new Dictionary<int, Level>();
    static (int level, float shadows, bool textures) _applied = (-1, 1f, false);

    /// <summary>Every frame: follows changes of the settings and the game's quality option.</summary>
    public static void Update()
    {
        var now = (QualitySettings.GetQualityLevel(), Settings.ShadowDistance, Settings.SharperTextures);
        if (now.Equals(_applied)) return;
        _applied = now;

        if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset asset)
        {
            if (!_shadows.TryGetValue(asset, out float original)) _shadows[asset] = original = asset.shadowDistance;
            float wanted = original * Mathf.Clamp(Settings.ShadowDistance, 0.25f, 4f);
            if (asset.shadowDistance != wanted) asset.shadowDistance = wanted;
        }

        if (!_levels.TryGetValue(now.Item1, out var level))
            _levels[now.Item1] = level = new Level { TextureBudget = QualitySettings.streamingMipmapsMemoryBudget, Filtering = QualitySettings.anisotropicFiltering };
        if (Settings.SharperTextures)
        {
            // A quarter of the graphics card's memory, in megabytes. The game always uses 512.
            QualitySettings.streamingMipmapsMemoryBudget = Mathf.Max(level.TextureBudget, Mathf.Clamp(SystemInfo.graphicsMemorySize / 4, 512, 4096));
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            Texture.SetGlobalAnisotropicFilteringLimits(16, 16);
        }
        else if (QualitySettings.streamingMipmapsMemoryBudget != level.TextureBudget || QualitySettings.anisotropicFiltering != level.Filtering)
        {
            QualitySettings.streamingMipmapsMemoryBudget = level.TextureBudget;
            QualitySettings.anisotropicFiltering = level.Filtering;
            Texture.SetGlobalAnisotropicFilteringLimits(-1, -1);
        }
    }
}
