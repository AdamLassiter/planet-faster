using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace LockedMoon;

/// <summary>Builds the lamps, beacons, signs and rocks. They are the same for every player and mean nothing to the network or the save.</summary>
class WaymarkScene : MonoBehaviour
{
    public const string Name = "LockedMoon waymarks";
    const float PoleHigh = 3.4f, MastHigh = 24, LightReach = 110;
    static readonly Color[] Crews = { Color.white, new Color(1f, 0.93f, 0.8f), new Color(1f, 0.55f, 0.15f), new Color(0.3f, 0.65f, 1f), new Color(0.72f, 0.36f, 1f) };
    static readonly Material[] Glows = new Material[5];
    static Material _metal, _board;

    readonly List<(Vector3 at, int crew)> _lamps = new List<(Vector3, int)>();
    readonly List<(Transform bulb, float offset)> _beacons = new List<(Transform, float)>();
    readonly Light[] _lights = new Light[8]; // the nearest lamps give real light
    readonly List<(Transform ice, Vector3 foot, Vector3 size, double melts)> _melting = new List<(Transform, Vector3, Vector3, double)>();
    float _next, _nextMelt;
    static Material _glass;
    int _groundLayer;

    /// <summary>The shapes and surfaces of Selenea's rocks, noted before the rest of its scene is removed.</summary>
    public class Quarry { public readonly List<Mesh> Shapes = new List<Mesh>(); public readonly HashSet<Mesh> Solid = new HashSet<Mesh>(); public Material Warm, Cold; /// <summary>Boulders with surfaces of their own.</summary>
        public readonly List<(Mesh shape, Material surface)> Boulders = new List<(Mesh, Material)>(); }

    public static Quarry FindRocks(Transform world)
    {
        var quarry = new Quarry();
        foreach (var filter in world.GetComponentsInChildren<MeshFilter>(true))
        {
            var mesh = filter.sharedMesh;
            if (mesh != null && mesh.name.StartsWith("MESH_LOD") && mesh.isReadable && mesh.vertexCount < 1000 && mesh.bounds.size.y > 3.5f && filter.TryGetComponent<MeshRenderer>(out var scan) && scan.sharedMaterial != null
                && (scan.sharedMaterial.name.StartsWith("Material_AS") || scan.sharedMaterial.name.StartsWith("Material_AO")) && !quarry.Boulders.Exists(b => b.shape == mesh)) quarry.Boulders.Add((mesh, scan.sharedMaterial));
            if (mesh == null || !filter.name.StartsWith("ClawRock") && !mesh.name.StartsWith("ClawRock") || !filter.TryGetComponent<MeshRenderer>(out var renderer) || renderer.sharedMaterial == null) continue;
            if (mesh.isReadable || filter.TryGetComponent<MeshCollider>(out var collider) && collider.sharedMesh == mesh) quarry.Solid.Add(mesh); // the engine can only prepare these for collisions
            if (renderer.sharedMaterial.name.StartsWith("ScrapedRocks")) { if (quarry.Warm == null) quarry.Warm = renderer.sharedMaterial; }
            else if (renderer.sharedMaterial.name.StartsWith("Ice") && quarry.Cold == null) quarry.Cold = renderer.sharedMaterial;
            if (mesh.vertexCount > 60 && mesh.vertexCount < 4000 && mesh.subMeshCount == 1 && Mathf.Max(mesh.bounds.size.x, mesh.bounds.size.z) < mesh.bounds.size.y * 1.3f && !quarry.Shapes.Contains(mesh)) quarry.Shapes.Add(mesh);
        }
        quarry.Shapes.Sort((a, b) => string.CompareOrdinal(a.name, b.name)); // the same rocks for every player
        quarry.Boulders.Sort((a, b) => a.shape.vertexCount.CompareTo(b.shape.vertexCount));
        return quarry;
    }

    public static WaymarkScene AddTo(Transform world, Material model, Quarry quarry, int groundLayer)
    {
        if (_metal == null)
        {
            _metal = Sleeper.Plainly(model, new Color(0.3f, 0.3f, 0.32f), 0.4f);
            _glass = Sleeper.Plainly(model, new Color(0.035f, 0.045f, 0.05f), 0.96f);
            _board = Sleeper.Plainly(model, new Color(0.09f, 0.1f, 0.12f), 0.3f);
            var shader = Shader.Find("Sprites/Default"); // always as bright as it is painted, also far away in the dark
            for (int i = 0; i < Glows.Length; i++) Glows[i] = new Material(shader) { hideFlags = HideFlags.HideAndDontSave, color = Color.Lerp(Crews[i], Color.white, 0.25f) };
        }
        var marks = new GameObject(Name).AddComponent<WaymarkScene>();
        marks.transform.SetParent(world, false);
        marks._groundLayer = groundLayer;
        marks.Try("lamps", marks.AddLamps);
        marks.Try("growths", marks.AddGrowths);
        marks.Try("beacons", marks.AddBeacons);
        marks.Try("signs", marks.AddSigns);
        marks.Try("rocks", () => marks.AddRocks(quarry, model));
        return marks;
    }

    void Try(string what, Action action) { try { action(); } catch (Exception e) { Plugin.Log.LogError($"Not all {what} are there. {e}"); } }

    static Vector3 At(double west, double north) => new Vector3((float)(Ground.CentreX + north), (float)Edits.Height(Ground.CentreX + north, Ground.CentreZ + west), (float)(Ground.CentreZ + west));

    Transform Box(Transform parent, Vector3 position, Vector3 size, Quaternion turn, Material material, bool solid)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        if (!solid) Destroy(box.GetComponent<Collider>());
        box.transform.SetParent(parent, false);
        box.transform.SetPositionAndRotation(position, turn);
        box.transform.localScale = size;
        box.GetComponent<MeshRenderer>().sharedMaterial = material;
        return box.transform;
    }

    Transform Bulb(Transform parent, Vector3 position, float size, int crew)
    {
        var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(bulb.GetComponent<Collider>());
        bulb.transform.SetParent(parent, false);
        bulb.transform.position = position;
        bulb.transform.localScale = Vector3.one * size;
        var renderer = bulb.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = Glows[crew];
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return bulb.transform;
    }

    Transform Group(string name)
    {
        var group = new GameObject(name).transform;
        group.SetParent(transform, false);
        return group;
    }

    Transform _lampGroup;

    void AddLamps()
    {
        var group = _lampGroup = Group("Lamps");
        foreach (var lamp in Waymarks.Lamps)
        {
            var moved = Moved.Of("lamp", lamp.West, lamp.North);
            if (moved != null && moved.Gone) continue;
            var foot = At(lamp.West, lamp.North);
            // The dark ones lean.
            var turn = Quaternion.Euler(lamp.Lit ? 0 : 13, (float)(lamp.West * 7 % 360), 0);
            if (moved != null) { foot = moved.At(foot); turn = moved.Turned(turn); }
            AddLamp(foot, turn, lamp.Crew, lamp.Lit);
        }
        for (int i = 0; i < _lights.Length; i++)
        {
            var light = _lights[i] = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(group, false);
            light.type = LightType.Point;
            light.range = 20;
            light.intensity = 9;
            light.shadows = LightShadows.None;
            light.enabled = false;
        }
    }

    public void AddLamp(Vector3 foot, Quaternion turn, int crew, bool lit)
    {
        var group = _lampGroup;
        Box(group, foot + turn * Vector3.up * (PoleHigh / 2 - 0.3f), new Vector3(0.13f, PoleHigh + 0.6f, 0.13f), turn, _metal, true);
        var top = foot + turn * Vector3.up * (PoleHigh + 0.15f);
        Box(group, top + turn * Vector3.up * 0.24f, new Vector3(0.5f, 0.07f, 0.5f), turn, _metal, false);
        if (!lit) { Box(group, top, new Vector3(0.24f, 0.3f, 0.24f), turn, _board, false); return; }
        Bulb(group, top, 0.36f, crew);
        _lamps.Add((top, crew));
    }

    /// <summary>A lamp without a pole.</summary>
    public void AddBulb(Vector3 at, int crew) { Bulb(_lampGroup, at, 0.28f, crew); _lamps.Add((at, crew)); }

    /// <summary>A sign without directions, one board for each line.</summary>
    public void AddBoard(Vector3 foot, Quaternion turn, string text)
    {
        var lines = text.Split('\n');
        float high = 1.9f + lines.Length * 0.5f;
        Box(_lampGroup, foot + turn * Vector3.up * (high / 2 - 0.3f), new Vector3(0.14f, high + 0.6f, 0.14f), turn, _metal, true);
        for (int i = 0; i < lines.Length; i++)
        {
            var middle = foot + turn * Vector3.up * (high - 0.25f - i * 0.5f);
            Box(_lampGroup, middle, new Vector3(3f, 0.42f, 0.2f), turn, _board, true);
            Write(_lampGroup, middle + turn * Vector3.back * 0.11f, turn, lines[i]);
            Write(_lampGroup, middle + turn * Vector3.forward * 0.11f, turn * Quaternion.Euler(0, 180, 0), lines[i]);
        }
    }

    /// <summary>Clusters of small glowing knobs in the caves.</summary>
    void AddGrowths()
    {
        var group = Group("Growths");
        var random = new System.Random(77);
        foreach (var (west, north, up) in Hollows.Growths())
        {
            var at = new Vector3((float)(Ground.CentreX + north), (float)up, (float)(Ground.CentreZ + west));
            for (int i = 0; i < 6; i++) Bulb(group, at + new Vector3((float)random.NextDouble() - 0.5f, ((float)random.NextDouble() - 0.5f) * 1.4f, (float)random.NextDouble() - 0.5f) * 0.9f, 0.07f + 0.17f * (float)random.NextDouble(), 4);
            _lamps.Add((at + Vector3.up * 0.4f, 4));
        }
    }

    void AddBeacons()
    {
        var group = Group("Beacons");
        foreach (var beacon in Waymarks.Beacons)
        {
            var moved = Moved.Of("beacon", beacon.West, beacon.North);
            if (moved != null && moved.Gone) continue;
            int before = group.childCount;
            var foot = At(beacon.West, beacon.North);
            for (int leg = 0; leg < 3; leg++) // three legs that meet at the top
            {
                var out_ = Quaternion.Euler(0, leg * 120, 0) * Vector3.forward;
                Vector3 low = foot + out_ * 2.6f + Vector3.down * 2, high = foot + out_ * 0.25f + Vector3.up * MastHigh;
                Box(group, (low + high) / 2, new Vector3(0.22f, 0.22f, (high - low).magnitude), Quaternion.LookRotation(high - low), _metal, true);
            }
            for (int ring = 1; ring < 5; ring++)
                for (int leg = 0; leg < 3; leg++)
                {
                    float up = ring * MastHigh / 5, wide = Mathf.Lerp(2.4f, 0.25f, up / MastHigh);
                    Vector3 a = foot + Vector3.up * up + Quaternion.Euler(0, leg * 120, 0) * Vector3.forward * wide, b = foot + Vector3.up * up + Quaternion.Euler(0, leg * 120 + 120, 0) * Vector3.forward * wide;
                    Box(group, (a + b) / 2, new Vector3(0.1f, 0.1f, (b - a).magnitude), Quaternion.LookRotation(b - a), _metal, false);
                }
            _beacons.Add((Bulb(group, foot + Vector3.up * (MastHigh + 1), 1.4f, beacon.Crew), _beacons.Count * 0.7f));
            moved?.Since(group, before);
        }
    }

    void AddSigns()
    {
        var group = Group("Signs");
        foreach (var sign in Waymarks.Signs)
        {
            var moved = Moved.Of("sign", sign.West, sign.North);
            if (moved != null && moved.Gone) continue;
            int before = group.childCount;
            var foot = At(sign.West, sign.North);
            float high = 1.9f + sign.Boards.Length * 0.5f;
            Box(group, foot + Vector3.up * (high / 2 - 0.3f), new Vector3(0.14f, high + 0.6f, 0.14f), Quaternion.identity, _metal, true);
            for (int i = 0; i < sign.Boards.Length; i++)
            {
                var board = sign.Boards[i];
                var towards = new Vector3((float)(Ground.CentreX + board.TowardsNorth) - foot.x, 0, (float)(Ground.CentreZ + board.TowardsWest) - foot.z).normalized;
                var face = Vector3.Cross(towards, Vector3.up); // whoever looks this way has the target on the right
                var middle = foot + Vector3.up * (high - 0.25f - i * 0.5f) + towards * 0.75f;
                Box(group, middle, new Vector3(3f, 0.42f, 0.07f), Quaternion.LookRotation(face), _board, true);
                Write(group, middle - face * 0.045f, Quaternion.LookRotation(face), board.Text + "  >");
                Write(group, middle + face * 0.045f, Quaternion.LookRotation(-face), "<  " + board.Text);
            }
            Bulb(group, foot + Vector3.up * (high + 0.1f), 0.22f, 1);
            moved?.Since(group, before);
            var top = foot + Vector3.up * (high + 0.5f);
            _lamps.Add((moved != null ? moved.At(top) : top, 1));
        }
    }

    static void Write(Transform parent, Vector3 position, Quaternion turn, string text)
    {
        var words = new GameObject("Text").AddComponent<TextMeshPro>();
        if (words.font == null)
        {
            var fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            if (fonts.Length > 0) words.font = fonts[0];
        }
        words.transform.SetParent(parent, false);
        words.transform.SetPositionAndRotation(position, turn);
        words.rectTransform.sizeDelta = new Vector2(2.85f, 0.36f);
        words.enableAutoSizing = true;
        words.fontSizeMin = 0.5f;
        words.fontSizeMax = 3.2f;
        words.textWrappingMode = TextWrappingModes.NoWrap;
        words.alignment = TextAlignmentOptions.Center;
        words.color = new Color(0.95f, 0.92f, 0.82f);
        words.text = text;
    }

    void AddRocks(Quarry quarry, Material model)
    {
        if (quarry == null || quarry.Shapes.Count == 0) throw new InvalidOperationException("Selenea has no such rocks");
        Material warm = quarry.Warm ?? quarry.Cold ?? model, cold = quarry.Cold ?? warm;
        var group = Group("Rocks");
        var rocks = World.Rocks;
        foreach (var rock in rocks)
        {
            // The broad ones are boulders; the rest are claws of rock, ice or glass.
            bool boulder = rock.Look == Waymarks.Look.Warm && rock.Wide > 1.1 && quarry.Boulders.Count > 0;
            var (mesh, surface) = boulder ? quarry.Boulders[rock.Kind % quarry.Boulders.Count] : (quarry.Shapes[rock.Kind % quarry.Shapes.Count], rock.Look == Waymarks.Look.Glass ? _glass : rock.Look == Waymarks.Look.Cold ? cold : warm);
            float high = (float)rock.High / mesh.bounds.size.y, wide = boulder ? high : high * (float)rock.Wide;
            var size = new Vector3(wide, high, wide);
            var moved = Moved.Of("rock", rock.Z - Ground.CentreZ, rock.X - Ground.CentreX);
            if (moved != null && moved.Gone) continue;
            var turn = Quaternion.Euler((float)rock.Tilt, (float)rock.Turn, 0);
            // Its lowest middle point stands on the ground.
            var one = Put(group, mesh, surface, quarry.Solid.Contains(mesh), new Vector3((float)rock.X, (float)rock.Y, (float)rock.Z), turn, size);
            moved?.Apply(one);
            if (rock.Melts > 0) LevelSign.AddTo(one, LevelSign.Melts, rock.Melts);
            if (rock.Melts > 0) _melting.Add((one, new Vector3(mesh.bounds.center.x, mesh.bounds.min.y, mesh.bounds.center.z), one.localScale, rock.Melts));
        }
        Plugin.Log.LogInfo($"Set up {_lamps.Count} lamps, {_beacons.Count} beacons and {rocks.Count} rocks of {quarry.Shapes.Count + quarry.Boulders.Count} shapes, {_melting.Count} of ice that will melt.");
    }

    /// <summary>A rock with the middle of its foot at a place.</summary>
    Transform Put(Transform parent, Mesh mesh, Material surface, bool solid, Vector3 foot, Quaternion turn, Vector3 size)
    {
        var one = new GameObject("Rock") { layer = _groundLayer };
        one.transform.SetParent(parent, false);
        one.transform.localScale = size;
        one.transform.SetPositionAndRotation(foot - turn * Vector3.Scale(new Vector3(mesh.bounds.center.x, mesh.bounds.min.y, mesh.bounds.center.z), size), turn);
        one.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = one.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = surface;
        if (solid) one.AddComponent<MeshCollider>().sharedMesh = mesh;
        else
        {
            var body = one.AddComponent<CapsuleCollider>();
            body.center = mesh.bounds.center;
            body.radius = Mathf.Min(mesh.bounds.extents.x, mesh.bounds.extents.z) * 0.85f;
            body.height = mesh.bounds.size.y;
        }
        var levels = one.AddComponent<LODGroup>(); // the small ones aren't drawn far away
        levels.SetLODs(new[] { new LOD(0.008f, new Renderer[] { renderer }) });
        levels.RecalculateBounds();
        return one.transform;
    }

    /// <summary>A rock from the map editor. "Which" is its look, the name of its shape and its number of points, because some share a name. Its size is in metres.</summary>
    public void AddRock(Transform parent, Quarry quarry, string which, Vector3 foot, Quaternion turn, Vector3 size)
    {
        var parts = which.Split('|');
        Material warm = quarry.Warm ?? quarry.Cold, cold = quarry.Cold ?? warm, surface = parts[0] == "Glass" ? _glass : parts[0] == "Cold" ? cold : warm;
        bool Same(Mesh m) => m.name == parts[1] && (parts.Length < 3 || m.vertexCount.ToString() == parts[2]);
        var mesh = quarry.Shapes.Find(Same);
        if (mesh == null) { var boulder = quarry.Boulders.Find(b => Same(b.shape)); mesh = boulder.shape; if (parts[0] == "Warm") surface = boulder.surface; }
        if (mesh == null) throw new InvalidOperationException($"no rock called {parts[1]}");
        Put(parent, mesh, surface, quarry.Solid.Contains(mesh), foot, turn, size / mesh.bounds.size.y);
    }

    /// <summary>Ice shrinks a little with every step of the terraformation.</summary>
    void Melt(double index)
    {
        for (int i = _melting.Count - 1; i >= 0; i--)
        {
            var (ice, foot, size, melts) = _melting[i];
            float left = (float)Formations.Left(melts, index);
            if (left <= 0.02f) { Destroy(ice.gameObject); _melting.RemoveAt(i); }
            else if (Mathf.Abs(ice.localScale.y / size.y - left) > 0.01f) 
            {
                // Its foot stays where it is.
                var now = new Vector3(size.x * (0.4f + 0.6f * left), size.y * left, size.z * (0.4f + 0.6f * left));
                ice.position += ice.rotation * Vector3.Scale(foot, ice.localScale - now);
                ice.localScale = now;
            }
        }
    }

    void Update()
    {
        var camera = Camera.main;
        if (camera == null) return;
        var eye = camera.transform.position;
        foreach (var (bulb, offset) in _beacons)
        {
            // Dark for a moment every three seconds. Far away it is drawn larger, or it would be less than a pixel.
            bool on = (Time.time + offset) % 3 > 0.5f;
            if (bulb.gameObject.activeSelf != on) bulb.gameObject.SetActive(on);
            if (on) bulb.localScale = Vector3.one * Mathf.Clamp(Vector3.Distance(eye, bulb.position) * 0.0055f, 1.4f, 8);
        }
        if (Time.time >= _nextMelt && Sleeper.Index >= 0) { _nextMelt = Time.time + 5; Melt(Sleeper.Index); }
        if (Time.time < _next || _lights[0] == null) return;
        _next = Time.time + 0.4f;
        _lamps.Sort((a, b) => (a.at - eye).sqrMagnitude.CompareTo((b.at - eye).sqrMagnitude));
        for (int i = 0; i < _lights.Length; i++)
        {
            bool on = i < _lamps.Count && (_lamps[i].at - eye).sqrMagnitude < LightReach * LightReach;
            _lights[i].enabled = on;
            if (!on) continue;
            _lights[i].transform.position = _lamps[i].at;
            _lights[i].color = Crews[_lamps[i].crew];
        }
    }
}
