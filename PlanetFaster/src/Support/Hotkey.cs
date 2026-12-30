using System;
using SpaceCraft;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace PlanetFaster;

/// <summary>A key or mouse button from the config file, written the way the game's own bindings are: "&lt;Keyboard&gt;/f6".</summary>
internal sealed class Hotkey
{
    readonly Func<string> _path;
    string _bound;
    InputAction _action;

    public Hotkey(Func<string> path) { _path = path; }

    InputAction Action()
    {
        string path = _path();
        if (path == _bound) return _action;
        _bound = path;
        _action?.Dispose();
        _action = null;
        if (string.IsNullOrWhiteSpace(path)) return null;
        try
        {
            _action = new InputAction("planetfaster", InputActionType.Button, path);
            _action.Enable();
            if (_action.controls.Count == 0) Settings.Log?.LogWarning($"No key or button matches '{path}'.");
        }
        catch (Exception e) { _action = null; Settings.Log?.LogWarning($"'{path}' is not a key or button: {e.Message}"); }
        return _action;
    }

    public bool Pressed() => Action()?.WasPressedThisFrame() == true;

    /// <summary>Held down right now. Already true while the game's own actions for the same button are being called.</summary>
    public bool Down()
    {
        var action = Action();
        if (action == null) return false;
        foreach (var c in action.controls)
            if (c is ButtonControl b && b.isPressed) return true;
        return false;
    }

    /// <summary>The local player if they are walking around freely: no window open, not typing, not in a cutscene.</summary>
    public static PlayerMainController FreePlayer()
    {
        var player = Managers.GetManager<PlayersManager>()?.GetActivePlayerController();
        if (player == null || !player.GetPlayerCanAct().GetCanMove()) return null;
        var windows = Managers.GetManager<WindowsHandler>();
        return windows == null || windows.GetHasUiOpen() ? null : player;
    }
}
