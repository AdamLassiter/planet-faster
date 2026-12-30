using System;
using System.Collections;
using System.Collections.Generic;
using SpaceCraft;
using UnityEngine;

namespace LockedMoon;

/// <summary>Moss, and the look of the game's plants without anything that works. A plant makes way for whatever is built where it stands.</summary>
class PlantScene : MonoBehaviour
{
    static readonly Color Tint = new Color(0.68f, 0.95f, 1f);

    List<Plants.Plant> _plants;
    Transform[] _shown;
    bool[] _hidden;
    readonly GameObject[] _models = new GameObject[Plants.Kinds.Length];
    /// <summary>How far each model's own middle is from the ground it stands on.</summary>
    readonly float[] _lift = new float[Plants.Kinds.Length];
    readonly List<UnityEngine.Object> _own = new List<UnityEngine.Object>();
    Transform _store;
    readonly Collider[] _near = new Collider[24];
    int _look;
    bool _failed, _mossTurned;
    PlanetEnvironmentData _environment;
    Texture _mask;
    static Texture2D _before, _after;

    public static void AddTo(Transform world)
    {
        var plants = new GameObject("LockedMoon plants").AddComponent<PlantScene>();
        plants.transform.SetParent(world, false);
        try { plants.SetMoss(world); } catch (Exception e) { Plugin.Log.LogWarning($"The moss is Selenea's. {e}"); }
    }

    /// <summary>The game's moss, in another colour and where it belongs on this moon.</summary>
    void SetMoss(Transform world)
    {
        var scene = world.GetComponentInChildren<PlanetEnvironmentScene>(true) ?? FindFirstObjectByType<PlanetEnvironmentScene>();
        if (scene == null) throw new InvalidOperationException("no environment");
        var made = Instantiate(scene.planetEnvironmentData);
        _own.Add(made);
        made.name = "PlanetEnvironmentData-" + Moon.Id;
        _mask = made.maskTerraformation;
        if (_before == null) _before = Mask(false, made);
        made.maskTerraformation = _before;
        var colour = Pictures.Copy(made.mossColor, "LockedMoon moss", 256, 256, (c, u, v) => new Color(c.r * 0.55f, c.g * 0.9f, Mathf.Min(1, c.b * 1.9f), c.a));
        _own.Add(colour);
        made.mossColor = colour;
        var evolution = new List<TerraformationEvolutionnerData>();
        foreach (var each in made.evolutionners)
        {
            var own = Instantiate(each);
            _own.Add(own);
            own.useGlobalTerraformationStages = false;
            own.startTerraformStage = Moon.Stage(Stages.Rain);
            own.stopTerraformStage = Moon.Stage(Stages.Life);
            evolution.Add(own);
        }
        made.evolutionners = evolution;
        scene.planetEnvironmentData = made;
        _environment = made;
    }

    /// <summary>Green is moss. The other colours stay as they are.</summary>
    Texture2D Mask(bool turned, PlanetEnvironmentData data) => Pictures.Copy(_mask, "LockedMoon mask", 512, 512, (c, u, v) =>
        new Color(c.r, (float)Plants.Moss((v - 0.5) * data.scaleWorld.y + data.positionWorld.y - Ground.CentreZ, (u - 0.5) * data.scaleWorld.x + data.positionWorld.x - Ground.CentreX, turned), c.b, c.a));

    void Start() => StartCoroutine(Grow());

    void OnDestroy() { foreach (var each in _own) if (each != null) Destroy(each); }

    IEnumerator Grow()
    {
        var task = System.Threading.Tasks.Task.Run(Plants.All);
        while (!task.IsCompleted) yield return null;
        if (task.IsFaulted) { Plugin.Log.LogError($"No plants. {task.Exception}"); yield break; }
        _plants = task.Result;
        _shown = new Transform[_plants.Count];
        _hidden = new bool[_plants.Count];
        while (Sleeper.Index < 0 || Life.Instance == null || !Life.Instance.OreIsOut) yield return null;
        _store = new GameObject("Models").transform;
        _store.gameObject.SetActive(false); // nothing in it starts
        _store.SetParent(transform, false);
        for (int i = 0; i < Plants.Kinds.Length; i++)
            try { _models[i] = Model(Plants.Kinds[i].model, Plants.Kinds[i].tree, out _lift[i]); }
            catch (Exception e) { Plugin.Log.LogWarning($"No plants from {Plants.Kinds[i].model}. {e}"); }

        var last = new double[_plants.Count];
        while (true)
        {
            double index = Sleeper.Index;
            for (int i = 0, done = 0; i < _plants.Count; i++)
            {
                double grown = Plants.Grown(_plants[i].From, index);
                if (grown <= 0 || Math.Abs(grown - last[i]) < 0.02 || _models[_plants[i].Kind] == null) continue;
                last[i] = grown;
                Show(i, (float)grown);
                if (++done % 15 == 0) yield return null;
            }
            if (!_mossTurned && Climate.Turned > 0.99f && _environment != null)
            {
                _mossTurned = true;
                try
                {
                    if (_after == null) _after = Mask(true, _environment);
                    _environment.maskTerraformation = _after;
                    Managers.GetManager<PlanetMaterialsSwitchHandler>().SetMaterialsParameters(_environment);
                }
                catch (Exception e) { Plugin.Log.LogWarning($"The moss stays in the twilight. {e}"); }
            }
            yield return new WaitForSeconds(5);
        }
    }

    void Show(int number, float grown)
    {
        var plant = _plants[number];
        if (_shown[number] == null)
        {
            var made = Instantiate(_models[plant.Kind], new Vector3(plant.X, plant.Y, plant.Z), Quaternion.Euler(0, plant.Turn, 0), transform);
            _shown[number] = made.transform;
            made.SetActive(!Built(number));
        }
        _shown[number].position = new Vector3(plant.X, plant.Y + _lift[plant.Kind] * plant.Size * grown, plant.Z);
        _shown[number].localScale = _models[plant.Kind].transform.localScale * plant.Size * grown;
    }

    void Update()
    {
        if (_shown == null || _shown.Length == 0) return;
        try
        {
            for (int i = 0; i < 4; i++)
            {
                _look = (_look + 1) % _shown.Length;
                if (_shown[_look] == null) continue;
                bool built = Built(_look);
                if (built != _hidden[_look]) _shown[_look].gameObject.SetActive(!(_hidden[_look] = built));
            }
        }
        catch (Exception e)
        {
            if (!_failed) Plugin.Log.LogError($"The plants failed. {e}");
            _failed = true;
        }
    }

    bool Built(int number)
    {
        var plant = _plants[number];
        bool tree = Plants.Kinds[plant.Kind].tree;
        int n = Physics.OverlapSphereNonAlloc(new Vector3(plant.X, plant.Y + (tree ? 2.5f : 0.7f), plant.Z), tree ? 3 : 0.9f, _near, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++) if (_near[i].GetComponentInParent<ConstructibleProxy>() != null) return true;
        return false;
    }

    /// <summary>One plant of a group that grows, with its levels of detail and nothing else.</summary>
    GameObject Model(string item, bool tree, out float lift)
    {
        var whole = GroupsHandler.GetGroupViaId(item)?.GetAssociatedGameObject();
        if (whole == null) throw new InvalidOperationException("the game has no such plant");
        Transform one = null;
        if (tree) { var first = whole.GetComponentInChildren<VegetationTree>(true); if (first != null) one = first.transform; }
        if (one == null) { var levels = whole.GetComponentInChildren<LODGroup>(true); if (levels != null) one = levels.transform; }
        if (one == null || one.GetComponentInChildren<MeshRenderer>(true) == null) throw new InvalidOperationException("nothing to see in it");
        lift = one.position.y - whole.transform.position.y;
        var model = Instantiate(one.gameObject, _store);
        model.name = item;
        model.transform.localPosition = Vector3.zero;
        model.transform.localScale = one.lossyScale;
        for (int pass = 0; pass < 3; pass++) // some need others
            foreach (var part in model.GetComponentsInChildren<Component>(true))
                if (part != null && !(part is Transform || part is MeshFilter || part is MeshRenderer || part is LODGroup)) DestroyImmediate(part);
        var tinted = new Dictionary<Material, Material>();
        foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>(true))
        {
            var materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                var material = materials[i];
                if (material == null) continue;
                if (!tinted.TryGetValue(material, out var own))
                {
                    own = material;
                    string colour = Array.Find(new[] { "_BaseColor", "_Color" }, name => material.HasProperty(name));
                    if (colour != null) { _own.Add(own = new Material(material)); own.SetColor(colour, material.GetColor(colour) * Tint); }
                    tinted[material] = own;
                }
                materials[i] = own;
            }
            renderer.sharedMaterials = materials;
        }
        model.SetActive(true);
        return model;
    }
}
