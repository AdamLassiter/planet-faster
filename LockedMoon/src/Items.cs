using System.Collections.Generic;
using SpaceCraft;
using UnityEngine;

namespace LockedMoon;

/// <summary>Adds the suits and buildings to the game's list of items.</summary>
static class Items
{
    /// <summary>A folded outfit in white, and the outfit's model for a suit on the ground.</summary>
    const string LooksLike = "Skin-05", WorksLike = "ToxinsFilter1";
    /// <summary>What coolers and burners are in the game, and the game's own container.</summary>
    const string Container = "Container1";
    static readonly List<GroupData> Gear = new List<GroupData>(), Buildings = new List<GroupData>();

    public static void AddTo(List<GroupData> all)
    {
        if (Moon.Data == null) return;
        AddOre(all);
        AddLater(all);
        AddGear(all);
        AddBuildings(all);
    }

    static GroupDataItem _stillglass;

    /// <summary>Stillglass is the game's obsidian in another colour.</summary>
    static void AddOre(List<GroupData> all)
    {
        if (_stillglass != null && all.Contains(_stillglass)) return;
        var model = Find(all, "Obsidian");
        if (_stillglass == null)
        {
            _stillglass = Object.Instantiate(model);
            _stillglass.name = _stillglass.id = OwnOre.Stillglass;
            _stillglass.hideFlags = HideFlags.HideAndDontSave;
            _stillglass.icon = Icon(model.icon, OwnOre.Stillglass, StillglassColour * 1.6f, 0);
        }
        all.Insert(all.IndexOf(model), _stillglass);
    }

    static readonly List<GroupDataItem> Later = new List<GroupDataItem>();

    /// <summary>The still cell and the living things for the endings.</summary>
    static void AddLater(List<GroupData> all)
    {
        if (Later.Count > 0 && all.Contains(Later[0])) return;
        if (Later.Count == 0)
        {
            var made = new List<GroupDataItem> { Make(Ending.StillCell, "FusionEnergyCell", (float)Ending.StillCellUnlock, StillglassColour * 1.5f, "FusionEnergyCell", OwnOre.Stillglass, "FusionEnergyCell", OwnOre.Stillglass, "PulsarQuartz", OwnOre.Stillglass) };
            foreach (var living in Ending.LivingThings) made.Add(Make(living.Id, living.Model, (float)Stages.Life, new Color(1.1f, 0.85f, 1.5f), living.Recipe));
            Later.AddRange(made);
        }
        for (int i = 0; i < Later.Count; i++) all.Insert(all.IndexOf(Find(all, i == 0 ? "FusionEnergyCell" : Ending.LivingThings[i - 1].Model)), Later[i]); // before what they look like

        GroupDataItem Make(string id, string looksLike, float unlock, Color tint, params string[] recipe)
        {
            var model = Find(all, looksLike);
            var item = Object.Instantiate(model);
            item.name = item.id = id;
            item.hideFlags = HideFlags.HideAndDontSave;
            item.icon = Icon(model.icon, id, tint, 0);
            item.planetUsageType = DataConfig.GroupPlanetUsageType.CanBeUsedOnAllPlanets;
            item.unlockingWorldUnit = DataConfig.WorldUnitType.Terraformation;
            item.unlockingValue = unlock;
            item.terraformStageUnlock = null;
            item.unlockInPlanets = new List<PlanetData> { Moon.Data };
            item.recipeIngredients = new List<GroupDataItem>();
            foreach (string each in recipe) item.recipeIngredients.Add(Find(all, each));
            return item;
        }
    }

    public static readonly Color StillglassColour = new Color(0.45f, 1f, 0.9f);

    static void AddGear(List<GroupData> all)
    {
        if (Gear.Count > 0 && all.Contains(Gear[0])) return;
        var look = Find(all, LooksLike);
        if (Gear.Count == 0)
        {
            var model = Find(all, WorksLike);
            var made = new List<GroupData>();
            foreach (var suit in Suits.All)
            {
                var item = Object.Instantiate(model);
                item.name = item.id = suit.Id;
                item.hideFlags = HideFlags.HideAndDontSave;
                item.associatedGameObject = look.associatedGameObject;
                item.icon = Icon(look.icon, suit.Id, suit.Against == Danger.Heat ? Orange : Blue, suit.Level);
                item.value = suit.Protection;
                item.equipableType = (DataConfig.EquipableType)(suit.Against == Danger.Heat ? Suits.HeatKind : Suits.ColdKind);
                item.itemCategory = DataConfig.ItemCategory.Equipment;
                item.craftableInList = suit.Level == 1 ? new List<DataConfig.CraftableIn> { DataConfig.CraftableIn.CraftStationT1, DataConfig.CraftableIn.CraftStationT2 }
                    : new List<DataConfig.CraftableIn> { DataConfig.CraftableIn.CraftStationT2 };
                item.unlockingWorldUnit = DataConfig.WorldUnitType.Terraformation;
                item.unlockingValue = suit.Unlock;
                item.terraformStageUnlock = null;
                item.unlockInPlanets = new List<PlanetData> { Moon.Data };
                item.recipeIngredients = new List<GroupDataItem>();
                foreach (string id in suit.Recipe) item.recipeIngredients.Add(made.Find(m => m.id == id) as GroupDataItem ?? Find(all, id));
                made.Add(item);
            }
            var outfit = Object.Instantiate(look);
            outfit.name = outfit.id = Outfit.Id;
            outfit.hideFlags = HideFlags.HideAndDontSave;
            outfit.value = Outfit.Number;
            outfit.icon = Icon(look.icon, Outfit.Id, new Color(0.8f, 0.72f, 0.95f), 0);
            made.Add(outfit);
            Gear.AddRange(made);
        }
        // Before the game's outfits: where items share a model on the ground, the game takes the last one for it.
        all.InsertRange(all.FindIndex(g => g != null && g.associatedGameObject == look.associatedGameObject), Gear);
        Plugin.Log.LogInfo("Added the suits.");
    }

    static void AddBuildings(List<GroupData> all)
    {
        if (Buildings.Count > 0 && all.Contains(Buildings[0])) return;
        var model = all.Find(g => g != null && g.id == Container) as GroupDataConstructible ?? throw new System.InvalidOperationException($"the game has no {Container}");
        if (Buildings.Count == 0)
        {
            var made = new List<GroupData>();
            foreach (var building in Supplies.All)
            {
                var item = Object.Instantiate(model); // with the game's own container as its object, so the network knows it already
                item.name = item.id = building.Id;
                item.hideFlags = HideFlags.HideAndDontSave;
                var machine = all.Find(g => g != null && g.id == building.LooksLike);
                item.icon = Icon((machine != null ? machine : model).icon, building.Id, Color.white, building.Level, c => SupplyLook.Recolour(c, building.Against));
                item.inventorySize = building.Slots;
                item.nextTierGroup = null;
                item.groupCategory = DataConfig.GroupCategory.Machines;
                item.planetUsageType = DataConfig.GroupPlanetUsageType.OnlyUsableOnUnlockingPlanets;
                item.unlockingWorldUnit = DataConfig.WorldUnitType.Terraformation;
                item.unlockingValue = building.Unlock;
                item.terraformStageUnlock = null;
                item.unlockInPlanets = new List<PlanetData> { Moon.Data };
                item.recipeIngredients = new List<GroupDataItem>();
                foreach (string id in building.Recipe) item.recipeIngredients.Add(Find(all, id));
                made.Add(item);
            }
            Buildings.AddRange(made);
        }
        all.InsertRange(all.IndexOf(model), Buildings); // before the container, for the same reason as the suits
        Plugin.Log.LogInfo("Added the coolers and burners.");
    }

    static readonly Color Orange = new Color(1f, 0.5f, 0.16f), Blue = new Color(0.38f, 0.72f, 1f);

    static GroupDataItem Find(List<GroupData> all, string id) =>
        all.Find(g => g != null && g.id == id) as GroupDataItem ?? throw new System.InvalidOperationException($"the game has no item {id}");

    static Sprite Icon(Sprite model, string id, Color tint, int levels, System.Func<Color, Color> change = null)
    {
        RenderTexture copy = null;
        var before = RenderTexture.active;
        try
        {
            // The game's pictures can't be read directly, so draw one and read that.
            var source = model.texture;
            var area = model.packed ? model.textureRect : model.rect; // with its margin, so that menus don't stretch it
            int w = (int)area.width, h = (int)area.height;
            copy = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(source, copy);
            RenderTexture.active = copy;
            var picture = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = id, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            picture.ReadPixels(new Rect(area.x, area.y, w, h), 0, 0);
            var pixels = picture.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                if (change != null) { pixels[i] = change(pixels[i]); continue; }
                float light = (pixels[i].r * 0.3f + pixels[i].g * 0.59f + pixels[i].b * 0.11f) * 1.05f;
                pixels[i] = new Color32((byte)Mathf.Min(255, light * tint.r), (byte)Mathf.Min(255, light * tint.g), (byte)Mathf.Min(255, light * tint.b), pixels[i].a);
            }
            // A bar for each level, in the bottom right corner.
            int bar = w / 14, tall = h / 5;
            for (int level = 0; level < levels; level++)
                for (int y = 0; y < tall; y++)
                    for (int x = 0; x < bar; x++)
                    {
                        bool edge = x < 2 || y < 2 || x >= bar - 2 || y >= tall - 2;
                        pixels[(y + 2) * w + w - 2 - (level + 1) * (bar + 3) + x] = edge ? new Color32(25, 25, 30, 255) : new Color32(255, 255, 255, 255);
                    }
            picture.SetPixels32(pixels);
            picture.Apply(false);
            var icon = Sprite.Create(picture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), model.pixelsPerUnit);
            icon.name = id;
            icon.hideFlags = HideFlags.HideAndDontSave;
            return icon;
        }
        catch (System.Exception e)
        {
            Plugin.Log.LogWarning($"No picture for {id}. {e}");
            return model;
        }
        finally
        {
            RenderTexture.active = before;
            if (copy != null) RenderTexture.ReleaseTemporary(copy);
        }
    }
}
