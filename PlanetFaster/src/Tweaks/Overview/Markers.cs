using System.Collections.Generic;
using System.Linq;
using SpaceCraft;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlanetFaster.Tweaks.Overview;

/// <summary>Icons on screen that point to places in the world, through walls, with the distance.</summary>
internal static class Markers
{
    const int Most = 40;

    sealed class Marker { public RectTransform Box; public Image Icon; public TextMeshProUGUI Text; public Vector3 Place; public string Label; }

    static readonly List<Marker> _markers = new List<Marker>();
    static GameObject _canvas;
    static int _used, _planet;
    static float _nextText;

    public static bool Any => _used > 0;

    /// <summary>Marks the nearest places. They stay until cleared.</summary>
    public static int Show(Sprite icon, IEnumerable<(Vector3 place, string label)> places)
    {
        Clear();
        var player = Managers.GetManager<PlayersManager>()?.GetActivePlayerController();
        if (player == null) return 0;
        var here = player.transform.position;
        _planet = Stock.CurrentPlanet;
        if (_canvas == null) { _canvas = Ui.Canvas("markers", 5, false); _markers.Clear(); }
        foreach (var (place, label) in places.OrderBy(p => (p.place - here).sqrMagnitude).Take(Most))
        {
            if (_used == _markers.Count) _markers.Add(Create());
            var m = _markers[_used++];
            m.Place = place + Vector3.up;
            m.Label = label;
            m.Icon.sprite = icon;
            m.Icon.enabled = icon != null;
        }
        _canvas.SetActive(true);
        _nextText = 0f;
        return _used;
    }

    public static void Clear()
    {
        _used = 0;
        if (_canvas == null) return;
        foreach (var m in _markers) m.Box.gameObject.SetActive(false);
        _canvas.SetActive(false);
    }

    /// <summary>Every frame, after the camera moved.</summary>
    public static void LateUpdate()
    {
        if (_used == 0) return;
        var camera = Camera.main;
        if (_planet != Stock.CurrentPlanet) { Clear(); return; }
        if (camera == null) return;
        bool texts = Time.unscaledTime >= _nextText;
        if (texts) _nextText = Time.unscaledTime + 0.25f;
        var eye = camera.transform.position;
        for (int i = 0; i < _used; i++)
        {
            var m = _markers[i];
            var p = camera.WorldToViewportPoint(m.Place);
            bool visible = p.z > 0f && p.x > 0f && p.x < 1f && p.y > 0f && p.y < 1f;
            if (m.Box.gameObject.activeSelf != visible) m.Box.gameObject.SetActive(visible);
            if (!visible) continue;
            m.Box.anchorMin = m.Box.anchorMax = new Vector2(p.x, p.y);
            if (texts || m.Text.text == "") m.Text.text = $"{m.Label}\n{Vector3.Distance(eye, m.Place):F0} m";
        }
    }

    static Marker Create()
    {
        var box = Ui.Box(_canvas.transform, "Marker");
        box.sizeDelta = new Vector2(120f, 80f);
        var icon = Ui.Box(box, "Icon", Color.white);
        icon.anchorMin = icon.anchorMax = icon.pivot = new Vector2(0.5f, 1f);
        icon.sizeDelta = new Vector2(36f, 36f);
        var m = new Marker { Box = box, Icon = icon.GetComponent<Image>(), Text = Ui.Text(box, "", 16, TextAlignmentOptions.Top) };
        m.Icon.raycastTarget = false;
        m.Icon.preserveAspect = true;
        m.Text.rectTransform.Fill(0, 38, 0, 0);
        m.Text.overflowMode = TextOverflowModes.Overflow;
        m.Text.outlineWidth = 0.25f;
        m.Text.outlineColor = Color.black;
        return m;
    }
}
