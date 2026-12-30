using System;
using System.Collections;
using System.Collections.Generic;
using SpaceCraft;
using Unity.Netcode;
using UnityEngine;

namespace LockedMoon;

/// <summary>The tunnels under Lowgate: their walls, what closes them, the dark, and what hangs at their end. The same for every player.</summary>
class MineScene : MonoBehaviour
{
    readonly Transform[] _gates = new Transform[Mine.Gates.Length];
    readonly bool[] _open = new bool[Mine.Gates.Length];
    readonly List<Renderer> _hidden = new List<Renderer>();
    Transform _heart;
    Light _light;
    EnvironmentVolumeVariables _dark;
    double _index = -1, _lastBeat = -1;
    float _next, _nextLook, _depth;
    bool _shown = true, _dry, _failed;

    public static void AddTo(Transform parent, Material model, WaymarkScene marks, Material steel, int layer)
    {
        var mine = new GameObject("LockedMoon mine").AddComponent<MineScene>();
        mine.transform.SetParent(parent, false);
        // Not the cliffs' own surface, which changes colour with the ground outside.
        var rock = new Material(World.Stone(model)) { hideFlags = HideFlags.HideAndDontSave };
        rock.SetColor("_BaseColor", new Color(0.55f, 0.5f, 0.46f));
        var flesh = Sleeper.Skins != null ? Sleeper.Skins : Sleeper.Plainly(model, new Color(0.17f, 0.13f, 0.14f), 0.4f);
        foreach (var piece in World.Tunnels ?? Mine.Walls())
            foreach (bool soft in new[] { false, true })
            {
                var triangles = soft ? piece.Flesh : piece.Rock;
                if (triangles.Length == 0) continue;
                var wall = Sleeper.Solid(mine.transform, soft ? "Flesh" : "Rock", new Shapes.Shape { Points = soft ? piece.Skin : piece.Points, Triangles = triangles }, soft ? flesh : rock, soft ? 9 : 8, layer);
                var mesh = wall.GetComponent<MeshFilter>().sharedMesh;
                LaterScene.Wrap(mesh, soft ? 9 : 8);
                // Its own directions, so that no seams show between the pieces.
                var normals = new Vector3[piece.Normals.Length / 3];
                for (int i = 0; i < normals.Length; i++) normals[i] = new Vector3(piece.Normals[i * 3], piece.Normals[i * 3 + 1], piece.Normals[i * 3 + 2]);
                mesh.normals = normals;
            }
        foreach (var gate in Mine.Gates)
        {
            var at = LaterScene.At(gate.West, gate.North, gate.Up); var turn = Quaternion.LookRotation(new Vector3((float)gate.DirNorth, 0, (float)gate.DirWest));
            if (gate.Steel && Borrowed.Has(Stock.Gate)) { mine._gates[gate.Number] = RuinScene.AddModel(mine.transform, Stock.Gate, at + Vector3.down * 0.4f, turn * Quaternion.Euler(0, 90, 0), Vector3.one * (float)Mine.GateSize); continue; }
            var shape = gate.Steel ? Beams.Door(gate.Half, gate.High) : Mine.Folds(gate.Half, gate.High, 0);
            var door = mine._gates[gate.Number] = Sleeper.Solid(mine.transform, "Gate", shape, gate.Steel ? steel : flesh, 3, layer, true);
            if (gate.Steel) LaterScene.Wrap(door.GetComponent<MeshFilter>().sharedMesh, 3);
            door.SetPositionAndRotation(at, turn);
        }
        foreach (var gate in Mine.Gates) LevelSign.AddTo(mine._gates[gate.Number], gate.Steel ? LevelSign.Unlocks : LevelSign.Disappears, gate.Opens);
        mine._heart = Sleeper.Solid(mine.transform, "Heart", Mine.Heart(), flesh, 5, layer, true);
        mine._heart.position = LaterScene.At(Mine.HeartWest, Mine.HeartNorth, Mine.HeartUp);
        foreach (var strand in Mine.Strands()) Sleeper.Solid(mine.transform, "Strand", strand, flesh, 5, layer);
        mine._light = new GameObject("Heart light").AddComponent<Light>();
        mine._light.transform.SetParent(mine.transform, false);
        mine._light.transform.position = mine._heart.position + Vector3.down * 7.5f;
        mine._light.type = LightType.Point;
        mine._light.color = new Color(1f, 0.33f, 0.27f);
        mine._light.range = 60;
        mine._light.shadows = LightShadows.None;
        mine._hidden.AddRange(mine.GetComponentsInChildren<Renderer>());
        var things = parent.Find("Under Lowgate");
        if (things != null) mine._hidden.AddRange(things.GetComponentsInChildren<Renderer>());
    }

    void OnDestroy()
    {
        if (_dry) Dry(false);
        if (_dark == null) return;
        _dark.lerpValue = 0;
        Destroy(_dark, 1);
    }

    void Dry(bool dry) { _dry = dry; Managers.GetManager<MeteoHandler>()?.SetShouldNotRain(dry); }

    void Update()
    {
        try { Feel(); Beat(); }
        catch (Exception e) { if (!_failed) { _failed = true; Plugin.Log.LogError($"The mine failed. {e}"); } }
        if (Time.time < _next) return;
        _next = Time.time + 0.5f;
        double index = Sleeper.Index;
        if (index < 0) return;
        foreach (var gate in Mine.Gates)
        {
            if (_open[gate.Number] || index < gate.Opens) continue;
            _open[gate.Number] = true;
            if (Stages.Watched(_index, gate.Opens)) StartCoroutine(Open(gate)); else Opened(gate, 1);
        }
        _index = index;
    }

    /// <summary>It is dark and dry in there, whatever it is outside.</summary>
    void Feel()
    {
        var camera = Camera.main;
        if (camera == null) return;
        var at = camera.transform.position;
        if (Time.time >= _nextLook)
        {
            _nextLook = Time.time + 0.2f;
            bool near = !MapShade.Shown && (at - LaterScene.At(-390, -490, 150)).sqrMagnitude < 420 * 420;
            if (near != _shown) { _shown = near; foreach (var one in _hidden) if (one != null) one.enabled = near; }
        }
        float target = MapShade.Shown ? 0 : (float)Mine.Depth(at.x, at.y, at.z);
        // No jump when somebody comes back to life elsewhere, but not slowly either.
        _depth = Mathf.MoveTowards(_depth, target, Time.deltaTime * 2.5f);
        if (_dry != _depth > 0.3f) Dry(_depth > 0.3f);
        if (_depth <= 0 && (_dark == null || _dark.lerpValue <= 0)) return;
        if (_dark == null)
        {
            _dark = ScriptableObject.CreateInstance<EnvironmentVolumeVariables>();
            _dark.id = "LockedMoonMine";
            _dark.priority = 50;
            _dark.changeMainLight = _dark.changeFog = _dark.changeFogColor = _dark.changeEnvironmentLighting = true;
            _dark.mainLightColor = Color.black;
            _dark.mainLightIntensity = 0;
        }
        // Rock is black in the distance, flesh a dark red.
        float soft = Mathf.Clamp01((float)Mine.Softness(at.x, at.y - 1, at.z));
        _dark.fogColor = Color.Lerp(new Color(0.012f, 0.012f, 0.014f), new Color(0.05f, 0.012f, 0.014f), soft);
        _dark.fogStart = 6;
        _dark.fogEnd = Mathf.Lerp(80, 110, soft);
        _dark.skyColor = Color.Lerp(new Color(0.05f, 0.05f, 0.056f), new Color(0.085f, 0.04f, 0.045f), soft);
        _dark.equatorColor = _dark.skyColor * 0.8f;
        _dark.groundColor = _dark.skyColor * 0.6f;
        _dark.lerpValue = _depth;
        Managers.GetManager<EnvironmentUpdater>()?.SetVolumeData(_dark);
    }

    /// <summary>One, a wait, two. At the same moment for everyone, and the same as in the East Chasm.</summary>
    void Beat()
    {
        if (!_shown || NetworkManager.Singleton == null) return;
        double at = NetworkManager.Singleton.ServerTime.Time % Eye.BeatSeconds;
        float push = 0;
        if (Sleeper.Beating)
            foreach (double beat in Eye.Beats)
            {
                double since = at - beat;
                if (since >= 0 && since < 1.2) push = Mathf.Max(push, Mathf.Sin(Mathf.PI * Mathf.Min(1, (float)since * 3.2f + 0.12f)) * Mathf.Exp(-(float)since * 1.4f));
                if (_lastBeat >= 0 && _lastBeat < beat && at >= beat && _open[1]) Sleeper.Instance?.Thump(_heart.position, 0.9f, 70);
            }
        _lastBeat = at;
        _heart.localScale = new Vector3(1 + 0.09f * push, 1 - 0.05f * push, 1 + 0.09f * push);
        _light.intensity = Sleeper.Beating ? 110 + 190 * push : 25;
    }

    void Opened(Mine.Gate gate, float much)
    {
        var door = _gates[gate.Number];
        if (gate.Steel) { door.position = LaterScene.At(gate.West, gate.North, gate.Up - 0.4 + 6.4 * much); return; }
        var folds = Mine.Folds(gate.Half, gate.High, much);
        var mesh = door.GetComponent<MeshFilter>().sharedMesh;
        var points = new Vector3[folds.Points.Length / 3];
        for (int i = 0; i < points.Length; i++) points[i] = new Vector3(folds.Points[i * 3], folds.Points[i * 3 + 1], folds.Points[i * 3 + 2]);
        mesh.vertices = points;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        if (much >= 1) door.GetComponent<Collider>().enabled = false; // what is left of it lies against the walls
    }

    IEnumerator Open(Mine.Gate gate)
    {
        Managers.GetManager<BaseHudHandler>()?.DisplayCursorText(gate.Steel ? Moon.DoorOpened : Moon.FoldsOpened, 6);
        float seconds = gate.Steel ? 9 : 16;
        for (float t = 0; t < 1; t += Time.deltaTime / seconds)
        {
            Opened(gate, gate.Steel ? t : 0.99f * t * t * (3 - 2 * t));
            yield return null;
        }
        Opened(gate, 1);
    }
}
