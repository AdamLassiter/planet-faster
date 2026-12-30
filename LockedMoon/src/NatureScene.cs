using System;
using System.Collections.Generic;
using SpaceCraft;
using UnityEngine;

namespace LockedMoon;

/// <summary>Fetches the single plants of <see cref="Nature"/> from the game's own models. Each is made a metre high, and has nothing in it that works or that somebody could bump into.</summary>
static class NatureScene
{
    static readonly Dictionary<string, GameObject> Ready = new Dictionary<string, GameObject>();
    static readonly HashSet<string> Missing = new HashSet<string>();
    static Transform _store;

    /// <summary>One more of a plant, or null if the game has none.</summary>
    public static Transform Take(string name, Transform parent)
    {
        var model = Model(name);
        return model == null ? null : UnityEngine.Object.Instantiate(model, parent).transform;
    }

    public static GameObject Model(string name)
    {
        if (Ready.TryGetValue(name, out var model) && model != null) return model;
        if (Missing.Contains(name)) return null;
        try { return Ready[name] = Make(name); }
        catch (Exception e) { Missing.Add(name); Plugin.Log.LogWarning($"No {name}. {e.Message}"); return null; }
    }

    static GameObject Make(string name)
    {
        var (_, from, part) = Array.Find(Nature.All, n => n.name == name);
        var whole = GroupsHandler.GetGroupViaId(from)?.GetAssociatedGameObject() ?? throw new InvalidOperationException($"the game has no {from}");
        var one = Array.Find(whole.GetComponentsInChildren<Transform>(true), t => Plain(t.name) == part && t.GetComponentInChildren<MeshRenderer>(true) != null) ?? throw new InvalidOperationException($"{from} has no {part}");
        if (_store == null)
        {
            _store = new GameObject("LockedMoon nature").transform;
            _store.gameObject.SetActive(false); // nothing in it starts
            UnityEngine.Object.DontDestroyOnLoad(_store.gameObject);
        }
        var model = new GameObject(name).transform;
        model.SetParent(_store, false);
        var look = UnityEngine.Object.Instantiate(one.gameObject, model).transform;
        look.localPosition = Vector3.zero; look.localRotation = one.rotation; look.localScale = one.lossyScale;
        look.gameObject.SetActive(true);
        Strip(look.gameObject);
        var renderers = look.GetComponentsInChildren<MeshRenderer>(true);
        var bounds = Around(renderers, model);
        if (bounds.size.y < 0.001f) throw new InvalidOperationException("it is flat");
        float size = 1 / bounds.size.y;
        look.localScale *= size;
        look.localPosition = -new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) * size;
        return model.gameObject;
    }

    static string Plain(string name) => System.Text.RegularExpressions.Regex.Replace(name, @"( \(\d+\)|\(Clone\))*$", "");

    /// <summary>Leaves only what can be seen.</summary>
    public static void Strip(GameObject model, string keep = null)
    {
        for (int pass = 0; pass < 3; pass++) // some need others
            foreach (var part in model.GetComponentsInChildren<Component>(true))
                if (part != null && !(part is Transform || part is MeshFilter || part is MeshRenderer || part is LODGroup) && (keep == null || part.GetType().Name != keep)) UnityEngine.Object.DestroyImmediate(part);
    }

    /// <summary>From the meshes, because what isn't active has no bounds in the world.</summary>
    static Bounds Around(MeshRenderer[] renderers, Transform root)
    {
        var all = new Bounds(); bool any = false;
        foreach (var renderer in renderers)
        {
            var mesh = renderer.GetComponent<MeshFilter>()?.sharedMesh;
            if (mesh == null) continue;
            var to = root.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
            for (int i = 0; i < 8; i++)
            {
                var at = to.MultiplyPoint3x4(mesh.bounds.center + Vector3.Scale(mesh.bounds.extents, new Vector3(i % 2 * 2 - 1, i / 2 % 2 * 2 - 1, i / 4 * 2 - 1)));
                if (any) all.Encapsulate(at); else { all = new Bounds(at, Vector3.zero); any = true; }
            }
        }
        return all;
    }
}
