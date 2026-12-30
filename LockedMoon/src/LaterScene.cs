using System;
using System.Collections;
using System.Collections.Generic;
using SpaceCraft;
using Unity.Netcode;
using UnityEngine;

namespace LockedMoon;

/// <summary>Builds Lowgate and the regions, and gives each its own air and sound. The same for every player; what has melted follows from the terraformation index.</summary>
class LaterScene : MonoBehaviour
{
    static readonly Dictionary<Later.Skin, Material> Skins = new Dictionary<Later.Skin, Material>();
    readonly HashSet<string> _failed = new HashSet<string>();
    readonly List<Transform> _ice = new List<Transform>();
    readonly List<(Vector3 at, float reach, float pitch)> _trunks = new List<(Vector3, float, float)>();
    /// <summary>What comes or goes with the terraformation index. Plants grow until it has doubled.</summary>
    class Staged { public GameObject Look; public double From, Until; public bool Grows; public Vector3 Full; public float Grown = -1; }
    readonly List<Staged> _staged = new List<Staged>();
    readonly List<(Transform look, float seed)> _breathing = new List<(Transform, float)>();
    readonly List<Transform> _dishes = new List<Transform>();
    readonly List<Vector3> _pipes = new List<Vector3>();
    readonly List<(ParticleSystem steam, double from, float rate)> _steam = new List<(ParticleSystem, double, float)>();
    readonly List<(Renderer look, Vector3 at, float seed, float[] lit)> _lanterns = new List<(Renderer, Vector3, float, float[])>();
    MaterialPropertyBlock _light;
    long _lastTone = -1;
    AudioClip _chime, _tone;
    EnvironmentVolumeVariables _air;
    double _index = -1, _lastBeat = -1;
    float _next;
    int _ringing = -1;
    bool _muted;

    public static void AddTo(Transform world, Material model, WaymarkScene marks, WaymarkScene.Quarry quarry, int layer)
    {
        if (Skins.Count == 0) MakeSkins(model, quarry);
        var all = new GameObject("LockedMoon regions").AddComponent<LaterScene>();
        all.transform.SetParent(world, false);
        foreach (var place in Later.All) all.Build(place, marks, layer);
        all.Try("mine", () => MineScene.AddTo(all.transform, model, marks, Skins[Later.Skin.Rust], layer));
        Plugin.Log.LogInfo($"Built Lowgate and the regions.{(all._failed.Count > 0 ? " Some things are missing." : "")}");
    }

    static void MakeSkins(Material model, WaymarkScene.Quarry quarry)
    {
        void Plates(Later.Skin skin, float r, float g, float b, float smooth)
        {
            var made = Skins[skin] = Sleeper.Plainly(model, new Color(r, g, b), smooth);
            if (HollowScene.Hull != null) { made.SetTexture("_BaseMap", HollowScene.Hull.GetTexture("_BaseMap")); made.SetTextureScale("_BaseMap", Vector2.one); }
        }
        // The plates are rather dark, so the paint on them is bright.
        Plates(Later.Skin.Sheet, 0.95f, 0.95f, 1f, 0.35f); Plates(Later.Skin.Rust, 1.3f, 0.72f, 0.46f, 0.15f); Plates(Later.Skin.Teal, 0.62f, 1.12f, 1.14f, 0.25f);
        Plates(Later.Skin.White, 1.7f, 1.66f, 1.55f, 0.25f); Plates(Later.Skin.Steel, 0.8f, 0.8f, 0.85f, 0.6f); Plates(Later.Skin.Dark, 0.35f, 0.35f, 0.38f, 0.3f);
        // Copies, because the ground's own change colour with it.
        Material Rock(Material from, float r, float g, float b, float smooth) { var made = new Material(from) { hideFlags = HideFlags.HideAndDontSave }; made.SetColor("_BaseColor", new Color(r, g, b)); made.SetFloat("_Smoothness", smooth); return made; }
        Skins[Later.Skin.Concrete] = Rock(World.Soil(model), 0.75f, 0.74f, 0.72f, 0.1f);
        Skins[Later.Skin.Bone] = Rock(World.Stone(model), 1.25f, 1.18f, 1.0f, 0.3f);
        Skins[Later.Skin.Stone] = Rock(World.Stone(model), 0.4f, 0.4f, 0.44f, 0.12f);
        Skins[Later.Skin.Glass] = Sleeper.Plainly(model, new Color(0.035f, 0.05f, 0.055f), 0.96f);
        Skins[Later.Skin.Ice] = quarry?.Cold != null ? quarry.Cold : Sleeper.Plainly(model, new Color(0.6f, 0.78f, 0.88f), 0.85f);
        // Clear ice shows that it is hollow, so what is solid has a surface like the rocks', and only their colour differs.
        Skins[Later.Skin.Sea] = Rock(World.Stone(model), 0.62f, 0.9f, 1.12f, 0.82f);
        Skins[Later.Skin.Sinter] = Rock(World.Soil(model), 1.3f, 1.22f, 1.07f, 0.45f);
        Skins[Later.Skin.Pool] = Sleeper.Plainly(model, new Color(0.05f, 0.36f, 0.42f), 0.97f);
        Skins[Later.Skin.WarmPool] = Sleeper.Plainly(model, new Color(0.5f, 0.24f, 0.05f), 0.97f);
        Skins[Later.Skin.Glow] = AliveScene.Shining();
        Skins[Later.Skin.Flesh] = Sleeper.Skins != null ? Sleeper.Skins : Sleeper.Plainly(model, new Color(0.17f, 0.13f, 0.14f), 0.4f);
    }

    void Try(string what, Action action) { try { action(); } catch (Exception e) { if (_failed.Add(what)) Plugin.Log.LogError($"A {what} is missing. {e}"); } }

    void Build(Later.Place place, WaymarkScene marks, int layer)
    {
        var group = new GameObject(place.Name ?? "Under Lowgate").transform;
        group.SetParent(transform, false);
        foreach (var part in place.Parts) Try(part.Name, () =>
        {
            var made = Sleeper.Solid(group, part.Name, part.Shape, Skins[part.Skin], (float)part.Tile, layer, false, !part.Bare);
            if (part.Skin == Later.Skin.Glow) { var mesh = made.GetComponent<MeshFilter>().sharedMesh; AliveScene.Shade(mesh); _lanterns.Add((made.GetComponent<Renderer>(), mesh.bounds.center, UnityEngine.Random.value * 10, new float[1])); }
            if (part.Square) Wrap(made.GetComponent<MeshFilter>().sharedMesh, (float)part.Tile);
            if (part.Skin == Later.Skin.Sea) { _ice.Add(made); LevelSign.AddTo(made, LevelSign.Disappears, Stages.Loosened); }
            else if (place.Name != null) Far(made, 0.006f); // what is underground is hidden with the mine
            Stage(made, part.From, part.Until); // last, because what is hidden has no size
        });
        var shapes = new List<Mesh>();
        foreach (var (shape, skin, tile) in place.Shapes)
        {
            var one = Sleeper.Solid(group, "Shape", shape, Skins[skin], (float)tile, layer);
            shapes.Add(one.GetComponent<MeshFilter>().sharedMesh);
            Destroy(one.gameObject);
        }
        foreach (var c in place.Copies) Try("copy", () =>
        {
            var one = new GameObject("Copy") { layer = layer };
            one.transform.SetParent(group, false);
            one.transform.SetPositionAndRotation(new Vector3((float)c.X, (float)c.Y, (float)c.Z), Quaternion.Euler(0, (float)c.Turn, 0) * Quaternion.Euler((float)c.Tilt, 0, 0));
            one.transform.localScale = Vector3.one * (float)c.Size;
            one.AddComponent<MeshFilter>().sharedMesh = shapes[c.Shape];
            one.AddComponent<MeshRenderer>().sharedMaterial = Skins[place.Shapes[c.Shape].skin];
            one.AddComponent<MeshCollider>().sharedMesh = shapes[c.Shape];
            Far(one.transform, 0.012f);
            if (c.Until > 0) LevelSign.AddTo(one.transform, LevelSign.Disappears, c.Until);
            Stage(one.transform, c.From, c.Until);
            if (c.Breathes) _breathing.Add((one.transform, 0));
            if (place.Shapes[c.Shape].skin == Later.Skin.Glass) _trunks.Add((one.transform.position, 1.5f + (float)c.Size, Mathf.Clamp(1.25f / Mathf.Pow((float)c.Size, 0.5f), 0.4f, 3)));
        });
        foreach (var prop in place.Props) Try(prop.Model, () =>
        {
            var look = RuinScene.AddModel(group, prop.Model, At(prop.West, prop.North, prop.Up), Quaternion.Euler(0, (float)prop.Turn, 0) * Quaternion.Euler((float)prop.Tilt, 0, 0), Vector3.one * (float)prop.Size);
            if (Nature.Has(prop.Model)) Far(look, 0.02f);
            Stage(look, prop.From, prop.Until, Nature.Has(prop.Model));
            if (prop.Watches) _dishes.Add(look);
        });
        foreach (var vapour in place.Steam) Try("steam", () =>
        {
            float wide = (float)vapour.Size;
            _steam.Add((WonderScene.Cloud(group, "Steam", At(vapour.West, vapour.North, vapour.Up), new Vector3(wide * 1.6f, wide * 1.6f, 0.1f), new Color(0.92f, 0.94f, 0.96f, 0.13f), 0.9f, 6, 3.2f, 0, 40), vapour.From, 3.5f));
        });
        if (place.Name == "The Organ") for (int i = 0; i < 9; i++) _pipes.Add(At(place.West + 16 * Math.Cos(i * 0.4), place.North + 13 + 8 * Math.Sin(i * 0.4), Later.Up(place.West, place.North) + 14));
        foreach (var note in place.Notes) Try("note", () => RuinScene.AddNote(group, note.Log.Id, At(note.Log.West, note.Log.North, note.Up), Quaternion.Euler(0, note.Log.Id.Length * 67 % 360, 0)));
        foreach (var chest in place.Chests) Try("chest", () => RuinScene.AddPrize(group, At(chest.Box.West, chest.Box.North, chest.Up + 0.05), chest.Box, Quaternion.Euler(0, chest.Box.Id * 47 % 360, 0)));
        if (marks == null) return;
        foreach (var board in place.Boards) Try("sign", () => marks.AddBoard(At(board.West, board.North, board.Up), Quaternion.Euler(0, (float)board.Turn, 0), board.Text));
        foreach (var lamp in place.Lamps) Try("lamp", () => marks.AddBulb(At(lamp.West, lamp.North, lamp.Up), lamp.Crew));
    }

    internal static Vector3 At(double west, double north, double up) => new Vector3((float)(Ground.CentreX + north), (float)up, (float)(Ground.CentreZ + west));

    void Stage(Transform look, double from, double until, bool grows = false)
    {
        if (from <= 0 && until <= 0) return;
        look.gameObject.SetActive(false); // until the index is known
        _staged.Add(new Staged { Look = look.gameObject, From = from, Until = until, Grows = grows, Full = look.localScale });
    }

    void ShowStaged(double index)
    {
        foreach (var each in _staged)
        {
            if (each.Look == null) continue;
            bool there = index >= each.From && (each.Until <= 0 || index < each.Until);
            if (each.Look.activeSelf != there) each.Look.SetActive(there);
            if (!there || !each.Grows) continue;
            float grown = (float)Math.Max(0.12, Plants.Grown(each.From, index));
            if (Math.Abs(grown - each.Grown) > 0.01f) { each.Grown = grown; each.Look.transform.localScale = each.Full * grown; }
        }
    }

    static void Far(Transform part, float size)
    {
        if (part.GetComponent<LODGroup>() != null || part.GetComponentInChildren<LODGroup>(true) != null) return;
        var levels = part.gameObject.AddComponent<LODGroup>();
        levels.SetLODs(new[] { new LOD(size, part.GetComponentsInChildren<Renderer>()) });
        levels.RecalculateBounds();
    }

    /// <summary>Lays the picture flat on each side of something square.</summary>
    internal static void Wrap(Mesh mesh, float tile)
    {
        Vector3[] points = mesh.vertices, normals = mesh.normals;
        var uv = new Vector2[points.Length];
        for (int i = 0; i < uv.Length; i++)
        {
            float x = Mathf.Abs(normals[i].x), y = Mathf.Abs(normals[i].y), z = Mathf.Abs(normals[i].z);
            uv[i] = (y >= x && y >= z ? new Vector2(points[i].x, points[i].z) : x >= z ? new Vector2(points[i].z, points[i].y) : new Vector2(points[i].x, points[i].y)) / tile;
        }
        mesh.uv = uv;
        mesh.RecalculateTangents();
    }

    void OnDestroy()
    {
        if (_muted) AudioListener.volume = 1;
        if (_air == null) return;
        _air.lerpValue = 0;
        Destroy(_air, 1);
    }

    void Update()
    {
        try { Watch(); } catch (Exception e) { if (_failed.Add("air")) Plugin.Log.LogError($"The air of the regions failed. {e}"); }
        if (Time.time < _next) return;
        _next = Time.time + 0.5f;
        double index = Sleeper.Index;
        if (index < 0) return;
        if (index >= Stages.Loosened && _ice.Count > 0)
        {
            if (Stages.Watched(_index, Stages.Loosened)) StartCoroutine(Break(_ice.ToArray())); else foreach (var ice in _ice) Destroy(ice.gameObject);
            _ice.Clear();
        }
        ShowStaged(index);
        _index = index;
    }

    /// <summary>What notices somebody.</summary>
    void Notice(Vector3 at, Later.Place around)
    {
        double clock = NetworkManager.Singleton != null ? NetworkManager.Singleton.ServerTime.Time : Time.timeAsDouble;
        foreach (var (look, seed) in _breathing) if (look.gameObject.activeSelf && (look.position - at).sqrMagnitude < 400 * 400) look.localScale = new Vector3(1, 1 + 0.07f * Mathf.Sin((float)(clock % 11 / 11 * 2 * Math.PI)), 1);
        foreach (var (steam, from, rate) in _steam) { var emission = steam.emission; emission.rateOverTime = _index >= from && (steam.transform.position - at).sqrMagnitude < 160 * 160 ? rate : 0; }

        // They come on around whoever walks there, and go off behind.
        if (_light == null) _light = new MaterialPropertyBlock();
        foreach (var (look, place, seed, lit) in _lanterns)
        {
            float far = (place - at).magnitude;
            if (far > 260) continue;
            float want = Mathf.Clamp01((30 - far) / 12), now = lit[0] = Mathf.MoveTowards(lit[0], want, Time.deltaTime * (want > lit[0] ? 1.1f : 0.35f));
            float bright = 0.13f + now * (0.85f + 0.08f * Mathf.Sin(Time.time * 1.3f + seed));
            _light.SetColor("_Color", new Color(0.55f * bright + 0.25f * now, 0.95f * bright, 0.85f * bright, Mathf.Clamp01((250 - far) / 120)));
            look.SetPropertyBlock(_light);
        }

        // They only move while nobody looks.
        if (_index >= Stages.Eye && around != null && around.Name == "The Listeners" && Camera.main != null)
            foreach (var dish in _dishes)
            {
                var to = dish.position - Camera.main.transform.position;
                if (Vector3.Angle(Camera.main.transform.forward, to) < 65) continue;
                to.y = 0;
                dish.rotation = Quaternion.RotateTowards(dish.rotation, Quaternion.LookRotation(-to) * Quaternion.Euler(0, 90, 0), Time.deltaTime * 14);
            }

        // One of the pipes, now and then. The same one for everybody.
        long tone = (long)(clock / 11);
        if (around != null && around.Name == "The Organ" && _pipes.Count > 0 && tone != _lastTone && Ground.Random((int)(tone % 100000), 1, 950) < 0.7) Tone(_pipes[(int)(Ground.Random((int)(tone % 100000), 2, 950) * _pipes.Count)], 0.6f + 0.1f * (int)(5 * Ground.Random((int)(tone % 100000), 3, 950)));
        _lastTone = tone;
    }

    /// <summary>The held sea lets go.</summary>
    IEnumerator Break(Transform[] ice)
    {
        Managers.GetManager<BaseHudHandler>()?.DisplayCursorText(Moon.SeaOpened, 6);
        foreach (var part in ice) part.GetComponent<Collider>().enabled = false;
        for (float t = 0; t < 1; t += Time.deltaTime / 50)
        {
            foreach (var part in ice) part.position = new Vector3(0, -34 * t * t + 0.35f * Mathf.Sin(Time.time * 0.7f) * (1 - t), 0);
            yield return null;
        }
        foreach (var part in ice) Destroy(part.gameObject);
    }

    void Watch()
    {
        var player = Managers.GetManager<PlayersManager>()?.GetActivePlayerController();
        if (player == null || !Managers.GetManager<PlanetLoader>().GetIsLoaded()) return;
        var at = player.transform.position;
        double west = at.z - Ground.CentreZ, north = at.x - Ground.CentreX;

        Later.Place around = null;
        float much = 0;
        foreach (var place in Later.All)
        {
            if (place.Mood == null) continue;
            float t = Mathf.SmoothStep(0, 1, (float)(place.Reach - Math.Sqrt((west - place.West) * (west - place.West) + (north - place.North) * (north - place.North))) / 45);
            if (t > much) { much = t; around = place; }
        }
        if (Mine.Inside(at.x, at.y, at.z)) much = 0;
        // As the moon comes to life, their air becomes more like the rest.
        float strength = MapShade.Shown ? 0 : much * Mathf.Lerp(0.85f, 0.35f, Mathf.InverseLerp((float)Math.Log(Stages.Rain), (float)Math.Log(Stages.Life), (float)Math.Log(Math.Max(1, _index))));
        if (around != null || _air != null && _air.lerpValue > 0)
        {
            if (_air == null) { _air = ScriptableObject.CreateInstance<EnvironmentVolumeVariables>(); _air.id = "LockedMoonRegion"; _air.priority = 5; _air.changeFog = _air.changeFogColor = true; }
            if (around != null) { var m = around.Mood; _air.fogColor = new Color((float)m.R, (float)m.G, (float)m.B); _air.fogStart = (float)m.From; _air.fogEnd = (float)m.To; }
            _air.lerpValue = strength;
            Managers.GetManager<EnvironmentUpdater>()?.SetVolumeData(_air);
        }

        Notice(at, around);

        // Sounds stop at the edge of The Quiet, all but one.
        float hush = around != null && around.Name == "The Quiet" ? much : 0;
        if (hush > 0) { AudioListener.volume = 1 - 0.97f * hush; _muted = true; }
        else if (_muted) { AudioListener.volume = 1; _muted = false; }
        double beat = NetworkManager.Singleton != null ? NetworkManager.Singleton.ServerTime.Time % Eye.BeatSeconds : 0;
        if (hush > 0.6f && Sleeper.Beating) foreach (double b in Eye.Beats) if (_lastBeat >= 0 && _lastBeat < b && beat >= b) Sleeper.Instance.Thump(at + Vector3.down * 2, 0.5f * hush, 60, true);
        _lastBeat = beat;

        if (around == null || around.Name != "The Glass Forest") return;
        int nearest = -1;
        for (int i = 0; i < _trunks.Count; i++)
        {
            float x = _trunks[i].at.x - at.x, z = _trunks[i].at.z - at.z;
            if (x * x + z * z < _trunks[i].reach * _trunks[i].reach) nearest = i;
        }
        // Not each time.
        if (nearest >= 0 && nearest != _ringing && UnityEngine.Random.value < 0.75f) Ring(_trunks[nearest].at + Vector3.up * 2, _trunks[nearest].pitch);
        _ringing = nearest;
    }

    void Ring(Vector3 at, float pitch)
    {
        if (_chime == null)
        {
            const int rate = 22050;
            var wave = new float[rate * 4];
            for (int i = 0; i < wave.Length; i++)
            {
                float t = (float)i / rate, sum = 0;
                // The tones of a struck glass don't fit each other.
                foreach (var (tone, loud, fades) in new[] { (523f, 0.5f, 1.3f), (523f * 2.76f, 0.3f, 2.2f), (523f * 5.4f, 0.14f, 4f), (524.7f, 0.3f, 1.1f) }) sum += loud * Mathf.Sin(2 * Mathf.PI * tone * t) * Mathf.Exp(-t * fades);
                wave[i] = 0.6f * sum * Mathf.Min(1, t * 300) * Mathf.Min(1, (4 - t) * 4);
            }
            _chime = Clip("LockedMoon chime", wave, rate);
        }
        Play(_chime, at, pitch, 60, 0.35f);
    }

    static AudioClip Clip(string name, float[] wave, int rate)
    {
        int position = 0;
        return AudioClip.Create(name, wave.Length, 1, rate, false, data => { for (int i = 0; i < data.Length; i++) data[i] = position < wave.Length ? wave[position++] : 0; }, p => position = p);
    }

    /// <summary>A breath over a very long pipe.</summary>
    void Tone(Vector3 at, float pitch)
    {
        if (_tone == null)
        {
            const int rate = 11025;
            var wave = new float[rate * 7];
            for (int i = 0; i < wave.Length; i++)
            {
                float t = (float)i / rate, sum = 0;
                foreach (var (part, loud) in new[] { (1f, 0.5f), (2f, 0.26f), (3f, 0.2f), (5f, 0.08f), (1.006f, 0.3f) }) sum += loud * Mathf.Sin(2 * Mathf.PI * 62 * part * t);
                wave[i] = 0.55f * sum * Mathf.SmoothStep(0, 1, t / 2.2f) * Mathf.SmoothStep(0, 1, (7 - t) / 3.2f);
            }
            _tone = Clip("LockedMoon pipe", wave, rate);
        }
        Play(_tone, at, pitch, 130, 0.5f);
    }

    void Play(AudioClip clip, Vector3 at, float pitch, float far, float loud)
    {
        var source = new GameObject(clip.name).AddComponent<AudioSource>();
        source.transform.SetParent(transform, false);
        source.transform.position = at;
        source.clip = clip;
        source.pitch = pitch;
        source.spatialBlend = 1;
        source.minDistance = far / 20;
        source.maxDistance = far;
        source.volume = loud;
        source.Play();
        Destroy(source.gameObject, clip.length / pitch);
    }
}
