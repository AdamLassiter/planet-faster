using System.Collections.Generic;
using SpaceCraft;
using UnityEngine;

namespace LockedMoon;

/// <summary>Shows the terraformation index at which something goes away, when a player aims at it. The game does the same for its own ice.</summary>
class LevelSign : ActionDisplayTextAndValue
{
    /// <summary>The game's own texts, so they are there in every language.</summary>
    public const string Disappears = "INFOS_ObjectDisappearsAt", Melts = "INFOS_IceMeltsAt", Unlocks = "INFOS_UnlocksAt";

    static readonly Dictionary<double, TerraformStage> Levels = new Dictionary<double, TerraformStage>();

    /// <summary>Everything solid in it gets the sign.</summary>
    public static void AddTo(Transform thing, string text, double level)
    {
        // Aiming ignores what is on the ground's layer, which all of this is, but it follows a proxy to something that isn't.
        var holder = new GameObject("Level sign");
        holder.transform.SetParent(thing, false);
        var sign = holder.AddComponent<LevelSign>();
        sign.localizedStringId = text;
        sign.terraStage = At(level);
        foreach (var part in thing.GetComponentsInChildren<Collider>(true)) part.gameObject.AddComponent<AimProxy>()._aim = holder;
    }

    static TerraformStage At(double level)
    {
        if (Levels.TryGetValue(level, out var stage) && stage != null) return stage;
        stage = ScriptableObject.CreateInstance<TerraformStage>();
        stage.name = stage.id = "LockedMoonLevel";
        stage.hideFlags = HideFlags.HideAndDontSave;
        stage.unitType = DataConfig.WorldUnitType.Terraformation;
        stage.startValue = level;
        return Levels[level] = stage;
    }

    /// <summary>Not while it is already on its way out.</summary>
    public override void OnHover() { if (Sleeper.Index < terraStage.GetStageStartValue()) base.OnHover(); }
}
