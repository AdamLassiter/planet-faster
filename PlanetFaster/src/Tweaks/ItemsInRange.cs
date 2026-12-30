using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using SpaceCraft;
using TMPro;
using UnityEngine;

namespace PlanetFaster.Tweaks;

/// <summary>
/// The auto-crafter window lists the items it can use with their amounts, instead of the containers they are in.
/// Ingredients of the chosen recipe come first, and are red when there are too few for one craft. Host only.
/// </summary>
[HarmonyPatch]
internal static class ItemsInRange
{
    static readonly Dictionary<Group, int> _counts = new Dictionary<Group, int>();
    static readonly List<Group> _shown = new List<Group>();
    static readonly List<TextMeshProUGUI> _labels = new List<TextMeshProUGUI>();

    [HarmonyPrefix, HarmonyPatch(typeof(UiWindowGroupSelector), nameof(UiWindowGroupSelector.UpdateListInRange))]
    static bool List(UiWindowGroupSelector __instance)
    {
        var crafter = __instance._autoCrafter;
        if (crafter == null || InventoriesHandler.Instance == null || !InventoriesHandler.Instance.IsServer) return true;
        CrafterStock.Count(crafter, _counts);
        var linked = crafter._worldObjectAssociated.GetWorldObject()?.GetLinkedGroups();
        var needs = CrafterStock.Needs(linked != null && linked.Count > 0 ? linked[0] : null);
        var order = Order(_counts, needs, Readable.GetGroupName);

        var list = __instance.groupListContainersInRange;
        if (__instance._lastContainersCount == -1 || !order.SequenceEqual(_shown) || _labels.Any(l => l == null))
        {
            __instance._lastContainersCount = 0; // the game sets -1 when the window opens
            _shown.Clear(); _labels.Clear();
            list.ClearGrid();
            foreach (var group in order)
            {
                var icon = list.AddGroup(group, new GroupInfosDisplayerBlocksSwitches { showName = true });
                _shown.Add(group);
                _labels.Add(Ui.Badge(icon, 18));
            }
        }
        for (int i = 0; i < _shown.Count; i++)
        {
            _counts.TryGetValue(_shown[i], out int count);
            bool missing = needs.TryGetValue(_shown[i], out int need) && count < need;
            string text = missing ? $"{count}/{need}" : Short(count);
            if (_labels[i].text != text) _labels[i].text = text;
            _labels[i].color = missing ? Ui.Red : Color.white;
        }
        return false;
    }

    /// <summary>Ingredients in recipe order, also those that are not there, then everything else by name.</summary>
    internal static List<Group> Order(Dictionary<Group, int> counts, Dictionary<Group, int> needs, System.Func<Group, string> name)
    {
        var order = needs.Keys.ToList();
        order.AddRange(counts.Keys.Where(g => !needs.ContainsKey(g)).OrderBy(name, System.StringComparer.CurrentCultureIgnoreCase));
        return order;
    }

    internal static string Short(int n) => n < 10000 ? n.ToString() : (n / 1000) + "k";
}
