using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using SpaceCraft;
using TMPro;
using UnityEngine;

namespace PlanetFaster.Tweaks.Overview;

/// <summary>Items made and used per minute on all planets together, and how long the stock lasts at that pace.</summary>
internal sealed class RatesPage : Page
{
    UiList _list;
    TextMeshProUGUI _status;
    float _next;

    public RatesPage() { Feature = "ProductionRates"; Title = "Production"; }

    public override void Build(RectTransform area)
    {
        _status = Ui.Text(Ui.Box(area, "Status").Top(0, 0, 1260, 36), "", 20);
        var header = new UiList(Ui.Box(area, "Header").Top(0, 40, 1260, 40), 4f, 2f, 2f, 2f, 4f);
        header.Show(new List<UiList.Line> { new UiList.Line { Color = Ui.Grey, Columns = new[] { "Item", "Made / min", "Used / min", "In stock", "" } } });
        _list = new UiList(Ui.Box(area, "List").Fill(0, 82, 0, 0), 4f, 2f, 2f, 2f, 4f);
    }

    public override void Opened() { _next = 0f; Update(); _list.ToTop(); }

    public override void Update()
    {
        if (Time.unscaledTime < _next) return;
        _next = Time.unscaledTime + 5f;
        float now = Time.time, minutes = ItemCounting.Rates.Minutes(now);
        _status.text = minutes < 0.5f ? "Still counting. Come back in a minute." : $"All planets together, over the last {(minutes >= 4.5f ? "5 minutes" : $"{minutes:F1} minutes")}";
        var stock = Stock.Get(4f);
        var lines = new List<UiList.Line>();
        var rates = ItemCounting.Rates.PerMinute(now).Select(r => (r.item, r.made, r.used, stock: stock.Total(r.item)))
            .Select(r => (r.item, r.made, r.used, r.stock, left: ItemRates<Group>.Left(r.stock, r.made, r.used)));
        foreach (var r in rates.OrderBy(r => r.left).ThenByDescending(r => r.made + r.used).Take(200))
        {
            bool soon = r.left < 60f;
            lines.Add(new UiList.Line
            {
                Icon = r.item.GetImage(), Color = soon ? Ui.Red : Color.white,
                Columns = new[] { Readable.GetGroupName(r.item), r.made.ToString("N1"), r.used.ToString("N1"), r.stock.ToString("N0"), Forecast(r.left) },
            });
        }
        _list.Show(lines);
    }

    internal static string Forecast(float minutes)
    {
        if (float.IsInfinity(minutes)) return "";
        if (minutes < 1f) return "runs out now";
        if (minutes < 90f) return $"runs out in {minutes:F0} min";
        return minutes < 6000f ? $"runs out in {minutes / 60f:F0} hours" : "";
    }
}

/// <summary>Counts every item the host creates and destroys. Moving items around does neither.</summary>
[HarmonyPatch]
internal static class ItemCounting
{
    public static readonly ItemRates<Group> Rates = new ItemRates<Group>();

    [HarmonyPostfix, HarmonyPatch(typeof(WorldObjectsHandler), nameof(WorldObjectsHandler.CreateNewWorldObject))]
    static void Made(WorldObjectsHandler __instance, Group group, int worldObjectId, bool save)
    {
        if (worldObjectId == 0 && save && group is GroupItem && __instance.IsServer) Rates.Add(group, true, Time.time);
    }

    [HarmonyPrefix, HarmonyPatch(typeof(WorldObjectsHandler), nameof(WorldObjectsHandler.DestroyWorldObject), typeof(WorldObject), typeof(bool))]
    static void Used(WorldObjectsHandler __instance, WorldObject worldObject)
    {
        if (worldObject != null && worldObject.GetGroup() is GroupItem && __instance.IsServer && __instance._allWorldObjects.ContainsKey(worldObject.GetId()))
            Rates.Add(worldObject.GetGroup(), false, Time.time);
    }

    /// <summary>A new world starts from zero.</summary>
    [HarmonyPostfix, HarmonyPatch(typeof(WorldObjectsHandler), nameof(WorldObjectsHandler.SetAllWorldObjects))]
    static void Loaded() => Rates.Clear();
}
