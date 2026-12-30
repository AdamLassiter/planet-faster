using System.Collections;
using SpaceCraft;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace LockedMoon;

/// <summary>Lakes and seas, made from one of the game's own, so that swimming, drinking and floating machines work as elsewhere.
/// The host decides once for each whether it fills: not if somebody has built there.</summary>
class WaterScene : MonoBehaviour
{
    public const string Name = "LockedMoon water";
    /// <summary>The model's surface is this much above its position.</summary>
    const float Above = 1;

    GameObject _model;
    readonly Transform[] _waters = new Transform[Waters.All.Length];
    readonly float[] _rising = new float[Waters.All.Length]; // when a sea began to rise, or 0 when it was there already
    readonly bool[] _known = new bool[Waters.All.Length];
    float _next;
    bool _looked, _failed;

    public static void AddTo(Transform world)
    {
        var lake = world.Find("Water/Surface/MainLake");
        if (lake == null || lake.Find("Water") == null) throw new System.InvalidOperationException("no lake to copy");
        var waters = new GameObject(Name).AddComponent<WaterScene>();
        waters.transform.SetParent(world, false);
        waters._model = lake.gameObject;
        waters._model.SetActive(false);
        lake.SetParent(waters.transform, false);
        foreach (var own in lake.GetComponentsInChildren<WorldUnitPositioning>(true)) DestroyImmediate(own); // Selenea's stages and heights
    }

    void Update()
    {
        if (Time.time < _next) return;
        _next = Time.time + 1;
        try { Check(); }
        catch (System.Exception e)
        {
            if (!_failed) Plugin.Log.LogError($"The water failed. {e}");
            _failed = true;
        }
    }

    void Check()
    {
        double index = Sleeper.Index;
        if (index < 0 || Life.Instance == null || !Life.Instance.OreIsOut) return;
        bool turned = Flags.Chosen() != Outcome.None;
        for (int i = 0; i < Waters.All.Length; i++)
        {
            var water = Waters.All[i];
            if (!_known[i])
            {
                if (!Waters.Due(water, index, turned)) continue;
                if (Flags.Has(Waters.DryFlag(i))) { _known[i] = true; continue; }
                if (!Flags.Has(Waters.WetFlag(i)))
                {
                    if (NetworkManager.Singleton.IsServer)
                    {
                        bool used = Used(water);
                        if (used) Plugin.Log.LogInfo($"{water.Name} stays dry, because something is built there.");
                        Flags.Set(used ? Waters.DryFlag(i) : Waters.WetFlag(i));
                    }
                    continue;
                }
                _known[i] = true;
                if (_looked) _rising[i] = Time.time + 45; // the scene of the ending comes first
                _waters[i] = Make(water);
            }
            if (_waters[i] == null) continue;
            double level = Waters.Level(water, index);
            if (water.Sea && _rising[i] > 0) level = water.Empty + (level - water.Empty) * System.Math.Max(0, System.Math.Min(1, (Time.time - _rising[i]) / Waters.SeaSeconds));
            var place = _waters[i].position;
            if (Mathf.Abs(place.y + Above - (float)level) > 0.01f) _waters[i].position = new Vector3(place.x, (float)level - Above, place.z);
        }
        _looked = true;
    }

    static bool Used(Waters.Water water)
    {
        int planet = Moon.Data.GetPlanetHash();
        foreach (var wo in WorldObjectsHandler.Instance.GetConstructedWorldObjects())
        {
            if (wo.GetPlanetHash() != planet || !wo.GetIsPlaced()) continue;
            Vector3 p = wo.GetPosition();
            if (Waters.Inside(water, p.x, p.z, 4) && p.y < water.Full + 1) return true;
        }
        return false;
    }

    Transform Make(Waters.Water water)
    {
        var place = new Vector3((float)(Ground.CentreX + water.North), (float)water.Empty - Above, (float)(Ground.CentreZ + water.West));
        var lake = Instantiate(_model, place, Quaternion.identity, transform).transform;
        lake.name = water.Name;
        var before = lake.Find("Water").localScale;
        float x = 2 * (float)water.HalfNorth / before.x, z = 2 * (float)water.HalfWest / before.z;
        foreach (Transform part in lake)
        {
            if (part.TryGetComponent<DecalProjector>(out var light)) // the play of light on the bottom, projected downwards
            {
                light.size = new Vector3(light.size.x * x, light.size.y * z, light.size.z);
                continue;
            }
            part.localScale = Vector3.Scale(part.localScale, new Vector3(x, 1, z));
        }
        lake.gameObject.SetActive(true);
        Managers.GetManager<WaterHandler>()?.InitWaterVolumes();
        return lake;
    }
}
