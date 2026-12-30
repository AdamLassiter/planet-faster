using System;
using System.Collections.Generic;
using System.Linq;
using SpaceCraft;
using TMPro;
using UnityEngine;

namespace PlanetFaster.Tweaks.Overview;

/// <summary>Search for an item: how many there are on each planet, and markers on every container here that holds some.</summary>
internal sealed class FindPage : Page
{
    UiList _list;
    TMP_InputField _input;
    string _query = "";

    public FindPage() { Feature = "FindItem"; Title = "Find an item"; }

    public override void Build(RectTransform area)
    {
        _input = Ui.Input(area, "Name of an item", s => { _query = s; Refresh(); });
        ((RectTransform)_input.transform).Top(0, 0, 700, 44);
        Ui.Text(Ui.Box(area, "Hint").Top(720, 0, 540, 44), "Click an item to mark where it is on this planet", 18).color = Ui.Grey;
        _list = new UiList(Ui.Box(area, "List").Fill(0, 54, 0, 0), 4f, 1.4f, 8f);
    }

    public override void Opened()
    {
        Refresh();
        _input.Select();
        _input.ActivateInputField();
    }

    void Refresh()
    {
        var stock = Stock.Get(5f);
        int here = Stock.CurrentPlanet;
        var found = new List<(Group group, string name, int total)>();
        foreach (var group in stock.Items.Keys)
        {
            string name = Readable.GetGroupName(group);
            if (Matches(name, _query)) found.Add((group, name, stock.Total(group)));
        }
        var lines = new List<UiList.Line>();
        foreach (var f in found.OrderByDescending(f => f.name.StartsWith(_query.Trim(), StringComparison.CurrentCultureIgnoreCase)).ThenBy(f => f.name, StringComparer.CurrentCultureIgnoreCase).Take(150))
        {
            var planets = stock.Items[f.group];
            var group = f.group;
            lines.Add(new UiList.Line
            {
                Icon = f.group.GetImage(), Color = Color.white,
                Columns = new[] { f.name, f.total.ToString("N0"), string.Join("   ", planets.OrderByDescending(p => p.Key == here).ThenByDescending(p => p.Value).Select(p => $"{Stock.PlanetName(p.Key)} {p.Value:N0}")) },
                Clicked = planets.ContainsKey(here) ? () => Mark(group) : (Action)null,
            });
        }
        if (lines.Count == 0) lines.Add(new UiList.Line { Color = Color.white, Columns = new[] { "Nothing found", "", "" } });
        _list.Show(lines);
        _list.ToTop();
    }

    /// <summary>Every word typed must be in the name.</summary>
    internal static bool Matches(string name, string query)
    {
        foreach (var word in query.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            if (name.IndexOf(word, StringComparison.CurrentCultureIgnoreCase) < 0) return false;
        return true;
    }

    static void Mark(Group group)
    {
        var places = Stock.Get(5f).Places(group, Stock.CurrentPlanet);
        int n = Markers.Show(group.GetImage(), places.Select(p => (p.place.GetPosition(), p.count.ToString("N0"))));
        OverviewWindow.Close();
        string all = $"{places.Sum(p => p.count):N0} {Readable.GetGroupName(group)} in {places.Count} places";
        Ui.Say(n < places.Count ? $"{all}, marked the nearest {n}" : all, 4f);
    }
}
