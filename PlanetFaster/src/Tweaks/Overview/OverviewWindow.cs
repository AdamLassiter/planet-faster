using System;
using System.Collections.Generic;
using System.Linq;
using SpaceCraft;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PlanetFaster.Tweaks.Overview;

/// <summary>One page of the overview window.</summary>
internal abstract class Page
{
    public string Feature, Title;
    public abstract void Build(RectTransform area);
    /// <summary>The page is opened, or was open when the window opens.</summary>
    public abstract void Opened();
    /// <summary>Every frame while it is on screen.</summary>
    public virtual void Update() { }
}

/// <summary>The window behind the overview key. It has a page for each of the tweaks BottleneckFinder, FindItem and ProductionRates that is on.</summary>
internal static class OverviewWindow
{
    static readonly Page[] _all = { new BottleneckPage(), new FindPage(), new RatesPage() };
    static readonly Hotkey _key = new Hotkey(() => Settings.OverviewKey);

    static List<(Page page, GameObject area, Image tab)> _pages;
    static GameObject _window;
    static int _current, _frame = -1;
    static PlayerCanAct _blocked;
    static readonly List<InputAction> _switchedOff = new List<InputAction>();
    static bool _giveBack;

    static bool Open => _window != null && _window.activeSelf;

    /// <summary>Shared by the three tweaks, so it may be called several times per frame.</summary>
    public static void Update()
    {
        if (_frame == Time.frameCount) return;
        _frame = Time.frameCount;
        if (_giveBack) GiveBackKeys(); // a frame late, so that the key which closed the window does nothing else
        if (!Open)
        {
            if (_key.Pressed() && Hotkey.FreePlayer() is PlayerMainController player) Show(player);
            return;
        }
        var windows = Managers.GetManager<WindowsHandler>();
        bool escape = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        if (escape || _key.Pressed() || _blocked == null || !Stock.Host || windows == null || windows.GetHasUiOpen()) { Close(); return; }
        _pages[_current].page.Update();
    }

    public static void LateUpdate() => Markers.LateUpdate();

    static void Show(PlayerMainController player)
    {
        if (!Stock.Host) { Ui.Say("Only the host can use this: other players' games don't know what machines and containers hold"); return; }
        if (_window == null) Build();
        _window.SetActive(true);
        Stock.Forget();

        // The game's own switch for a free mouse and no walking. Its keys are off too, as typing would trigger them.
        _blocked = player.GetPlayerCanAct();
        _blocked._devBlockView = true;
        if (_switchedOff.Count == 0)
            foreach (var action in player.GetPlayerInputDispatcher().inputMap.actionMaps[0].actions)
                if (action.enabled) { action.Disable(); _switchedOff.Add(action); }
        _giveBack = false;
        Open_(_current);
    }

    public static void Close()
    {
        if (_window != null) _window.SetActive(false);
        if (_blocked != null) _blocked._devBlockView = false;
        _blocked = null;
        _giveBack = true;
    }

    static void GiveBackKeys()
    {
        _giveBack = false;
        foreach (var action in _switchedOff) action.Enable();
        _switchedOff.Clear();
    }

    static void Build()
    {
        _window = Ui.Canvas("overview", 500, true);
        var panel = Ui.Box(_window.transform, "Panel", Ui.Panel);
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
        panel.sizeDelta = new Vector2(1300f, 860f);
        _pages = new List<(Page, GameObject, Image)>();
        foreach (var page in _all.Where(p => Features.All.Any(f => f.Name == p.Feature && f.Applied)))
        {
            int index = _pages.Count;
            var tab = Ui.ButtonBox(panel, page.Title, () => Open_(index));
            ((RectTransform)tab.transform).Top(20 + index * 250, 20, 240, 46);
            var area = Ui.Box(panel, page.Title).Fill(20, 80, 20, 20);
            page.Build(area);
            _pages.Add((page, area.gameObject, tab));
        }
        var clear = (RectTransform)Ui.ButtonBox(panel, "Clear markers", Markers.Clear).transform;
        clear.Top(860, 20, 200, 46);
        ((RectTransform)Ui.ButtonBox(panel, "Close", Close).transform).Top(1080, 20, 200, 46);
        _current = 0;
    }

    static void Open_(int index)
    {
        _current = index;
        for (int i = 0; i < _pages.Count; i++)
        {
            _pages[i].area.SetActive(i == index);
            _pages[i].tab.color = i == index ? Ui.Chosen : Ui.Button;
        }
        try { _pages[index].page.Opened(); }
        catch (Exception e) { Settings.Log?.LogError($"Overview: {e}"); }
    }
}
