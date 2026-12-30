using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using SpaceCraft;
using UnityEngine;
using UnityEngine.UI;

namespace PlanetFaster.Tweaks;

/// <summary>
/// Shows the item a drone is carrying in front of it on the map. The icon is a child of the drone's own map marker (a small
/// canvas only the map camera sees), so it appears and disappears with it. Only the host knows what drones carry.
/// </summary>
[HarmonyPatch]
internal static class DroneCargoIcons
{
    const float Interval = 0.1f;

    sealed class Icon { public Image Image; public Group Group; public float Heading = float.NaN; public float Size; }

    static readonly ConditionalWeakTable<Drone, Icon> _icons = new ConditionalWeakTable<Drone, Icon>();
    static Camera _map; // set while the map is open
    static float _next;

    [HarmonyPostfix, HarmonyPatch(typeof(UiWindowMap), nameof(UiWindowMap.OnOpen))]
    static void Opened(UiWindowMap __instance) { _map = __instance.cameraMap; _next = 0f; }

    [HarmonyPostfix, HarmonyPatch(typeof(UiWindowMap), nameof(UiWindowMap.OnClose))]
    static void Closed() => _map = null;

    public static void Update()
    {
        if (_map == null || Time.unscaledTime < _next) return;
        _next = Time.unscaledTime + Interval;
        var logistics = Managers.GetManager<LogisticManager>();
        if (logistics == null || !logistics._isMapActivated) return;
        var facing = _map.transform.rotation;
        foreach (var drone in logistics._droneFleet)
            if (drone != null && drone.marker != null && drone.marker.activeInHierarchy) Show(drone, facing);
    }

    internal static Group Cargo(Drone drone)
    {
        var items = drone._droneInventory?.GetInsideWorldObjects();
        return items != null && items.Count > 0 ? items[0].GetGroup() : null;
    }

    static void Show(Drone drone, Quaternion facing)
    {
        var icon = _icons.GetOrCreateValue(drone);
        var cargo = Cargo(drone);
        if (!ReferenceEquals(cargo, icon.Group))
        {
            icon.Group = cargo;
            var sprite = cargo?.GetImage();
            if (sprite != null && icon.Image == null) icon.Image = Create(drone.marker);
            if (icon.Image != null)
            {
                icon.Image.sprite = sprite;
                icon.Image.enabled = sprite != null;
            }
        }
        if (icon.Image == null || !icon.Image.enabled) return;

        // The marker turns with the drone; keep the icon upright. Only when needed, as moving it redraws the marker.
        float heading = drone.transform.eulerAngles.y;
        if (Mathf.Abs(Mathf.DeltaAngle(heading, icon.Heading)) < 3f && icon.Size == Settings.DroneCargoIconSize) return;
        icon.Heading = heading;
        icon.Size = Settings.DroneCargoIconSize;
        var marker = (RectTransform)drone.marker.transform;
        var t = (RectTransform)icon.Image.transform;
        float side = Mathf.Max(marker.rect.width, marker.rect.height), size = 0.8f * side * icon.Size;
        t.sizeDelta = new Vector2(size, size);
        t.rotation = facing;
        t.position = marker.TransformPoint(marker.rect.center)
            + drone.transform.forward * ((side + size) * 0.5f * marker.lossyScale.x) + Vector3.up;
    }

    static Image Create(GameObject marker)
    {
        var go = new GameObject("CarriedItem", typeof(RectTransform)) { layer = marker.layer };
        go.transform.SetParent(marker.transform, false);
        var image = go.AddComponent<Image>();
        image.raycastTarget = false;
        image.preserveAspect = true;
        return image;
    }
}
