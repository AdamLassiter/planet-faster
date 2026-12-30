using System;
using System.Collections;
using System.Collections.Generic;
using SpaceCraft;
using UnityEngine;

namespace LockedMoon;

/// <summary>Roofs of caves, what closes some of them, arches, and the ships that came down. The same for every player; what is open follows from the terraformation index.</summary>
class HollowScene : MonoBehaviour
{
    static Material _hull;
    /// <summary>Metal plates.</summary>
    public static Material Hull => _hull;
    readonly List<(Hollows.Hollow hollow, Transform plug)> _closed = new List<(Hollows.Hollow, Transform)>();
    readonly List<(Light light, float seed)> _failing = new List<(Light, float)>();
    readonly HashSet<string> _failed = new HashSet<string>();
    float _next;
    double _index = -1;

    public static void AddTo(Transform world, Material model, WaymarkScene.Quarry quarry, Material stone, Material soil, int layer)
    {
        if (_hull == null)
        {
            _hull = Sleeper.Plainly(model, Color.white, 0.35f);
            var plates = new Texture2D(512, 512, TextureFormat.RGBA32, true) { name = "LockedMoon plates", wrapMode = TextureWrapMode.Repeat, anisoLevel = 8, hideFlags = HideFlags.HideAndDontSave };
            plates.SetPixelData(World.Plates, 0);
            plates.Apply(true, true);
            _hull.SetTexture("_BaseMap", plates);
            _hull.SetTextureScale("_BaseMap", Vector2.one);
            if (_hull.HasProperty("_Metallic")) _hull.SetFloat("_Metallic", 0.45f);
        }
        var all = new GameObject("LockedMoon hollows").AddComponent<HollowScene>();
        all.transform.SetParent(world, false);
        foreach (var h in Hollows.All)
        {
            if (h.Cave) all.Try("roof", () =>
            {
                var roof = Sleeper.Solid(all.transform, "Roof", Shapes.Roof(h, true), soil, 5, layer);
                roof.gameObject.AddComponent<HomemadeTag>().homemadeTag = DataConfig.HomemadeTag.SurfaceTerrain; // like the ground
                Sleeper.Solid(all.transform, "Ceiling", Shapes.Roof(h, false), stone, 20, layer);
            });
            if (h.Closed != Hollows.Plug.None) all.Try("plug", () => all.Close(h, quarry, stone, layer));
        }
        foreach (var f in Formations.All) if (f.Kind == Formations.Kind.Arch) all.Try("arch", () => Far(Sleeper.Solid(all.transform, "Arch", Formations.Arch(f), stone, 20, layer), 0.01f));
        foreach (var wreck in Wrecks.All) all.Try("wreck", () => all.AddWreck(wreck));
        Plugin.Log.LogInfo($"Set up {Hollows.All.Count} hollows, {all._closed.Count} of them closed, and {Wrecks.All.Length} wrecks.");
    }

    void Try(string what, Action action) { try { action(); } catch (Exception e) { if (_failed.Add(what)) Plugin.Log.LogError($"A {what} is missing. {e}"); } }

    static void Far(Transform part, float size)
    {
        var levels = part.gameObject.AddComponent<LODGroup>();
        levels.SetLODs(new[] { new LOD(size, part.GetComponentsInChildren<Renderer>()) });
        levels.RecalculateBounds();
    }

    static Vector3 Foot(Hollows.Hollow h, int point)
    {
        var (west, north) = h.Points[point];
        return new Vector3((float)(Ground.CentreX + north), (float)h.Floor[point], (float)(Ground.CentreZ + west));
    }

    void Close(Hollows.Hollow h, WaymarkScene.Quarry quarry, Material stone, int layer)
    {
        var skin = Sleeper.Skins;
        var look = h.Closed == Hollows.Plug.Flesh ? skin : h.Closed == Hollows.Plug.Ice && quarry?.Cold != null ? quarry.Cold : stone;
        var plug = Sleeper.Solid(transform, "Plug " + h.Closed, Shapes.Plug(h), look, h.Closed == Hollows.Plug.Flesh ? 12 : 9, layer, true);
        plug.position = Foot(h, h.PlugAt);
        if (h.Closed != Hollows.Plug.Flesh && quarry != null && quarry.Shapes.Count > 0)
        {
            // Loose pieces in front of it.
            var random = new System.Random(600 + h.Number);
            var outside = (Foot(h, Math.Max(0, h.PlugAt - 2)) - plug.position).normalized;
            for (int i = 0; i < 7; i++)
            {
                var mesh = quarry.Shapes[random.Next(quarry.Shapes.Count)];
                var piece = new GameObject("Piece") { layer = layer };
                piece.transform.SetParent(plug, false);
                float size = (1.2f + 2.4f * (float)random.NextDouble()) / mesh.bounds.size.y, side = ((float)random.NextDouble() * 2 - 1) * (float)h.Half[h.PlugAt];
                piece.transform.localPosition = outside * (2.2f + 2.5f * (float)random.NextDouble()) + Vector3.Cross(outside, Vector3.up) * side + Vector3.down * 0.3f;
                piece.transform.localRotation = Quaternion.Euler(random.Next(360), random.Next(360), random.Next(360));
                piece.transform.localScale = Vector3.one * size;
                piece.AddComponent<MeshFilter>().sharedMesh = mesh;
                piece.AddComponent<MeshRenderer>().sharedMaterial = look;
            }
        }
        LevelSign.AddTo(plug, h.Closed == Hollows.Plug.Ice ? LevelSign.Melts : LevelSign.Disappears, h.Opens);
        _closed.Add((h, plug));
    }

    void AddWreck(Wrecks.Wreck wreck)
    {
        var ship = new GameObject(wreck.Name).transform;
        ship.SetParent(transform, false);
        float ground = (float)Edits.Height(Ground.CentreX + wreck.North, Ground.CentreZ + wreck.West);
        ship.SetPositionAndRotation(new Vector3((float)(Ground.CentreX + wreck.North), ground, (float)(Ground.CentreZ + wreck.West)), Quaternion.Euler(0, (float)wreck.Heading, 0));
        // The hull itself is one of the ruins.
        foreach (float along in new[] { -0.36f, 0.22f })
        {
            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(ship, false);
            light.transform.localPosition = along > 0 ? new Vector3((float)Hidden.Camp(wreck).across + 1, 2.6f, (float)Hidden.Camp(wreck).along) : new Vector3(0, 2.6f, wreck.Rooms > 0 ? -38 : -(float)wreck.Length / 2 - 3);
            light.type = LightType.Point;
            light.color = along > 0 ? new Color(1f, 0.85f, 0.62f) : new Color(1f, 0.3f, 0.2f);
            light.range = 13;
            light.intensity = 6;
            light.shadows = LightShadows.None;
            _failing.Add((light, wreck.Number * 3 + along));
        }
    }

    void Update()
    {
        var camera = Camera.main;
        if (camera != null)
            foreach (var (light, seed) in _failing)
            {
                bool near = (light.transform.position - camera.transform.position).sqrMagnitude < 130 * 130;
                light.enabled = near && Mathf.PerlinNoise(Time.time * 2.3f, seed * 7) > 0.33f && Mathf.PerlinNoise(Time.time * 17, seed * 7) > 0.2f;
            }
        if (Time.time < _next) return;
        _next = Time.time + 0.5f;
        double index = Sleeper.Index;
        if (index < 0) return;
        for (int i = _closed.Count - 1; i >= 0; i--)
        {
            var (h, plug) = _closed[i];
            // Ice gets thinner before it is gone.
            if (h.Closed == Hollows.Plug.Ice && index < h.Opens) { float left = 1 - 0.14f * (float)Math.Max(0, 1 - Math.Log(h.Opens / Math.Max(1, index)) / Math.Log(5)); plug.localScale = new Vector3(1, left, 1); }
            if (index < h.Opens) continue;
            _closed.RemoveAt(i);
            if (Stages.Watched(_index, h.Opens)) StartCoroutine(Open(h, plug)); else Destroy(plug.gameObject);
        }
        _index = index;
    }

    IEnumerator Open(Hollows.Hollow h, Transform plug)
    {
        Managers.GetManager<BaseHudHandler>()?.DisplayCursorText(h.Closed == Hollows.Plug.Ice ? Moon.IceOpened : h.Closed == Hollows.Plug.Rocks ? Moon.RocksOpened : Moon.FleshOpened, 6);
        var from = plug.position;
        float seconds = h.Closed == Hollows.Plug.Ice ? 40 : h.Closed == Hollows.Plug.Rocks ? 9 : 25, deep = (float)Hollows.Ceiling(h, h.PlugAt) + 16;
        for (float t = 0; t < 1; t += Time.deltaTime / seconds)
        {
            if (h.Closed == Hollows.Plug.Ice) plug.localScale = new Vector3(1 - 0.5f * t, 0.86f * (1 - t) + 0.01f, 1 - 0.5f * t);
            else
            {
                float shiver = h.Closed == Hollows.Plug.Rocks ? 0.12f * Mathf.Sin(Time.time * 37) : 0.25f * Mathf.Sin(Time.time * 3);
                plug.position = from + new Vector3(shiver, -deep * t * t, shiver);
                Sleeper.Shake(from, 0.7f * (1 - t));
            }
            yield return null;
        }
        Destroy(plug.gameObject);
    }
}
