using System;
using System.Collections.Generic;
using SpaceCraft;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlanetFaster;

/// <summary>Builds the mod's own screens from Unity UI, with the game's font. Everything works through the game's own mouse handling.</summary>
internal static class Ui
{
    public static readonly Color Panel = new Color(0.05f, 0.08f, 0.11f, 0.95f), Button = new Color(0.16f, 0.24f, 0.31f, 1f), Chosen = new Color(0.16f, 0.45f, 0.6f, 1f),
        Row = new Color(1f, 1f, 1f, 0.04f), Red = new Color(1f, 0.42f, 0.36f), Grey = new Color(0.7f, 0.75f, 0.8f);

    static TMP_FontAsset Font()
    {
        var hud = Managers.GetManager<BaseHudHandler>();
        return hud != null && hud.hoverText != null ? hud.hoverText.font : TMP_Settings.defaultFontAsset;
    }

    public static GameObject Canvas(string name, int order, bool clickable)
    {
        var go = new GameObject("PlanetFaster " + name, typeof(RectTransform));
        UnityEngine.Object.DontDestroyOnLoad(go);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        if (clickable) go.AddComponent<GraphicRaycaster>();
        return go;
    }

    public static RectTransform Box(Transform parent, string name, Color? color = null)
    {
        var go = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
        go.transform.SetParent(parent, false);
        if (color != null) go.AddComponent<Image>().color = color.Value;
        return (RectTransform)go.transform;
    }

    /// <summary>Places a box by its distance from the parent's edges.</summary>
    public static RectTransform Fill(this RectTransform t, float left, float top, float right, float bottom)
    {
        t.anchorMin = Vector2.zero; t.anchorMax = Vector2.one;
        t.offsetMin = new Vector2(left, bottom); t.offsetMax = new Vector2(-right, -top);
        return t;
    }

    /// <summary>Places a box of a fixed height below the parent's top edge.</summary>
    public static RectTransform Top(this RectTransform t, float left, float top, float width, float height)
    {
        t.anchorMin = t.anchorMax = t.pivot = new Vector2(0f, 1f);
        t.anchoredPosition = new Vector2(left, -top);
        t.sizeDelta = new Vector2(width, height);
        return t;
    }

    public static TextMeshProUGUI Text(Transform parent, string text, float size, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
    {
        var t = Box(parent, "Text").gameObject.AddComponent<TextMeshProUGUI>();
        t.font = Font();
        t.fontSize = size;
        t.alignment = align;
        t.color = Color.white;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Ellipsis;
        t.text = text;
        t.rectTransform.Fill(0, 0, 0, 0);
        return t;
    }

    public static Image ButtonBox(Transform parent, string text, Action clicked)
    {
        var box = Box(parent, "Button", Button);
        var button = box.gameObject.AddComponent<Button>();
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(() => clicked());
        Text(box, text, 22, TextAlignmentOptions.Center);
        return box.GetComponent<Image>();
    }

    public static TMP_InputField Input(Transform parent, string hint, Action<string> changed)
    {
        var box = Box(parent, "Input", new Color(0f, 0f, 0f, 0.5f));
        box.gameObject.SetActive(false); // the field looks for its text when it wakes up
        var area = Box(box, "Area").Fill(12, 4, 12, 4);
        area.gameObject.AddComponent<RectMask2D>();
        var field = box.gameObject.AddComponent<TMP_InputField>();
        var placeholder = Text(area, hint, 22);
        placeholder.color = Grey;
        field.textViewport = area;
        field.textComponent = Text(area, "", 22);
        field.placeholder = placeholder;
        field.fontAsset = field.textComponent.font;
        field.pointSize = 22;
        field.richText = false;
        field.onValueChanged.AddListener(s => changed(s));
        box.gameObject.SetActive(true);
        return field;
    }

    /// <summary>A small text in the lower right corner of an icon.</summary>
    public static TextMeshProUGUI Badge(GameObject icon, float size)
    {
        var t = Text(icon.transform, "", size, TextAlignmentOptions.BottomRight);
        t.rectTransform.Fill(0, 0, 3, 1);
        t.overflowMode = TextOverflowModes.Overflow;
        t.fontStyle = FontStyles.Bold;
        t.outlineWidth = 0.25f;
        t.outlineColor = Color.black;
        return t;
    }

    // ---- short messages, also shown while a window is open

    static TextMeshProUGUI _message;
    static float _until;

    public static void Say(string text, float seconds = 2.5f)
    {
        if (_message == null)
        {
            var box = Box(Canvas("message", 600, false).transform, "Box", Panel);
            box.anchorMin = box.anchorMax = new Vector2(0.5f, 0.2f);
            _message = Text(box, "", 24, TextAlignmentOptions.Center);
        }
        _message.text = text;
        var parent = (RectTransform)_message.transform.parent;
        parent.sizeDelta = new Vector2(_message.GetPreferredValues(text).x + 50f, 48f);
        parent.gameObject.SetActive(true);
        _until = Time.unscaledTime + seconds;
    }

    public static void Update()
    {
        if (_message != null && _until > 0f && Time.unscaledTime > _until) { _until = 0f; _message.transform.parent.gameObject.SetActive(false); }
    }
}

/// <summary>A scrolling list of rows: an icon and columns of text. Rows are reused, so refreshing it is cheap.</summary>
internal sealed class UiList
{
    const float RowHeight = 40f;

    public struct Line { public Sprite Icon; public string[] Columns; public Color Color; public Action Clicked; }

    sealed class Shown { public GameObject Root; public Image Icon, Back; public TextMeshProUGUI[] Columns; public Action Clicked; }

    readonly RectTransform _content;
    readonly ScrollRect _scroll;
    readonly float[] _widths;
    readonly List<Shown> _rows = new List<Shown>();

    /// <summary>Widths are shares of the row.</summary>
    public UiList(RectTransform area, params float[] widths)
    {
        _widths = widths;
        area.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f); // takes the mouse wheel
        area.gameObject.AddComponent<RectMask2D>();
        _content = Ui.Box(area, "Content");
        _content.anchorMin = new Vector2(0f, 1f); _content.anchorMax = Vector2.one; _content.pivot = new Vector2(0.5f, 1f);
        _content.sizeDelta = Vector2.zero;
        _scroll = area.gameObject.AddComponent<ScrollRect>();
        _scroll.viewport = area;
        _scroll.content = _content;
        _scroll.horizontal = false;
        _scroll.movementType = ScrollRect.MovementType.Clamped;
        _scroll.scrollSensitivity = RowHeight;
    }

    public void ToTop() => _scroll.verticalNormalizedPosition = 1f;

    public void Show(List<Line> lines)
    {
        while (_rows.Count < lines.Count) _rows.Add(Create(_rows.Count));
        for (int i = 0; i < _rows.Count; i++)
        {
            var row = _rows[i];
            bool used = i < lines.Count;
            if (row.Root.activeSelf != used) row.Root.SetActive(used);
            if (!used) { row.Clicked = null; continue; }
            var line = lines[i];
            row.Icon.sprite = line.Icon;
            row.Icon.enabled = line.Icon != null;
            row.Clicked = line.Clicked;
            row.Back.color = line.Clicked != null ? Ui.Button : Ui.Row;
            for (int c = 0; c < row.Columns.Length; c++)
            {
                row.Columns[c].text = c < line.Columns.Length ? line.Columns[c] : "";
                row.Columns[c].color = line.Color;
            }
        }
        _content.sizeDelta = new Vector2(0f, lines.Count * RowHeight);
    }

    Shown Create(int index)
    {
        var box = Ui.Box(_content, "Row", Ui.Row);
        box.anchorMin = new Vector2(0f, 1f); box.anchorMax = Vector2.one; box.pivot = new Vector2(0.5f, 1f);
        box.anchoredPosition = new Vector2(0f, -index * RowHeight);
        box.sizeDelta = new Vector2(0f, RowHeight - 3f);
        var row = new Shown { Root = box.gameObject, Back = box.GetComponent<Image>(), Columns = new TextMeshProUGUI[_widths.Length] };
        var button = box.gameObject.AddComponent<Button>();
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(() => row.Clicked?.Invoke());
        row.Icon = Ui.Box(box, "Icon", Color.white).Top(6, 2, 33, 33).GetComponent<Image>();
        row.Icon.raycastTarget = false;
        row.Icon.preserveAspect = true;
        float total = 0f, at = 0f;
        foreach (float w in _widths) total += w;
        for (int c = 0; c < _widths.Length; c++)
        {
            var t = row.Columns[c] = Ui.Text(box, "", 20);
            t.richText = false;
            t.rectTransform.anchorMin = new Vector2(at / total, 0f);
            at += _widths[c];
            t.rectTransform.anchorMax = new Vector2(at / total, 1f);
            t.rectTransform.offsetMin = new Vector2(c == 0 ? 48f : 6f, 0f);
            t.rectTransform.offsetMax = new Vector2(-6f, 0f);
        }
        return row;
    }
}
