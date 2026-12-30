using System.Collections.Generic;
using System.Linq;
using SpaceCraft;

namespace PlanetFaster;

/// <summary>Starts placing a building by the rules of the construction menu.</summary>
internal static class BuildStarter
{
    static Group _next;

    public static void Start(PlayerMainController player, Group group)
    {
        if (!Allowed(player, group)) return;
        var builder = player.GetPlayerBuilder();
        if (builder.GetIsGhostExisting())
        {
            builder.InputOnCancelAction(); // the old one is only gone in the next frame
            _next = group;
        }
        else Place(player, group);
    }

    /// <summary>Every frame.</summary>
    public static void Update()
    {
        if (_next == null) return;
        var group = _next;
        _next = null;
        var player = Hotkey.FreePlayer();
        if (player != null) Place(player, group);
    }

    static void Place(PlayerMainController player, Group group)
    {
        if (player.GetPlayerBuilder().SetNewGhost(group))
        {
            var tool = player.GetMultitool(); // as OnOpenConstructionDispatcher does
            tool.SetState(DataConfig.MultiToolState.Null);
            tool.SetState(DataConfig.MultiToolState.Build);
            return;
        }
        var recipe = group.GetRecipe().GetIngredientsGroupInRecipe();
        var has = player.GetPlayerBackpack().GetInventory().ItemsContainsStatus(recipe);
        var missing = recipe.Where((_, i) => i < has.Count && !has[i]).GroupBy(g => g).Select(g => $"{g.Count()}× {Readable.GetGroupName(g.Key)}");
        Ui.Say($"{Readable.GetGroupName(group)}: missing {string.Join(", ", missing)}", 4f);
    }

    static bool Allowed(PlayerMainController player, Group group)
    {
        var settings = Managers.GetManager<GameSettingsHandler>().GetCurrentGameSettings();
        if (!player.GetMultitool().HasEnabledState(DataConfig.MultiToolState.Build) && !settings.GetFreeCraft())
        {
            Managers.GetManager<BaseHudHandler>().DisplayCursorText("UI_warn_no_constr_chip", 2f);
            return false;
        }
        var unlocking = group.GetUnlockingInfos();
        bool unlocked = (unlocking.GetIsUnlocked(checkIfAvailableOnCurrentPlanet: true) || settings.GetEverythingUnlocked() || group.GetIsGloballyUnlocked())
            && unlocking.GetIsAvailableOnCurrentPlanet();
        if (!unlocked) Ui.Say($"{Readable.GetGroupName(group)} can't be built here yet");
        return unlocked;
    }
}
