using System;
using System.Collections.Generic;
using SpaceCraft;
using Unity.Netcode;
using UnityEngine;

namespace LockedMoon;

/// <summary>Lava, liquid nitrogen, steam, lights in the sky, and the colour of the ground. The same for every player, from the terraformation index and the shared time.</summary>
class WonderScene : MonoBehaviour
{
    static Texture2D _lava, _crust, _nitrogen, _soft;
    const int Cells = 24;
    const float Tile = 26;

    class Sheet { public Pools.Pool Pool; public Transform At; public Mesh Mesh; public MeshRenderer Look; public MeshCollider Solid; public Light Glow; public ParticleSystem Mist; public Vector2[] Uv, Moved; }

    readonly List<Sheet> _sheets = new List<Sheet>();
    readonly List<ParticleSystem> _vents = new List<ParticleSystem>();
    readonly List<UnityEngine.Object> _own = new List<UnityEngine.Object>();
    readonly HashSet<string> _failed = new HashSet<string>();
    static Material _steam;
    Material _crustLook;
    float _nextSlow, _nextFlow, _nextHurt, _nextText;
    Mesh _aurora;
    MeshRenderer _auroraLook;
    Vector3[] _curtain;
    Color[] _colours;

    public static void AddTo(Transform world, Material model)
    {
        var all = new GameObject("LockedMoon wonders").AddComponent<WonderScene>();
        all.transform.SetParent(world, false);
        all.Try("steam", all.AddVents);
        all.Try("lava", () => all.AddPools(model));
        all.Try("lights in the sky", all.AddAurora);
    }

    void Try(string what, Action action) { try { action(); } catch (Exception e) { if (_failed.Add(what)) Plugin.Log.LogError($"The {what} failed. {e}"); } }

    static Texture2D Picture(string name, byte[] pixels)
    {
        int n = (int)Math.Sqrt(pixels.Length / 4);
        var picture = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Repeat, anisoLevel = 4, hideFlags = HideFlags.HideAndDontSave };
        picture.SetPixelData(pixels, 0);
        picture.Apply(true, true);
        return picture;
    }

    /// <summary>A material that is as bright as it is painted, also in the dark.</summary>
    Material Bright(Texture2D picture)
    {
        var material = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave, mainTexture = picture };
        _own.Add(material);
        return material;
    }

    static Material Steam()
    {
        if (_soft == null)
        {
            const int n = 64;
            var pixels = new byte[n * n * 4];
            for (int i = 0; i < n * n; i++)
            {
                float x = (i % n + 0.5f) / n * 2 - 1, y = (i / n + 0.5f) / n * 2 - 1;
                pixels[i * 4] = pixels[i * 4 + 1] = pixels[i * 4 + 2] = 255;
                pixels[i * 4 + 3] = (byte)(255 * Mathf.Pow(Mathf.Clamp01(1 - Mathf.Sqrt(x * x + y * y)), 1.6f));
            }
            _soft = Picture("LockedMoon steam", pixels);
        }
        return _steam != null ? _steam : _steam = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave, mainTexture = _soft };
    }

    ParticleSystem Cloud(string name, Vector3 at, Vector3 size, Color colour, float speed, float life, float grain, float rate, int most) => Cloud(transform, name, at, size, colour, speed, life, grain, rate, most);

    internal static ParticleSystem Cloud(Transform parent, string name, Vector3 at, Vector3 size, Color colour, float speed, float life, float grain, float rate, int most)
    {
        var go = new GameObject(name);
        go.SetActive(false); // it begins once everything is set
        go.transform.SetParent(parent, false);
        go.transform.position = at;
        var cloud = go.AddComponent<ParticleSystem>();
        var main = cloud.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life * 1.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.7f, speed * 1.3f);
        main.startSize = new ParticleSystem.MinMaxCurve(grain * 0.6f, grain * 1.3f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
        main.startColor = colour;
        main.maxParticles = most;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = cloud.emission;
        emission.rateOverTime = rate;
        var shape = cloud.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = size;
        shape.rotation = new Vector3(-90, 0, 0); // upwards
        var grow = cloud.sizeOverLifetime;
        grow.enabled = true;
        grow.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0.35f, 1, 1));
        var fade = cloud.colorOverLifetime;
        fade.enabled = true;
        fade.color = new Gradient { colorKeys = new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, alphaKeys = new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.2f), new GradientAlphaKey(0, 1) } };
        var look = go.GetComponent<ParticleSystemRenderer>();
        look.sharedMaterial = Steam();
        look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.SetActive(true);
        return cloud;
    }

    void AddVents()
    {
        foreach (var vent in World.Vents)
        {
            var at = new Vector3((float)(Ground.CentreX + vent.North), (float)vent.Y - 0.3f, (float)(Ground.CentreZ + vent.West));
            var cloud = Cloud("Steam", at, new Vector3(1.6f, 1.6f, 0.1f), new Color(0.86f, 0.9f, 0.95f, 0.34f), 13, 3.6f, 7, 0, 160);
            cloud.Stop();
            _vents.Add(cloud);
        }
    }

    void AddPools(Material model)
    {
        if (_lava == null) { _lava = Picture("LockedMoon lava", Wonders.Surface(true, false)); _crust = Picture("LockedMoon crust", Wonders.Surface(true, true)); _nitrogen = Picture("LockedMoon nitrogen", Wonders.Surface(false, true)); }
        _crustLook = Sleeper.Plainly(model, Color.white, 0.3f);
        _crustLook.SetTexture("_BaseMap", _crust);
        _crustLook.SetTextureScale("_BaseMap", Vector2.one);
        _own.Add(_crustLook);
        Pools.Fit();
        foreach (var pool in Pools.All)
        {
            var points = new Vector3[(Cells + 1) * (Cells + 1)];
            var uv = new Vector2[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = new Vector3((float)pool.HalfNorth * (2f * (i % (Cells + 1)) / Cells - 1), 0, (float)pool.HalfWest * (2f * (i / (Cells + 1)) / Cells - 1));
                uv[i] = new Vector2(points[i].x, points[i].z) / Tile;
            }
            var mesh = new Mesh { name = pool.Name, vertices = points, uv = uv, triangles = Shapes.Grid(Cells, Cells, Cells + 1, true, false) };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (mesh.normals[0].y < 0) { mesh.triangles = Shapes.Grid(Cells, Cells, Cells + 1, false, false); mesh.RecalculateNormals(); }
            mesh.MarkDynamic();
            _own.Add(mesh);
            var at = new GameObject(pool.Name).transform;
            at.SetParent(transform, false);
            at.position = new Vector3((float)(Ground.CentreX + pool.North), (float)pool.Level, (float)(Ground.CentreZ + pool.West));
            at.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var sheet = new Sheet { Pool = pool, At = at, Mesh = mesh, Look = at.gameObject.AddComponent<MeshRenderer>(), Uv = uv, Moved = new Vector2[uv.Length] };
            sheet.Look.sharedMaterial = Bright(pool.Hot ? _lava : _nitrogen);
            sheet.Look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (pool.Hot) { sheet.Solid = at.gameObject.AddComponent<MeshCollider>(); sheet.Solid.sharedMesh = mesh; sheet.Solid.enabled = false; }
            var glow = sheet.Glow = new GameObject("Glow").AddComponent<Light>();
            glow.transform.SetParent(at, false);
            glow.transform.localPosition = Vector3.up * 14;
            glow.type = LightType.Point;
            glow.color = pool.Hot ? new Color(1f, 0.38f, 0.1f) : new Color(0.45f, 0.75f, 1f);
            glow.range = 95;
            glow.shadows = LightShadows.None;
            var size = new Vector3((float)pool.HalfNorth * 1.3f, (float)pool.HalfWest * 1.3f, 0.5f);
            sheet.Mist = pool.Hot ? Cloud("Embers", at.position + Vector3.up, size, new Color(1f, 0.55f, 0.15f, 0.9f), 5, 6, 0.45f, 22, 140) : Cloud("Mist", at.position + Vector3.up, size, new Color(0.8f, 0.92f, 1f, 0.13f), 0.6f, 11, 24, 7, 90);
            sheet.Mist.transform.SetParent(at, true);
            at.gameObject.SetActive(false); // until the index is known
            _sheets.Add(sheet);
        }
    }

    const int Folds = 3, Columns = 70;

    void AddAurora()
    {
        int each = (Columns + 1) * 3;
        _curtain = new Vector3[Folds * each];
        _colours = new Color[_curtain.Length];
        var uv = new Vector2[_curtain.Length];
        for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(0.5f, 0.5f); // the middle of a white picture
        var triangles = new List<int>();
        for (int f = 0; f < Folds; f++)
            for (int c = 0; c < Columns; c++)
                for (int r = 0; r < 2; r++)
                {
                    int a = f * each + c * 3 + r, b = a + 3;
                    triangles.AddRange(new[] { a, a + 1, b + 1, a, b + 1, b });
                }
        Drape(0, 0);
        _aurora = new Mesh { name = "Aurora", vertices = _curtain, colors = _colours, uv = uv, triangles = triangles.ToArray() };
        _aurora.bounds = new Bounds(Vector3.zero, Vector3.one * 9000);
        _aurora.MarkDynamic();
        _own.Add(_aurora);
        var sky = new GameObject("Lights in the sky");
        sky.transform.SetParent(transform, false);
        sky.AddComponent<MeshFilter>().sharedMesh = _aurora;
        _auroraLook = sky.AddComponent<MeshRenderer>();
        _auroraLook.sharedMaterial = Bright(Texture2D.whiteTexture);
        _auroraLook.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _auroraLook.enabled = false;
    }

    void Drape(float time, float strength)
    {
        for (int f = 0, i = 0; f < Folds; f++)
            for (int c = 0; c <= Columns; c++)
            {
                float t = (float)c / Columns, wave = Mathf.Sin(t * 9 + time * 0.05f + f * 2) * 130 + Mathf.Sin(t * 23 - time * 0.11f + f) * 45;
                float bright = strength * Mathf.Sin(Mathf.PI * t) * (0.35f + 0.65f * Mathf.PerlinNoise(t * 11 + f * 9, time * 0.07f + f * 3));
                var foot = new Vector3(Ground.CentreX + (t - 0.5f) * 3400, 560 + 40 * Mathf.Sin(t * 6 + time * 0.04f), Ground.CentreZ - 700 - f * 330 + wave);
                for (int r = 0; r < 3; r++, i++)
                {
                    _curtain[i] = foot + new Vector3(0, r == 0 ? 0 : r == 1 ? 90 : 420, r * 35);
                    _colours[i] = r == 0 ? new Color(0.2f, 1f, 0.6f, 0) : r == 1 ? new Color(0.25f, 1f, 0.65f, 0.34f * bright) : new Color(0.55f, 0.2f, 0.9f, 0);
                }
            }
    }

    void OnDestroy() { foreach (var each in _own) if (each != null) Destroy(each); }

    void Update()
    {
        double index = Sleeper.Index;
        var camera = Camera.main;
        if (index < 0 || camera == null || NetworkManager.Singleton == null) return;
        double time = NetworkManager.Singleton.ServerTime.Time;
        if (Time.time >= _nextFlow) { _nextFlow = Time.time + 0.06f; Try("lava", () => Flow(camera.transform.position, (float)(time % 36000), index)); Try("lights in the sky", () => Wave((float)(time % 36000), index, camera.transform.position)); }
        if (Time.time >= _nextHurt) { _nextHurt = Time.time + 0.5f; Try("danger of the pools", () => Hurt(index)); }
        if (Time.time < _nextSlow) return;
        _nextSlow = Time.time + 1;
        Try("steam", () => Blow(camera.transform.position, time, index));
        Try("colour of the ground", () => World.Tint(Wonders.Colour(index)));
    }

    void Flow(Vector3 eye, float time, double index)
    {
        foreach (var sheet in _sheets)
        {
            float gone = (float)Pools.Gone(sheet.Pool, index);
            // Until its chasm is open, there is a limb in the way of seeing it.
            bool there = sheet.Pool.Hot ? index >= Stages.Thaw * 0.9 : gone < 1 && (sheet.Pool != Pools.All[2] || index >= Stages.Eye * 0.9);
            if (sheet.At.gameObject.activeSelf != there) sheet.At.gameObject.SetActive(there);
            if (!there) continue;
            var place = sheet.At.position;
            place.y = (float)Pools.Surface(sheet.Pool, index);
            sheet.At.position = place;
            bool hard = sheet.Pool.Hot && gone >= 1;
            if (hard && !sheet.Solid.enabled)
            {
                sheet.Solid.enabled = true;
                sheet.Look.sharedMaterial = _crustLook;
                sheet.Mesh.uv = sheet.Uv;
                sheet.Glow.enabled = false;
                sheet.Mist.Stop();
            }
            if (hard || (eye - place).sqrMagnitude > 700 * 700) continue;
            for (int i = 0; i < sheet.Uv.Length; i++)
            {
                var p = sheet.Uv[i];
                sheet.Moved[i] = p + new Vector2(0.05f * Mathf.Sin(p.y * 5 + time * 0.23f) + time * 0.006f, 0.05f * Mathf.Sin(p.x * 4 - time * 0.19f));
            }
            sheet.Mesh.uv = sheet.Moved;
            float beat = 0.85f + 0.15f * Mathf.Sin(time * 0.9f);
            sheet.Look.sharedMaterial.color = sheet.Pool.Hot ? Color.Lerp(Color.white, new Color(0.45f, 0.28f, 0.26f), gone) * new Color(beat, beat, beat, 1) : new Color(1, 1, 1, Mathf.Lerp(1, 0.6f, gone));
            sheet.Glow.intensity = (sheet.Pool.Hot ? 95 : 30) * beat * (1 - gone);
        }
    }

    void Wave(float time, double index, Vector3 eye)
    {
        if (_auroraLook == null) return;
        // Seen from the twilight and the dark. By day the sky is too bright, and it isn't on the map.
        float strength = MapShade.Shown || Climate.Turned > 0.5f ? 0 : (float)Wonders.Aurora(index) * Mathf.Clamp01((260 - (eye.z - Ground.CentreZ)) / 420);
        _auroraLook.enabled = strength > 0.01f;
        if (!_auroraLook.enabled) return;
        Drape(time, strength);
        _aurora.vertices = _curtain;
        _aurora.colors = _colours;
    }

    void Blow(Vector3 eye, double time, double index)
    {
        for (int i = 0; i < _vents.Count; i++)
        {
            double strength = (_vents[i].transform.position - eye).sqrMagnitude < 900 * 900 ? Wonders.Steam(i, time, index) : 0;
            var emission = _vents[i].emission;
            emission.rateOverTime = 34 * (float)strength;
            if (strength > 0 && !_vents[i].isPlaying) { _vents[i].Play(); Sleeper.Instance?.Hiss(_vents[i].transform.position); }
            else if (strength <= 0 && _vents[i].isEmitting) _vents[i].Stop();
        }
    }

    void Hurt(double index)
    {
        var player = Managers.GetManager<PlayersManager>()?.GetActivePlayerController();
        if (player == null || !Managers.GetManager<PlanetLoader>().GetIsLoaded()) return;
        var p = player.transform.position;
        foreach (var sheet in _sheets)
        {
            if (!sheet.At.gameObject.activeSelf || !Pools.Hurts(sheet.Pool, p.x, p.y, p.z, index)) continue;
            var gauges = player.GetPlayerGaugesHandler();
            if (gauges.GetPlayerHealthValue() > 0) gauges.AddHealth(sheet.Pool.Hot ? -9 : -7);
            if (Time.time < _nextText) return;
            _nextText = Time.time + 8;
            Managers.GetManager<BaseHudHandler>()?.DisplayCursorText(sheet.Pool.Hot ? Moon.LavaText : Moon.NitrogenText, 4);
            return;
        }
    }
}
