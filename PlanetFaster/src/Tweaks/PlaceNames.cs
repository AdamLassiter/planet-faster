using System.Collections.Generic;
using System.Reflection;
using SpaceCraft;
using UnityEngine;

namespace PlanetFaster.Tweaks;

/// <summary>Shows the name of a place the first time you come there after loading a world. Only on your own screen; nothing is saved or sent.</summary>
internal static class PlaceNames
{
    const float Every = 0.5f, Shown = 5f;

    static readonly HashSet<string> _seen = new HashSet<string>();
    static PlanetLoader _world;
    static string _planet, _last;
    static PlaceMap _map;
    static float _next;

    public static void Update()
    {
        float now = Time.unscaledTime;
        if (now < _next) return;
        _next = now + Every;
        var loader = Managers.GetManager<PlanetLoader>();
        var player = Managers.GetManager<PlayersManager>()?.GetActivePlayerController();
        var data = loader == null || player == null ? null : loader.GetCurrentPlanetData();
        if (data == null) { _last = null; return; }
        if (loader != _world) { _world = loader; _seen.Clear(); _planet = null; }
        if (data.GetPlanetId() != _planet)
        {
            _planet = data.GetPlanetId();
            _last = null;
            _map = PlaceMap.Read(Assembly.GetExecutingAssembly().GetManifestResourceStream("Places.bin"), _planet);
        }
        if (_map == null) return;
        var at = player.transform.position;
        string name = _map.At(at.x, at.y, at.z), before = _last;
        _last = name;
        // Twice in a row, so that brushing past a corner doesn't count.
        if (name == null || name != before || _seen.Contains(_planet + name)) return;
        var hud = Managers.GetManager<BaseHudHandler>();
        if (hud == null || hud._menuOpen) return;
        _seen.Add(_planet + name);
        hud.DisplayCursorText(name, Shown);
    }
}
