using System.Collections;
using System.Collections.Generic;
using SpaceCraft;
using Unity.Netcode;
using UnityEngine;

namespace LockedMoon;

/// <summary>What happens on the moon while a player is there: the light, the heat and cold, and the first ore. Part of the moon's scene.</summary>
class Life : MonoBehaviour
{
    public static Life Instance;
    const DataConfig.DamagesType None = DataConfig.DamagesType.None;
    public const DataConfig.DamagesType Heat = (DataConfig.DamagesType)101, Cold = (DataConfig.DamagesType)102;
    const float GaugeSize = 100;
    /// <summary>World objects with these numbers in a save mean that an earlier version stored its ore there.</summary>
    static readonly int[] OldMarkers = { 107734001, 107734002, 107734003 };
    /// <summary>What the game's day and night value should be, from 0 to 100, for where this player is.</summary>
    public float Night { get; private set; }
    /// <summary>What the game was last told: the same until the moon turns, then the time of day.</summary>
    public float DayTime;

    /// <summary>The save is loaded and the ore is laid out.</summary>
    public bool OreIsOut { get; private set; }

    readonly Shelter _shelter = new Shelter();
    readonly HashSet<string> _failed = new HashSet<string>();
    Light _sun;
    Quaternion _sunBefore;
    float _nextCheck, _nextWarning, _nextFading, _nextHurt, _arrived = -1;
    bool _lifted;
    int _shadeMask;
    PlayerGaugesHandler _gauges;
    bool _exposed;

    void Awake()
    {
        Instance = this;
        _shadeMask = ~LayerMask.GetMask(GameConfig.commonIgnoredLayers);
        Night = Mathf.Round((float)Climate.Night(0) * 100);
    }

    void Start() => StartCoroutine(LayOutOre());

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (_sun != null) _sun.transform.rotation = _sunBefore;
        if (_exposed && _gauges != null) _gauges.SetDamagesDecreaseValue(0);
    }

    void Update()
    {
        try { Shine(); } catch (System.Exception e) { Once("light", e); }
        if (Time.time < _nextCheck) return;
        _nextCheck = Time.time + 0.25f;
        try { _shelter.UseFuel(); } catch (System.Exception e) { Once("supplies", e); }
        try { CheckPlayer(); } catch (System.Exception e) { Once("heat and cold", e); }
    }

    void Once(string part, System.Exception e) { if (_failed.Add(part)) Plugin.Log.LogError($"The {part} failed. {e}"); }

    /// <summary>The game only looks at the time of day now and then. This makes it look now.</summary>
    public void RefreshLight()
    {
        Shine();
        Managers.GetManager<EnvironmentGlobalValues>()?.InitEnvironmentGlobalValues(Moon.Data);
    }

    void Shine()
    {
        var camera = Camera.main;
        if (camera == null) return;
        if (_sun == null)
        {
            var updater = Managers.GetManager<EnvironmentUpdater>();
            if (updater == null || updater.mainLight == null) return;
            _sun = updater.mainLight;
            _sunBefore = _sun.transform.rotation;
        }
        // The map is lit evenly and has its own shading, whatever side the player is on.
        if (Climate.Turned > 0)
        {
            // Once it turns, the sun is high by day and low by night, everywhere.
            var still = Quaternion.Euler(45, 170, 0);
            _sun.transform.rotation = Quaternion.Slerp(still, Quaternion.Euler(Mathf.Lerp(65, 30, DayTime / 100), 170 + DayTime * 0.6f, 0), Climate.Turned);
        }
        double west = MapShade.Shown ? Climate.Deepest : camera.transform.position.z - Ground.CentreZ;
        Night = Mathf.Round((float)Climate.Night(west) * 200) / 2;
        if (Climate.Turned > 0) return;
        // Pitch is the sun's height; it always stands in the west, a little to the south.
        _sun.transform.rotation = Quaternion.Euler((float)Climate.SunHeight(west), 170, 0);
    }

    void CheckPlayer()
    {
        var players = Managers.GetManager<PlayersManager>();
        var player = players != null ? players.GetActivePlayerController() : null;
        if (player == null || !Managers.GetManager<PlanetLoader>().GetIsLoaded()) return;
        _gauges = player.GetPlayerGaugesHandler();
        var position = player.transform.position;
        if (_arrived < 0) _arrived = Time.time;
        if (!_lifted && Time.time < _arrived + 20 && !player.GetPlayerDirectEnvironment().GetIsInLivable() && !Mine.Inside(position.x, position.y, position.z))
        {
            // The ground may have changed since the game was saved. Nobody should be inside a hill.
            var ground = Terrain.activeTerrain;
            float height = ground != null ? ground.SampleHeight(position) + ground.transform.position.y : float.MinValue;
            if (position.y < height - 2.5f)
            {
                _lifted = true;
                position.y = height + 1.5f;
                player.SetPlayerPlacement(position, player.transform.rotation, teleport: true);
                Plugin.Log.LogInfo("Lifted the player out of the ground, which has changed since the save.");
                return;
            }
        }
        _shelter.Watch();
        // It is never cold in the mine.
        var side = Mine.Inside(position.x, position.y, position.z) ? Danger.None : Climate.SideAt(position.z - Ground.CentreZ);
        // Cold gets into buildings, heat doesn't.
        bool exposed = side == Danger.Cold || side == Danger.Heat && !player.GetPlayerDirectEnvironment().GetIsInLivable() && InSunlight(position);
        if (exposed && _shelter.Protects(side, position, out bool fading))
        {
            exposed = false;
            if (fading && Time.time > _nextFading)
            {
                _nextFading = Time.time + 45;
                Managers.GetManager<BaseHudHandler>()?.DisplayCursorText(side == Danger.Heat ? Moon.CoolerFading : Moon.BurnerFading, 4);
            }
        }
        if (exposed)
        {
            _gauges.SetDamagesType(side == Danger.Heat ? Heat : Cold);
            _gauges.SetDamagesMaxValue(GaugeSize);
            int protection = PlayerEquipment.GetEquipmentValue((DataConfig.EquipableType)(side == Danger.Heat ? Suits.HeatKind : Suits.ColdKind), player.GetPlayerEquipment().GetInventory());
            // The game's rate is -1 per second, times the save's setting for how fast gauges empty.
            _gauges.SetDamagesDecreaseValue(GaugesConsumptionHandler.GetDamagesConsumptionRate() * GaugeSize / (float)Suits.SecondsToLast(position.z - Ground.CentreZ, protection));
            if (_gauges.GetDamagesRatio() > 0.999f && _gauges.GetPlayerHealthValue() > 0 && Time.time > _nextHurt)
            {
                _nextHurt = Time.time + 1; // on top of the game's own 5 every two seconds
                _gauges.AddHealth(-(float)Climate.HurtPerSecond);
            }
            if (!_exposed && Time.time > _nextWarning)
            {
                _nextWarning = Time.time + 30;
                Managers.GetManager<BaseHudHandler>()?.DisplayCursorText(side == Danger.Heat ? Moon.HeatText : Moon.ColdText, 4);
            }
        }
        else if (_exposed) _gauges.SetDamagesDecreaseValue(0); // the game empties the gauge again
        _exposed = exposed;
    }

    /// <summary>Anything solid between the player and the sun gives shade: hills, rocks, buildings.</summary>
    bool InSunlight(Vector3 position)
    {
        var towards = _sun != null ? -_sun.transform.forward : Vector3.up;
        return !Physics.Raycast(position + Vector3.up * 1.5f, towards, 6000, _shadeMask, QueryTriggerInteraction.Ignore);
    }

    /// <summary>Lays out the ore each time the moon is loaded, for every player on their own computer, just like the ore in the game's own scenes.
    /// Only pieces that have been mined are in the save.</summary>
    IEnumerator LayOutOre()
    {
        while (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening) yield return null;
        while (WorldObjectsHandler.Instance == null || !WorldObjectsHandler.Instance.GetHasLoadedData() || !Managers.GetManager<PlanetLoader>().GetIsLoaded()) yield return null;
        var world = WorldObjectsHandler.Instance;
        if (NetworkManager.Singleton.IsServer)
        {
            while (!world.GetHasInitiatedAllObjects()) yield return null;
            try { RemoveOldOre(world); } catch (System.Exception e) { Once("removal of old ore", e); }
        }
        var parent = new GameObject("LockedMoon ore").transform;
        parent.SetParent(transform.parent, false);
        int count = 0;
        foreach (var ore in Deposits.AtStart())
        {
            if (Put(world, ore, parent) && ++count % 80 == 0) yield return null;
        }
        OreIsOut = true;
        Plugin.Log.LogInfo($"Laid out {count} pieces of ore.");
    }

    /// <summary>Lays out ore that appears later, on ground that has just settled.</summary>
    public GameObject LayOut(List<Deposits.Ore> ores)
    {
        var parent = new GameObject("LockedMoon ore").transform;
        parent.SetParent(transform.parent, false);
        foreach (var ore in ores) Put(WorldObjectsHandler.Instance, ore, parent);
        return parent.gameObject;
    }

    bool Put(WorldObjectsHandler world, Deposits.Ore ore, Transform parent)
    {
        var known = world.GetWorldObjectViaId(ore.Id);
        if (known != null && !known.GetDontSaveMe()) return false; // mined, even if dropped again since
        var group = GroupsHandler.GetGroupViaId(ore.Group);
        var model = group?.GetAssociatedGameObject();
        if (model == null || model.GetComponent<WorldUniqueId>() == null || model.GetComponent<WorldObjectFromScene>() == null || model.GetComponent<ActionMinable>() == null)
        {
            if (_failed.Add(ore.Group)) Plugin.Log.LogWarning($"{ore.Group} can't be laid out as ore.");
            return false;
        }
        // Ore on the ground follows it; ore on floating islands doesn't.
        float up = Mathf.Abs(ore.Y - Ground.Height(ore.X, ore.Z)) < 1 ? (float)Edits.Lift(ore.X, ore.Z) : 0;
        var piece = Instantiate(model, new Vector3(ore.X, ore.Y + up, ore.Z), Quaternion.Euler(0, ore.Turn, 0), parent);
        piece.GetComponent<WorldUniqueId>().ChangeWorldObjectIdLive(ore.Id); // before its Start, which looks it up in the save
        var origin = piece.GetComponent<WorldObjectFromScene>();
        origin.randomAppearance = false;
        if (ore.Group == OwnOre.Stillglass)
        {
            origin.SetGroupData(group.GetGroupData()); // the model says it is obsidian
            origin.SetDoNotRandomize();
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", Items.StillglassColour);
            foreach (var renderer in piece.GetComponentsInChildren<MeshRenderer>(true)) renderer.SetPropertyBlock(block);
        }
        return true;
    }

    static void RemoveOldOre(WorldObjectsHandler world)
    {
        bool any = false;
        foreach (int id in OldMarkers)
        {
            var marker = world.GetWorldObjectViaId(id);
            if (marker == null || marker.GetDontSaveMe()) continue;
            marker.SetDontSaveMe(true);
            any = true;
        }
        if (!any) return;
        int planet = Moon.Data.GetPlanetHash();
        var old = new List<WorldObject>();
        foreach (var wo in world.GetAllWorldObjects().Values)
        {
            if (wo.GetPlanetHash() != planet || !wo.GetIsPlaced() || WorldObjectsIdHandler.IsWorldObjectFromScene(wo.GetId())) continue;
            Vector3 p = wo.GetPosition();
            var r = wo.GetRotation();
            if (Deposits.IsOldPiece(wo.GetGroup().GetId(), p.x, p.y, p.z, r.x, r.z)) old.Add(wo);
        }
        foreach (var wo in old) world.DestroyWorldObject(wo, true);
        Plugin.Log.LogInfo($"Replaced {old.Count} pieces of ore from an earlier version.");
    }
}
