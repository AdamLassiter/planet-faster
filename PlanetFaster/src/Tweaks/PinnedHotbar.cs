using System.Collections.Generic;
using HarmonyLib;
using SpaceCraft;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace PlanetFaster.Tweaks;

/// <summary>
/// Pinned buildings get the number keys 1 to 9 in the order they are listed, and pressing one starts placing that building.
/// Pinned items are skipped. A number in use here no longer plays its emote.
/// </summary>
[HarmonyPatch]
internal static class PinnedHotbar
{
    static readonly List<Group> _buildings = new List<Group>();
    static CanvasPinedRecipes _pins;

    public static void Update()
    {
        if (_buildings.Count == 0 || _pins == null || Keyboard.current == null) return;
        for (int i = 0; i < _buildings.Count; i++)
        {
            if (!Keyboard.current[Key.Digit1 + i].wasPressedThisFrame) continue;
            var player = Hotkey.FreePlayer();
            if (player == null) return;
            PickBuilding.Forget();
            BuildStarter.Start(player, _buildings[i]);
            return;
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(CanvasPinedRecipes), nameof(CanvasPinedRecipes.AddPinedRecipe))]
    [HarmonyPatch(typeof(CanvasPinedRecipes), nameof(CanvasPinedRecipes.RemovePinnedRecipeAtIndex))]
    static void PinsChanged(CanvasPinedRecipes __instance)
    {
        _pins = __instance;
        _buildings.Clear();
        for (int i = 0; i < __instance._groupsAdded.Count; i++)
        {
            string number = "";
            if (__instance._groupsAdded[i] is GroupConstructible && _buildings.Count < 9)
            {
                _buildings.Add(__instance._groupsAdded[i]);
                number = _buildings.Count.ToString();
            }
            Label(__instance._informationDisplayers[i], number);
        }
    }

    static void Label(InformationDisplayer pin, string number)
    {
        var icon = pin.imageContainer.transform;
        var known = icon.Find("Number");
        var text = known != null ? known.GetComponent<TextMeshProUGUI>() : null;
        if (text == null)
        {
            if (number == "") return;
            text = Ui.Badge(icon.gameObject, 20);
            text.name = "Number";
        }
        text.text = number;
    }

    [HarmonyPrefix, HarmonyPatch(typeof(PlayerThirdPersonView), nameof(PlayerThirdPersonView.ShortcutAnimation))]
    static bool Emote(InputAction.CallbackContext context)
    {
        if (_pins == null || !(context.control is KeyControl key)) return true;
        int number = key.keyCode - Key.Digit1;
        return number < 0 || number >= _buildings.Count;
    }
}
