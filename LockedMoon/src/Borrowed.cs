using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using SpaceCraft;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LockedMoon;

/// <summary>Copies the look of buildings and ships out of the game's other scenes while the moon is built. Those scenes are taken away again before anything in them starts,
/// and nothing that works is copied, so neither the network nor the save knows about them.</summary>
static class Borrowed
{
    static readonly Dictionary<string, Transform> Ready = new Dictionary<string, Transform>();
    static GameObject _shelf;

    public static bool Has(string name) => Ready.TryGetValue(name, out var model) && model != null;
    public static Transform Take(string name) => UnityEngine.Object.Instantiate(Ready[name]);

    public static IEnumerator Fetch()
    {
        Clear();
        _shelf = new GameObject("LockedMoon borrowed");
        _shelf.SetActive(false);
        UnityEngine.Object.DontDestroyOnLoad(_shelf);
        foreach (var (name, names) in Stock.Scenes)
        {
            var scene = default(Scene);
            // This runs after Awake but before Start.
            void Loaded(Scene loaded, LoadSceneMode mode)
            {
                if (loaded.name != name || scene.IsValid()) return;
                scene = loaded;
                try { Copy(loaded, names); }
                catch (Exception e) { Plugin.Log.LogWarning($"Nothing to borrow from {name}. {e}"); }
            }
            SceneManager.sceneLoaded += Loaded;
            AsyncOperation loading = null;
            try { loading = SceneManager.LoadSceneAsync(name, LoadSceneMode.Additive); }
            catch (Exception e) { Plugin.Log.LogWarning($"{name} can't be opened. {e}"); }
            while (loading != null && !loading.isDone) yield return null;
            SceneManager.sceneLoaded -= Loaded;
            if (!scene.IsValid()) { Plugin.Log.LogWarning($"There is no {name}, so some buildings are missing."); continue; }
            var unloading = SceneManager.UnloadSceneAsync(scene);
            while (unloading != null && !unloading.isDone) yield return null;
        }
        Plugin.Log.LogInfo($"Borrowed {Ready.Count} buildings and ships from the game's other places.");
    }

    /// <summary>What was placed stays.</summary>
    public static void Clear()
    {
        Ready.Clear();
        Both.Clear();
        if (_shelf != null) UnityEngine.Object.Destroy(_shelf);
        _shelf = null;
    }

    static void Copy(Scene scene, string[] names)
    {
        var roots = scene.GetRootGameObjects();
        foreach (var root in roots) root.SetActive(false);
        // Some of the game's parts expect it when they go.
        if (Actionnable._hudHandler == null) Actionnable._hudHandler = Managers.GetManager<BaseHudHandler>();
        var best = new Dictionary<string, (Transform model, double much)>();
        foreach (var root in roots)
            foreach (var part in root.GetComponentsInChildren<Transform>(true))
            {
                string name = Plain(part.name);
                if (Array.IndexOf(names, name) < 0) continue;
                // The most complete one, and the largest of those. The map editor chooses the same.
                var size = part.lossyScale;
                double much = part.GetComponentsInChildren<Transform>(true).Length * 1000.0 + Math.Min(900, Math.Round(Math.Abs(size.x * size.y * size.z), 2));
                if (!best.TryGetValue(name, out var before) || much > before.much) best[name] = (part, much);
            }
        foreach (string name in names)
        {
            if (!best.TryGetValue(name, out var found)) { Plugin.Log.LogWarning($"There is no {name} in {scene.name}."); continue; }
            var copy = new GameObject(name).transform;
            copy.SetParent(_shelf.transform, false);
            RuinScene.Copy(found.model, copy, Vector3.zero, Quaternion.Inverse(found.model.rotation), 1, null, name);
            TwoSided(copy);
            Ready[name] = copy;
        }
    }

    static readonly Dictionary<Material, Material> Both = new Dictionary<Material, Material>();
    static readonly int Cull = Shader.PropertyToID("_Cull");

    /// <summary>In their own places nobody comes behind these walls or looks into these pipes. Here everybody can, so their backs are shown too.</summary>
    static void TwoSided(Transform model)
    {
        foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>(true))
        {
            var looks = renderer.sharedMaterials;
            for (int i = 0; i < looks.Length; i++)
            {
                if (looks[i] == null || !looks[i].HasProperty(Cull) || looks[i].GetFloat(Cull) != 2) continue;
                if (!Both.TryGetValue(looks[i], out var both) || both == null)
                {
                    both = Both[looks[i]] = new Material(looks[i]) { hideFlags = HideFlags.HideAndDontSave };
                    both.SetFloat(Cull, 0);
                    both.doubleSidedGI = true;
                }
                looks[i] = both;
            }
            renderer.sharedMaterials = looks;
        }
    }

    static string Plain(string name) => Regex.Replace(name, @"( \(\d+\))*$", "").Trim();
}
