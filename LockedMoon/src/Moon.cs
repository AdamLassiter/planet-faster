using System.Collections.Generic;
using SpaceCraft;
using UnityEngine;

namespace LockedMoon;

/// <summary>The moon's entry in the game's list of planets.</summary>
static class Moon
{
    /// <summary>Written into saves. Never change it.</summary>
    public const string Id = "LockedMoon";
    public const string SceneName = "Planet-LockedMoon", ModelId = "Selenea", LandingId = "LockedMoonCentre";
    const float ShuttleHeight = 0.73f; // the shuttle reaches 0.59 m below its own position; the game puts it about this far above the ground
    public const string HeatText = "LockedMoon_Heat", ColdText = "LockedMoon_Cold", CoolerFading = "LockedMoon_CoolerFading", BurnerFading = "LockedMoon_BurnerFading", Tremor = "LockedMoon_Tremor",
        TapHint = "LockedMoon_Tap", FireHint = "LockedMoon_Fire", LaunchHint = "LockedMoon_Launch", Answer = "LockedMoon_Answer", TooLate = "LockedMoon_TooLate", NotReady = "LockedMoon_NotReady",
        HostOnly = "LockedMoon_HostOnly", Sure = "LockedMoon_Sure", LavaText = "LockedMoon_Lava", NitrogenText = "LockedMoon_Nitrogen",
        IceOpened = "LockedMoon_IceOpened", RocksOpened = "LockedMoon_RocksOpened", FleshOpened = "LockedMoon_FleshOpened", SeaOpened = "LockedMoon_SeaOpened", DoorOpened = "LockedMoon_DoorOpened", FoldsOpened = "LockedMoon_FoldsOpened";
    public static PlanetData Data;

    public static readonly Dictionary<string, string> Texts = new Dictionary<string, string>
    {
        ["Planet_" + Id] = "Locked Moon",
        ["Planet_Desc_" + Id] = "One side burns, the other freezes. LockedMoon mod: use a separate save.",
        ["Planet_Desc_Long_" + Id] = "A moon that never turns. The last crew to ask why did not file a report.",
        ["SpawnLocation_" + LandingId] = "Centre",
        ["SpawnLocation_Desc_" + LandingId] = "Flat ground in the twilight between the hot and the cold side",
        [HeatText] = "The sunlight burns through the suit",
        [CoolerFading] = "The cooler is running dry",
        [BurnerFading] = "The burner is going out",
        [Tremor] = "The ground is moving",
        [LavaText] = "The boots are melting",
        [NitrogenText] = "Nothing should be this cold and still flow",
        [IceOpened] = "Somewhere, a great piece of ice has given way",
        [RocksOpened] = "Somewhere, stones are falling",
        [FleshOpened] = "Something has let go",
        [SeaOpened] = "Somewhere, a wave has broken",
        [DoorOpened] = "Under Lowgate, a door has been unlocked",
        [FoldsOpened] = "Somewhere below, there is more room than before",
        [TapHint] = "Pipe",
        [FireHint] = "Ignition",
        [LaunchHint] = "Launch. Heading: East Chasm",
        [Answer] = "It stops. Then, from below: one. Two.",
        [TooLate] = "Nothing happens",
        [NotReady] = "No response. A red lamp blinks.",
        [HostOnly] = "Only the host can decide this.",
        [Sure] = "The safety cover is open. There is no second time.",
        [GameConfig.localizationGroupNameId + Ending.StillCell] = "Still Cell",
        [GameConfig.localizationGroupDescriptionId + Ending.StillCell] = "A fusion cell set in stillglass. It gives the same warmth forever, no matter what it touches.",
        ["LockedMoon_Sender_Meridian"] = "Meridian Project",
        [GameConfig.localizationGroupNameId + OwnOre.Stillglass] = "Stillglass",
        [GameConfig.localizationGroupDescriptionId + OwnOre.Stillglass] = "Glass that keeps the temperature at which it formed, whatever happens around it. Found where something heavy has lain for a very long time.",
        [ColdText] = "The cold is getting in",
    };

    static Moon()
    {
        foreach (var stage in Stages.All)
        {
            Texts[GameConfig.localizationTerraStageId + stage.Id] = stage.Name;
            if (stage.Message != null) Texts[Stages.MessageId(stage)] = Lines(stage.Message);
        }
        foreach (var log in Edits.Notes())
            {
                Texts[log.Id] = Lines(log.Text);
                if (log.Sender != Ruins.Warden) Texts[Messages.SenderId(log.Sender)] = log.Sender;
            }
        foreach (var site in Ruins.Sites) if (site.Level > 0) Texts[Areas.Text(site.Name)] = site.Name;
        foreach (var place in Later.All) if (place.Name != null && !place.Unnamed) Texts[Areas.Text(place.Name)] = place.Name;
        foreach (var chasm in Chasms.All) Texts[Areas.Text(chasm.Name)] = chasm.Name;
        foreach (var water in Waters.All) Texts[Areas.Text(water.Name)] = water.Name;
        Texts[GameConfig.localizationGroupNameId + Outfit.Id] = Outfit.Name;
        Texts[GameConfig.localizationGroupDescriptionId + Outfit.Id] = Outfit.Description;
        foreach (var (outcome, _, text) in Ending.Texts) Texts[Ending.Flag(outcome)] = Lines(text);
        foreach (var living in Ending.LivingThings)
        {
            Texts[GameConfig.localizationGroupNameId + living.Id] = living.Name;
            Texts[GameConfig.localizationGroupDescriptionId + living.Id] = living.Description;
        }
        foreach (var building in Supplies.All)
        {
            Texts[GameConfig.localizationGroupNameId + building.Id] = building.Name;
            Texts[GameConfig.localizationGroupDescriptionId + building.Id] = building.Description;
        }
        foreach (var suit in Suits.All)
        {
            Texts[GameConfig.localizationGroupNameId + suit.Id] = suit.Name;
            Texts[GameConfig.localizationGroupDescriptionId + suit.Id] = suit.Description;
        }
    }

    /// <summary>The notes beside the containers use the game's names for things, in the player's language, so they are written once those are known.</summary>
    public static void WriteNotes()
    {
        foreach (var slot in Ending.Slots)
        {
            string needs = Ending.NeedsText(slot, item => { var group = GroupsHandler.GetGroupViaId(item); return group != null ? Readable.GetGroupName(group) : item; });
            Texts[Messages.SlotText(slot.Number)] = Lines(Notes(slot, needs));
        }
    }

    static readonly string[] EngineNotes =
    {
        "Do not stand behind it. Do not stand in front of it either. All six in the same second, or none. H.",
        "Wind up here comes from below.",
        "Bolts found loose again. Nobody has been up here since the last time they were tightened.",
        "Looks complete from the air.",
        "Foundations moved four centimetres north. All of them. Together.",
        "Never tested. Nobody volunteered.",
    };

    /// <summary>They say what is missing, and leave the rest to whoever reads them.</summary>
    static string Notes(Ending.Slot slot, string needs) =>
        slot.Number < Ending.Engines ? $"MERIDIAN PROJECT, WORK ORDER\n{slot.Title} of 6\n\nHousing: sound.\nOutstanding: {needs}.\n\nRemarks: {EngineNotes[slot.Number]}"
        : slot.Number == Ending.Hull ? $"MERIDIAN PROJECT, LOADING SHEET\n\nTo load: {needs}.\nSeats: none.\nFuel for return: none.\n\nApproved by: ________"
        : slot.Number == Ending.WarmWest ? $"To whoever gets this far down:\n\nI let this box down the side on a rope while it was still lying here. If you can read this, it has moved, and this is where it was burnt.\n\nIt will feel it if you cool the place. It needs:\n{needs}.\n\nI never had enough.\n\nWren"
        : slot.Number == Ending.WarmEast ? $"To whoever gets this far down:\n\nSame as in the west, another box on another rope. This is the side it slept on. My lamp froze before the rope ran out.\n\nIt will feel it if you warm the place. It needs:\n{needs}.\n\nI never had enough.\n\nWren"
        : $"To whoever has come to feed it:\n\nNothing from the stores. It wants to meet what was born here:\n{needs}.\n\nBe sure before you put the last one in. After that it is awake, and it decides, not you.\n\nThen sit with it for a while.\n\nWren";

    /// <summary>Without these marks the game breaks lines after every other sentence.</summary>
    static string Lines(string text) => text.Replace("\n", "<br>");

    /// <summary>Adds the moon at the end, so that the other planets keep their numbers.</summary>
    public static void AddTo(PlanetList list)
    {
        var planets = list._planets;
        if (planets == null || Data != null && System.Array.IndexOf(planets, Data) >= 0) return;
        var model = System.Array.Find(planets, p => p != null && p.id == ModelId);
        if (model == null) return;
        if (Data == null)
        {
            Data = Create(model, planets);
            try { Data.planetSpaceViewPrefab = SpaceLook.Make(model.planetSpaceViewPrefab); } catch (System.Exception e) { Plugin.Log.LogWarning($"From space it looks like Selenea. {e}"); }
        }
        var longer = new PlanetData[planets.Length + 1];
        planets.CopyTo(longer, 0);
        longer[planets.Length] = Data;
        list._planets = longer;
        list._availablePlanetsInBuild = null; // both are made again from the new list
        list._purchasedPlanets = null;
    }

    static PlanetData Create(PlanetData model, PlanetData[] planets)
    {
        var moon = Object.Instantiate(model); // sky, music and most of the weather are Selenea's
        moon.name = "PlanetData-" + Id;
        moon.hideFlags = HideFlags.HideAndDontSave;
        moon.id = Id;
        moon.sceneName = SceneName;
        moon.steamAppId = 0;
        moon.showInBuild = moon.showInInterplanetaryTravel = moon.startingPlanet = true;
        moon.disableMusicsSectorsLimitations = true;
        moon.availableStoryEvents = new List<StoryEventData>();
        moon.manualStoryEvents = new List<StoryEventData>();
        moon.instanceScenesData = null; // no portals
        SetStages(moon, planets);
        try { SetMusic(moon, planets); } catch (System.Exception e) { Plugin.Log.LogWarning($"The music is Selenea's. {e}"); }
        moon.spawnPositions = new[]
        {
            new PlanetData.SpawnPositions
            {
                id = LandingId,
                positions = new List<PositionAndRotation> { new PositionAndRotation(new Vector3(Ground.CentreX, (float)Edits.Height(Ground.CentreX, Ground.CentreZ) + ShuttleHeight, Ground.CentreZ), Quaternion.identity) },
            },
        };
        return moon;
    }

    static readonly Dictionary<double, TerraformStage> Made = new Dictionary<double, TerraformStage>();
    public static TerraformStage Stage(double start) => Made[start];

    static void SetMusic(PlanetData moon, PlanetData[] planets)
    {
        var own = new List<MusicData>();
        foreach (var (track, from, to) in Tunes.All)
        {
            MusicData model = null;
            foreach (var planet in planets) // only what comes with the base game
                if (model == null && planet != null && planet.steamAppId == 0 && planet.musicTracks != null) model = planet.musicTracks.Find(m => m != null && m.name == track && m.musicTrack != null);
            if (model == null) { Plugin.Log.LogWarning($"There is no music called {track}."); continue; }
            var data = Object.Instantiate(model);
            data.name = track;
            data.hideFlags = HideFlags.HideAndDontSave;
            data.startTerraformStage = Made[from];
            data.stopTerraformStage = to == double.MaxValue ? null : Made[to];
            own.Add(data);
        }
        // The game never plays the same one twice in a row, so each stage needs two.
        foreach (var stage in Stages.All)
            if (own.FindAll(m => m.startTerraformStage.startValue <= stage.Start && (m.stopTerraformStage == null || m.stopTerraformStage.startValue > stage.Start)).Count < 2) throw new System.InvalidOperationException($"too little for {stage.Name}");
        moon.musicTracks = own;
    }

    static void SetStages(PlanetData moon, PlanetData[] planets)
    {
        var made = Made;
        var all = new List<TerraformStage>();
        foreach (var stage in Stages.All)
        {
            var data = ScriptableObject.CreateInstance<TerraformStage>();
            data.name = data.id = stage.Id;
            data.hideFlags = HideFlags.HideAndDontSave;
            data.unitType = DataConfig.WorldUnitType.Terraformation;
            data.startValue = stage.Start;
            foreach (var planet in planets)
                if (planet != null && planet.allTerraStages != null)
                    foreach (var other in planet.allTerraStages) if (data.icon == null && other != null && other.name.EndsWith("-" + stage.Picture)) data.icon = other.icon;
            if (data.icon == null) data.icon = moon.allTerraStages[0].icon;
            made[stage.Start] = data;
            all.Add(data);
        }
        moon.allTerraStages = all;
        moon.skyChangeTerraStage = made[Stages.Eye];
        moon.noCloudsAtTheStart = true;
        moon.fullCloudsTerraStage = made[Stages.Rain];
        moon.startMossTerraStage = made[Stages.Rain];
        moon.endMossTerraStage = made[Stages.Life];
        moon.startBreathMoreStage = made[Stages.Loosened];
        moon.noNeedForOxygenStage = made[Stages.Breathable];

        // The same list on every computer: the host sends only the number of the weather.
        var weather = new List<MeteoEventData>();
        foreach (var each in moon.meteoEvents)
        {
            var own = each;
            if (each != null && each.rainEmission > 0)
            {
                own = Object.Instantiate(each);
                own.name = each.name;
                own.hideFlags = HideFlags.HideAndDontSave;
                own.startTerraformStage = made[Stages.Rain];
                own.stopTerraformStage = null;
            }
            weather.Add(own);
        }
        moon.meteoEvents = weather;
    }

    /// <summary>A save that has been to the moon needs this mod from then on, so other saves aren't offered the trip.</summary>
    public static bool AllowedInThisSave()
    {
        if (Plugin.AllSaves.Value || PlanetUnlocker.Instance != null && PlanetUnlocker.Instance.GetIsPlanetUnlocked(Data)) return true;
        var handler = Managers.GetManager<GameSettingsHandler>();
        var save = handler != null ? handler.GetCurrentGameSettings() : null;
        return save != null && (save.planetId == Id || (save.saveDisplayName ?? "").IndexOf("moon", System.StringComparison.OrdinalIgnoreCase) >= 0);
    }
}
