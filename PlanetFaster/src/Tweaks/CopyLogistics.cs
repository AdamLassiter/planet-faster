using SpaceCraft;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace PlanetFaster.Tweaks;

/// <summary>Ctrl+C and Ctrl+V in a container's window copy its demand, supply and priority to another container.</summary>
internal static class CopyLogistics
{
    static LogisticCopy _copied;

    public static void Update()
    {
        var keys = Keyboard.current;
        if (keys == null || !keys.ctrlKey.isPressed) return;
        bool copy = keys.cKey.wasPressedThisFrame, paste = keys.vKey.wasPressedThisFrame;
        if (copy == paste) return;
        var windows = Managers.GetManager<WindowsHandler>();
        if (windows == null || !windows.GetHasUiOpen()) return;
        var focus = EventSystem.current == null ? null : EventSystem.current.currentSelectedGameObject;
        if (focus != null && focus.TryGetComponent<TMPro.TMP_InputField>(out var field) && field.isFocused) return;
        var inventory = Opened();
        if (inventory == null) return;
        if (copy)
            LogisticCopy.Read(inventory, c =>
            {
                _copied = c;
                Ui.Say($"Copied logistics: {Describe(c)}");
            });
        else if (_copied == null) Ui.Say("No logistics settings copied yet");
        else
        {
            var c = _copied;
            c.Write(inventory, refused => Ui.Say($"Pasted logistics: {Describe(c)}" + (refused > 0 ? $" ({refused} not allowed in this container)" : "")));
        }
    }

    static string Describe(LogisticCopy c) => $"{c.Demand.Count} demanded, {c.Supply.Count} supplied, priority {c.Priority}";

    /// <summary>The container whose logistics button is on screen. If there are several, the one whose logistics are open.</summary>
    static Inventory Opened()
    {
        Inventory found = null;
        foreach (var d in Object.FindObjectsByType<InventoryDisplayer>(FindObjectsSortMode.None))
        {
            if (d.logisticSelector == null || d.iconLogistics == null || !d.iconLogistics.activeInHierarchy || d._inventory == null) continue;
            if (d.logisticSelector.windowLogistic.activeSelf) return d._inventory;
            found = d._inventory;
        }
        return found;
    }
}
