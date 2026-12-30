using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using SpaceCraft;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace LockedMoon;

[HarmonyPatch(typeof(PlanetList))]
static class PlanetListPatches
{
    [HarmonyPrefix, HarmonyPatch("InitPlanetList"), HarmonyPatch("GetPlanetFromId"), HarmonyPatch("GetPlanetFromIdHash")]
    static void Add(PlanetList __instance) => Moon.AddTo(__instance);
}

[HarmonyPatch(typeof(Localization))]
static class TextPatches
{
    [HarmonyPrefix, HarmonyPatch("GetLocalizedString"), HarmonyPatch("GetLocalizedStringWithoutBindingTranslation")]
    static bool Translate(string stringCode, ref string __result)
    {
        if (stringCode == null || !Moon.Texts.TryGetValue(stringCode, out var text)) return true;
        __result = text;
        return false;
    }
}

[HarmonyPatch(typeof(PlanetNetworkLoader), "GetAvailablePlanets")]
static class DestinationPatch
{
    static void Postfix(List<PlanetData> __result)
    {
        if (Moon.Data != null && __result.Contains(Moon.Data) && !Moon.AllowedInThisSave()) __result.Remove(Moon.Data);
    }
}

/// <summary>Loads the moon. Leaving it needs nothing: the game unloads its scene by name like any other.</summary>
[HarmonyPatch(typeof(PlanetLoader), "LoadScene")]
static class LoadPatch
{
    static bool Prefix(PlanetLoader __instance, PlanetData planetToLoad)
    {
        // With another planet loaded, vanilla unloads that one and then calls this again.
        if (planetToLoad == null || planetToLoad != Moon.Data || __instance._selectedPlanet != null) return true;
        Sector.LoadedSectors.Clear();
        if (Camera.main == null)
        {
            __instance._tmpCam = new GameObject("TmpCam");
            __instance._tmpCam.AddComponent<Camera>();
            __instance._tmpCam.AddComponent<AudioListener>();
        }
        CanvasLoading.Instance.Toggle(show: true);
        __instance._selectedPlanet = planetToLoad;
        __instance.StartCoroutine(Load(__instance));
        return false;
    }

    static IEnumerator Load(PlanetLoader loader)
    {
        var build = World.Build();
        while (true)
        {
            bool more;
            try { more = build.MoveNext(); }
            catch (System.Exception e)
            {
                // The game saved as the rocket left, before the moon was part of the save.
                Plugin.Log.LogError($"Could not build the moon, going back to the menu. {e}");
                GameExitController.QuitCurrentGame();
                yield break;
            }
            if (!more) break;
            yield return build.Current;
        }
        loader.HandleDataAfterLoad(null);
    }
}

/// <summary>On the moon, day and night depend on where you are, not on the time.</summary>
[HarmonyPatch(typeof(EnvironmentDayNightCycle), "GetDayNightLerpValue")]
static class NightPatch
{
    static void Postfix(ref float __result)
    {
        if (Life.Instance != null) __result = Life.Instance.DayTime = Mathf.Lerp(Life.Instance.Night, __result, Climate.Turned);
    }
}

/// <summary>Adds the mod's messages to the ones the game can receive.</summary>
[HarmonyPatch(typeof(MessagesHandler), "Init")]
static class MessagesPatch
{
    static void Postfix(MessagesHandler __instance)
    {
        try { Messages.AddTo(__instance._allAvailableMessages); }
        catch (System.Exception e) { Plugin.Log.LogError($"No messages. {e}"); }
    }
}

/// <summary>Icons for heat and cold beside the damage gauge.</summary>
[HarmonyPatch(typeof(PlayerGaugeDamages), "SetDamagesType")]
static class GaugeIconPatch
{
    static void Prefix(PlayerGaugeDamages __instance, DataConfig.DamagesType type)
    {
        var icons = __instance._icons;
        if (type != Life.Heat && type != Life.Cold || icons.Count == 0 || icons.Exists(i => i.type == type)) return;
        var group = GroupsHandler.GetGroupViaId(type == Life.Heat ? "FuseHeat1" : "ice");
        var icon = Object.Instantiate(icons[0].icon, icons[0].icon.transform.parent);
        var image = icon.GetComponentInChildren<Image>(true);
        if (image != null && group != null) image.sprite = group.GetImage();
        icons.Add(new PlayerGaugeDamages.DamageIcon { type = type, icon = icon });
    }
}

/// <summary>The edges of the screen turn red or blue as the gauge fills.</summary>
[HarmonyPatch(typeof(PlayerView), "SetDamageLevel")]
static class ScreenPatch
{
    static void Prefix(PlayerView __instance, DataConfig.DamagesType type)
    {
        var volumes = __instance._damageVolumes;
        if (type != Life.Heat && type != Life.Cold || volumes.Count == 0 || volumes.Exists(v => v.type == type)) return;
        var model = volumes[0].volume;
        var go = new GameObject("LockedMoon " + type) { layer = model.gameObject.layer };
        go.transform.SetParent(model.transform.parent, false);
        var volume = go.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = model.priority;
        volume.weight = 0;
        var profile = volume.profile = ScriptableObject.CreateInstance<VolumeProfile>();
        var edges = profile.Add<Vignette>();
        edges.color.Override(type == Life.Heat ? new Color(0.75f, 0.16f, 0.02f) : new Color(0.35f, 0.65f, 1f));
        edges.intensity.Override(0.5f);
        edges.smoothness.Override(0.7f);
        profile.Add<ColorAdjustments>().colorFilter.Override(type == Life.Heat ? new Color(1f, 0.82f, 0.68f) : new Color(0.72f, 0.87f, 1f));
        volumes.Add(new PlayerView.DamageVolume { type = type, volume = volume });
    }
}

/// <summary>Adds the moon's outfit to the game's list of them, before a player or a mannequin wears it.</summary>
[HarmonyPatch]
static class OutfitPatches
{
    [HarmonyPrefix, HarmonyPatch(typeof(PlayerUpdateVisualEquipment), "UpdateEquipements")]
    static void OnPlayer(PlayerUpdateVisualEquipment __instance, short skinIndex) { if (skinIndex == Outfit.Number) AddTo(__instance._skins); }

    [HarmonyPrefix, HarmonyPatch(typeof(InventoryChangeMaterial), "OnInventoryModified")]
    static void OnDisplay(InventoryChangeMaterial __instance, WorldObject worldObjectModified, bool added)
    {
        if (added && worldObjectModified?.GetGroup() is GroupItem item && item.GetId() == Outfit.Id) AddTo(__instance._materials);
    }

    static void AddTo(MaterialList list)
    {
        try
        {
            if (list == null || list.materials.Length > Outfit.Number || list.materials.Length < 6) return;
            var plain = list.materials[5]; // the white one
            var own = new Material(plain) { name = Outfit.Id, hideFlags = HideFlags.HideAndDontSave };
            string slot = own.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex";
            var picture = own.GetTexture(slot);
            if (picture != null)
                own.SetTexture(slot, Pictures.Copy(picture, Outfit.Id, Mathf.Min(1024, picture.width), Mathf.Min(1024, picture.height), (c, u, v) =>
                {
                    float light = Mathf.Min(1, 1.15f * (c.r * 0.3f + c.g * 0.59f + c.b * 0.11f));
                    var tint = u < 0.5f ? new Color(1f, 0.63f, 0.36f) : new Color(0.45f, 0.62f, 0.9f);
                    return new Color(light * tint.r, light * tint.g, light * tint.b, c.a);
                }));
            var longer = new Material[Outfit.Number + 1];
            for (int i = 0; i < longer.Length; i++) longer[i] = i < list.materials.Length ? list.materials[i] : list.materials[0];
            longer[Outfit.Number] = own;
            list.materials = longer;
        }
        catch (System.Exception e) { Plugin.Log.LogWarning($"No outfit. {e}"); }
    }
}

/// <summary>Shows the hot and the cold side on the map.</summary>
[HarmonyPatch(typeof(UiWindowMap), "ShowCameraMap")]
static class MapPatch
{
    static void Postfix(bool show)
    {
        if (Life.Instance == null) return;
        MapShade.Show(show);
        Life.Instance.RefreshLight();
    }
}

/// <summary>Coolers and burners look like themselves from the moment they are held.</summary>
[HarmonyPatch(typeof(ConstructibleGhost), "InitGhost")]
static class GhostPatch
{
    static void Prefix(ConstructibleGhost __instance, Group ghostGroupConstructible)
    {
        if (ghostGroupConstructible != null && Shelter.Find(ghostGroupConstructible.GetId(), out var building)) SupplyLook.Apply(__instance.gameObject, building, ghost: true);
    }
}

/// <summary>... and from the moment they are placed, before the game starts to fade them in.</summary>
[HarmonyPatch(typeof(ConstructibleProxy), "OnNetworkSpawn")]
static class PlacedPatch
{
    static void Postfix(ConstructibleProxy __instance)
    {
        var group = __instance.GetGroup();
        if (group != null && Shelter.Find(group.id, out var building)) SupplyLook.Apply(__instance.gameObject, building, ghost: false);
    }
}

/// <summary>Adds the suits and buildings before the game reads its list of items, which it does for each save.</summary>
[HarmonyPatch(typeof(StaticDataHandler), "LoadStaticData")]
static class ItemsPatch
{
    static void Prefix(StaticDataHandler __instance)
    {
        try { Items.AddTo(__instance.groupsData); }
        catch (System.Exception e) { Plugin.Log.LogError($"No suits, coolers or burners. {e}"); }
    }
}
