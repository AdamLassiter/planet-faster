using System;
using System.Collections.Generic;
using SpaceCraft;
using Unity.Netcode;
using UnityEngine;

namespace LockedMoon;

/// <summary>What moves: hairs beside the limbs, whirls of dust, motes in the air, insects, and what flies overhead. Only to look at. Nothing here ever touches anybody.</summary>
class AliveScene : MonoBehaviour
{
    readonly List<UnityEngine.Object> _own = new List<UnityEngine.Object>();
    readonly HashSet<string> _failed = new HashSet<string>();
    static Material _shining;
    static double Clock => NetworkManager.Singleton != null ? NetworkManager.Singleton.ServerTime.Time : Time.timeAsDouble;

    public static void AddTo(Transform world, Material model)
    {
        var all = new GameObject("LockedMoon movement").AddComponent<AliveScene>();
        all.transform.SetParent(world, false);
        all._skin = Sleeper.Plainly(model, new Color(0.13f, 0.1f, 0.11f), 0.5f);
        all._wing = Sleeper.Plainly(model, new Color(0.3f, 0.26f, 0.36f), 0.45f);
        all._own.Add(all._skin); all._own.Add(all._wing);
        all.Try("hairs", all.AddHairs);
        all.Try("air", all.AddAir);
        all.Try("gliders", all.AddGliders);
    }

    void Try(string what, Action action) { if (_failed.Contains(what)) return; try { action(); } catch (Exception e) { _failed.Add(what); Plugin.Log.LogError($"The {what} failed. {e}"); } }

    void OnDestroy() { foreach (var each in _own) if (each != null) Destroy(each); }

    /// <summary>A material that needs no light.</summary>
    public static Material Shining() => new Material(_shining != null ? _shining : _shining = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave }) { hideFlags = HideFlags.HideAndDontSave };

    /// <summary>Darker from below, or something that shines would look flat.</summary>
    public static void Shade(Mesh mesh)
    {
        var normals = mesh.normals;
        var colours = new Color[normals.Length];
        for (int i = 0; i < colours.Length; i++) { float much = 0.72f + 0.28f * normals[i].y; colours[i] = new Color(much, much, much, 1); }
        mesh.colors = colours;
    }

    Mesh ToMesh(Shapes.Shape shape)
    {
        var points = new Vector3[shape.Points.Length / 3];
        for (int i = 0; i < points.Length; i++) points[i] = new Vector3(shape.Points[i * 3], shape.Points[i * 3 + 1], shape.Points[i * 3 + 2]);
        var mesh = new Mesh { vertices = points, triangles = shape.Triangles };
        mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
        _own.Add(mesh);
        return mesh;
    }

    void Update()
    {
        double index = Sleeper.Index;
        var player = Managers.GetManager<PlayersManager>()?.GetActivePlayerController();
        if (index < 0 || player == null) return;
        var at = player.transform.position;
        bool under = Mine.Inside(at.x, at.y, at.z);
        Try("hairs", () => MoveHairs(at, index));
        Try("air", () => MoveAir(at, index, under));
        Try("gliders", () => MoveGliders(index));
        Try("insects", () => MoveInsects(at, index, under));
    }

    // ---- Hairs lean towards whoever is near, and shrink away from whoever is too near.
    Material _skin, _wing;
    List<Cover.Item> _hairs;
    Transform[] _hair;
    readonly Mesh[] _tufts = new Mesh[3];
    readonly List<int> _awake = new List<int>();
    float _nextHairs;

    void AddHairs()
    {
        _hairs = Cover.Hairs();
        _hair = new Transform[_hairs.Count];
        for (int i = 0; i < 3; i++) _tufts[i] = ToMesh(Cover.Tuft(i));
    }

    void MoveHairs(Vector3 at, double index)
    {
        if (Time.time > _nextHairs)
        {
            _nextHairs = Time.time + 0.7f;
            _awake.Clear();
            for (int i = 0; i < _hairs.Count; i++)
            {
                var hair = _hairs[i];
                float dx = (float)hair.X - at.x, dz = (float)hair.Z - at.z;
                bool near = dx * dx + dz * dz < 55 * 55 && hair.There(index);
                if (!near) { if (_hair[i] != null) { Destroy(_hair[i].gameObject); _hair[i] = null; } continue; }
                _awake.Add(i);
                if (_hair[i] != null) continue;
                var one = _hair[i] = new GameObject("Hairs").transform;
                one.SetParent(transform, false);
                one.SetPositionAndRotation(new Vector3((float)hair.X, (float)hair.Y, (float)hair.Z), Quaternion.Euler(0, (float)hair.Turn, 0));
                one.localScale = Vector3.one * (float)hair.Size;
                one.gameObject.AddComponent<MeshFilter>().sharedMesh = _tufts[hair.Seed % 3];
                var look = one.gameObject.AddComponent<MeshRenderer>();
                look.sharedMaterial = _skin;
                look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
        foreach (int i in _awake)
        {
            var one = _hair[i];
            var hair = _hairs[i];
            var to = at - one.position; to.y = 0;
            float far = to.magnitude, lean = 34 * Mathf.Clamp01((22 - far) / 14) + 3 * Mathf.Sin(Time.time * 0.8f + hair.Seed);
            var turn = Quaternion.AngleAxis(lean, far > 0.1f ? Vector3.Cross(Vector3.up, to / far) : Vector3.right) * Quaternion.Euler(0, (float)hair.Turn, 0);
            one.rotation = Quaternion.Slerp(one.rotation, turn, Time.deltaTime * 0.9f);
            float high = (float)hair.Size * (far < 2.6f ? 0.12f : 1), now = one.localScale.y;
            one.localScale = Vector3.one * Mathf.MoveTowards(now, high, Time.deltaTime * (high < now ? 3 : 0.22f));
        }
    }

    // ---- The air: grains around the player, by where they are and how far the moon has come.
    ParticleSystem _ash, _glitter, _motes, _pollen;
    readonly ParticleSystem[] _whirls = new ParticleSystem[4];

    void AddAir()
    {
        var size = new Vector3(60, 60, 8);
        _ash = WonderScene.Cloud(transform, "Ash", Vector3.zero, size, new Color(1f, 0.55f, 0.3f, 0.55f), 0.7f, 9, 0.07f, 0, 260);
        _glitter = WonderScene.Cloud(transform, "Glitter", Vector3.zero, size, new Color(0.85f, 0.95f, 1f, 0.8f), 0.12f, 8, 0.05f, 0, 420);
        _motes = WonderScene.Cloud(transform, "Motes", Vector3.zero, size, new Color(0.45f, 1f, 0.85f, 0.75f), 0.22f, 12, 0.11f, 0, 170);
        _pollen = WonderScene.Cloud(transform, "Pollen", Vector3.zero, size, new Color(1f, 0.94f, 0.7f, 0.5f), 0.2f, 12, 0.07f, 0, 240);
        foreach (var cloud in new[] { _ash, _glitter, _motes, _pollen })
        {
            var wander = cloud.noise;
            wander.enabled = true; wander.strength = 0.35f; wander.frequency = 0.25f; wander.quality = ParticleSystemNoiseQuality.Low;
        }
        for (int i = 0; i < _whirls.Length; i++)
        {
            var whirl = _whirls[i] = WonderScene.Cloud(transform, "Whirl", Vector3.zero, new Vector3(1.6f, 1.6f, 0.1f), new Color(0.6f, 0.5f, 0.4f, 0.2f), 4.2f, 3.4f, 3.6f, 0, 110);
            var main = whirl.main; main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var turn = whirl.velocityOverLifetime;
            turn.enabled = true; turn.space = ParticleSystemSimulationSpace.Local;
            turn.x = turn.y = turn.z = new ParticleSystem.MinMaxCurve(0f);
            turn.orbitalX = turn.orbitalZ = new ParticleSystem.MinMaxCurve(0f); turn.orbitalY = new ParticleSystem.MinMaxCurve(3.2f);
            turn.radial = new ParticleSystem.MinMaxCurve(0.45f);
        }
    }

    static float Hat(double v, double from, double to) => Mathf.SmoothStep(0, 1, (float)((v - from) / (to - from)));
    static float Reached(double index, double from, double to) => index <= from ? 0 : Mathf.Clamp01((float)(Math.Log(index / from) / Math.Log(to / from)));

    static void Rate(ParticleSystem cloud, float rate) { var emission = cloud.emission; emission.rateOverTime = rate; }

    void MoveAir(Vector3 at, double index, bool under)
    {
        double west = at.z - Ground.CentreZ;
        float open = under ? 0 : 1, life = Reached(index, Stages.Rain, Stages.Life);
        foreach (var cloud in new[] { _ash, _glitter, _motes, _pollen }) cloud.transform.position = at + Vector3.up * 2;
        Rate(_ash, open * 16 * Hat(west, 500, 1000) * (1 - 0.8f * life));
        Rate(_glitter, open * 34 * Hat(-west, 260, 620) * (1 - 0.7f * life));
        Rate(_motes, open * 9 * Hat(-west, -80, 330) * (0.12f + 0.88f * Reached(index, Stages.FirstStir, Stages.Eye)));
        Rate(_pollen, open * 13 * Reached(index, Stages.Eye, Stages.Life) * (1 - Hat(Math.Abs(west), 500, 900)));

        // Each has its own round over the warm side. Rain ends them.
        double clock = Clock;
        float dry = open * (1 - Reached(index, Stages.Rain, Stages.Rain * 10));
        for (int i = 0; i < _whirls.Length; i++)
        {
            double t = clock / (310 + 47 * i) * 2 * Math.PI + i * 1.7;
            double w = 760 + 520 * Math.Sin(t) + 90 * Math.Sin(t * 5.3), n = 980 * Math.Sin(t * 0.73 + i * 2.1) + 80 * Math.Cos(t * 6.1);
            double x = Ground.CentreX + n, z = Ground.CentreZ + w;
            bool near = (x - at.x) * (x - at.x) + (z - at.z) * (z - at.z) < 420 * 420;
            if (near) _whirls[i].transform.position = new Vector3((float)x, (float)Edits.Height(x, z), (float)z);
            Rate(_whirls[i], near ? 24 * dry * Mathf.Clamp01(1.4f * Mathf.Sin((float)(clock / 41 + i * 1.9)) + 0.5f) : 0);
        }
    }

    // ---- Something large and quiet, high up, always the same way round.
    class Glider { public Transform Body, Left, Right; public double From, Lag, Off, Up; }
    readonly List<Glider> _gliders = new List<Glider>();

    void AddGliders()
    {
        // The body lies along z. Its wings turn around it.
        var line = new double[9][]; var thick = new double[9];
        for (int i = 0; i <= 8; i++) { double t = i / 8.0; line[i] = new[] { 0, 0.14 * Math.Sin(t * Math.PI), 1.7 - 5.4 * t }; thick[i] = 0.42 * Math.Pow(Math.Max(0.0004, 1 - t), 0.8) * Math.Min(1, 0.35 + t * 5); }
        var body = ToMesh(Shapes.Tube(line, thick, 7, 1, 0, 0.55, true));
        Mesh Wing(int side)
        {
            const int along = 7, across = 5;
            var points = new float[(along + 1) * (across + 1) * 2 * 3];
            for (int face = 0; face < 2; face++) for (int i = 0; i <= along; i++) for (int k = 0; k <= across; k++)
            {
                double t = (double)i / along, s = (double)k / across, front = 1.25 - 1.5 * t * t, back = -1.1 - 1.2 * t + 1.7 * t * t * t * 0.4;
                Shapes.Put(points, face * (along + 1) * (across + 1) + i * (across + 1) + k, side * 3.3 * t, (face == 0 ? 0.05 : -0.05) * (1 - t) + 0.3 * t * t, front + (back - front) * s);
            }
            var one = Shapes.Grid(along, across, across + 1, false, side > 0); int half = (along + 1) * (across + 1);
            var both = new List<int>(one);
            for (int i = 0; i < one.Length; i += 3) { both.Add(one[i] + half); both.Add(one[i + 2] + half); both.Add(one[i + 1] + half); }
            return ToMesh(new Shapes.Shape { Points = points, Triangles = both.ToArray() });
        }
        Mesh left = Wing(-1), right = Wing(1);
        for (int i = 0; i < 11; i++)
        {
            double R(int q) => Ground.Random(i, q, 940);
            var glider = new Glider { Lag = (i < 7 ? 5.5 * i : 600 + 8 * (i - 7)) + 3 * R(1), Off = 26 * (R(2) - 0.5), Up = 62 + 26 * R(3), From = i == 0 ? Stages.Eye : Stages.Eye * Math.Pow(Stages.Life / Stages.Eye, R(4)) };
            glider.Body = Part("Glider", transform, body);
            glider.Left = Part("Wing", glider.Body, left); glider.Right = Part("Wing", glider.Body, right);
            glider.Body.localScale = Vector3.one * (1.1f + 0.9f * (float)R(5));
            glider.Body.gameObject.SetActive(false);
            _gliders.Add(glider);
        }
        Transform Part(string name, Transform parent, Mesh mesh)
        {
            var part = new GameObject(name).transform;
            part.SetParent(parent, false);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterial = _wing;
            return part;
        }
    }

    const double RoundSeconds = 640;
    float[] _high; // the ground under their way, which would take too long to ask each time

    static (double west, double north) Way(double time)
    {
        double t = time / RoundSeconds * 2 * Math.PI;
        return (760 * Math.Sin(t) + 130 * Math.Sin(3 * t + 1), 980 * Math.Cos(t) + 170 * Math.Cos(2 * t));
    }

    /// <summary>Where the round goes, by time.</summary>
    Vector3 Round(double time, double off, double up)
    {
        const int n = 160;
        if (_high == null)
        {
            var high = new float[n];
            for (int i = 0; i < n; i++)
            {
                var (w, m) = Way(i * RoundSeconds / n);
                foreach (var (a, b) in new[] { (0, 0), (60, 0), (-60, 0), (0, 60), (0, -60) }) high[i] += (float)Edits.Height(Ground.CentreX + m + a, Ground.CentreZ + w + b) / 5;
            }
            _high = new float[n];
            for (int i = 0; i < n; i++) for (int k = -3; k <= 3; k++) _high[i] += high[(i + k + n) % n] / 7;
        }
        double at = time / RoundSeconds * n, whole = Math.Floor(at);
        int first = (int)(((long)whole % n + n) % n);
        var (west, north) = Way(time);
        return new Vector3((float)(Ground.CentreX + north + off * 0.6), Mathf.Lerp(_high[first], _high[(first + 1) % n], (float)(at - whole)) + (float)(up + 7 * Math.Sin(time / 9 + off)), (float)(Ground.CentreZ + west + off));
    }

    void MoveGliders(double index)
    {
        double clock = Clock;
        foreach (var glider in _gliders)
        {
            bool there = index >= glider.From;
            if (glider.Body.gameObject.activeSelf != there) glider.Body.gameObject.SetActive(there);
            if (!there) continue;
            double time = clock - glider.Lag;
            Vector3 now = Round(time, glider.Off, glider.Up), next = Round(time + 1.5, glider.Off, glider.Up);
            var turn = Quaternion.LookRotation(next - now);
            bool first = (glider.Body.position - now).sqrMagnitude > 900;
            glider.Body.position = first ? now : Vector3.Lerp(glider.Body.position, now, Time.deltaTime * 1.5f);
            glider.Body.rotation = first ? turn : Quaternion.Slerp(glider.Body.rotation, turn, Time.deltaTime * 0.8f);
            // A few beats, then a long glide.
            float beat = Mathf.Clamp01(2 * Mathf.Sin((float)(time / 5.3))) * 24 * Mathf.Sin((float)time * 2.7f) + 5;
            glider.Left.localRotation = Quaternion.Euler(0, 0, -beat); glider.Right.localRotation = Quaternion.Euler(0, 0, beat);
        }
    }

    // ---- The game's own butterflies and bees, once there is something to breathe.
    static readonly string[] Names = { "Butterfly1Hatched", "Butterfly4Hatched", "Butterfly7Hatched", "Butterfly9Hatched", "Butterfly12Hatched", "Butterfly15Hatched", "Bee1Hatched" };
    readonly List<(Transform look, Vector3 home, float seed)> _insects = new List<(Transform, Vector3, float)>();
    List<GameObject> _kinds;
    float _nextInsect;

    void FindInsects()
    {
        _kinds = new List<GameObject>();
        foreach (var insect in Resources.FindObjectsOfTypeAll<FlockChildInsect>())
        {
            if (Array.IndexOf(Names, insect.name) < 0 || insect.gameObject.scene.IsValid() || _kinds.Exists(k => k.name == insect.name)) continue;
            var store = new GameObject("Insects").transform; store.SetParent(transform, false); store.gameObject.SetActive(false); // nothing in it starts
            var model = Instantiate(insect.gameObject, store);
            model.name = insect.name;
            NatureScene.Strip(model, "VATAnimator");
            model.transform.localPosition = Vector3.zero;
            if (model.GetComponentInChildren<MeshRenderer>(true) != null) _kinds.Add(model);
        }
        if (_kinds.Count == 0) Plugin.Log.LogInfo("No butterflies: the game hasn't loaded any.");
    }

    void MoveInsects(Vector3 at, double index, bool under)
    {
        if (index < Stages.Breathable && _insects.Count == 0) return;
        if (_kinds == null) FindInsects();
        if (_kinds.Count == 0) return;
        double west = at.z - Ground.CentreZ;
        int most = under || Math.Abs(west) > 900 ? 0 : 3 + (int)(9 * Reached(index, Stages.Breathable, Stages.Complete));
        if (Time.time > _nextInsect)
        {
            _nextInsect = Time.time + 0.6f;
            for (int i = _insects.Count - 1; i >= 0; i--)
                if ((_insects[i].home - at).sqrMagnitude > 45 * 45 || index < Stages.Breathable || _insects[i].look == null) { if (_insects[i].look != null) Destroy(_insects[i].look.gameObject); _insects.RemoveAt(i); }
            if (_insects.Count < most)
            {
                float a = UnityEngine.Random.value * 6.28f, r = 16 + 22 * UnityEngine.Random.value;
                double x = at.x + r * Math.Cos(a), z = at.z + r * Math.Sin(a);
                // They stay where plants grow.
                if (Cover.Much(Cover.Kind.Grass, z - Ground.CentreZ, x - Ground.CentreX, Deposits.Slope(x, z)) > 0.12)
                {
                    var home = new Vector3((float)x, (float)Edits.Height(x, z) + 1.1f, (float)z);
                    _insects.Add((Instantiate(_kinds[UnityEngine.Random.Range(0, _kinds.Count)], home, Quaternion.identity, transform).transform, home, UnityEngine.Random.value * 100));
                }
            }
        }
        foreach (var (look, home, seed) in _insects)
        {
            float t = Time.time * 0.5f + seed;
            var to = home + new Vector3(3.4f * Mathf.Sin(t * 0.9f) + 1.2f * Mathf.Sin(t * 2.7f), 0.55f * Mathf.Sin(t * 1.9f) + 0.25f * Mathf.Sin(t * 5.1f), 3.4f * Mathf.Cos(t * 0.7f + seed) + 1.2f * Mathf.Cos(t * 3.1f));
            var way = to - look.position;
            look.position = to;
            if (way.sqrMagnitude > 1e-6f) look.rotation = Quaternion.Slerp(look.rotation, Quaternion.LookRotation(way), Time.deltaTime * 5);
        }
    }
}
