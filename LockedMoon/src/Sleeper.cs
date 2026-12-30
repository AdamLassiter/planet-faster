using System.Collections;
using System.Collections.Generic;
using SpaceCraft;
using Unity.Netcode;
using UnityEngine;

namespace LockedMoon;

/// <summary>What changes as the moon is terraformed: limbs that let go, ground that rises, the eye, the size of the safe strip, and Sentinel Corp's messages.
/// Every player's own game works all of this out from the terraformation index, so nothing has to be stored or sent.</summary>
class Sleeper : MonoBehaviour
{
    public static Sleeper Instance;
    /// <summary>The terraformation index, or -1 before it is known.</summary>
    public static double Index => Instance != null ? Instance._index : -1;

    const float SinkSeconds = 45, SinkDepth = 160;
    /// <summary>A player who joins learns the index a moment later than the rest.</summary>
    const float WaitForHost = 6;

    static readonly Color Skin = new Color(0.17f, 0.13f, 0.14f);
    static Material _skin, _rock, _eyeball;
    /// <summary>The sleeper's skin.</summary>
    public static Material Skins { get; private set; }

    readonly Transform[] _limbs = new Transform[Chasms.All.Length], _chunks = new Transform[Chunks.All.Length];
    readonly bool[] _floorIsOut = new bool[Chasms.All.Length];
    readonly bool[] _gone = new bool[Chasms.All.Length];
    Transform _eye, _ball;
    readonly Transform[] _lids = new Transform[2];
    Light _glow;
    AudioClip _rumble;
    int _groundLayer;
    float _next, _loadedAt = -1;
    double _index = -1;
    bool _chunksUp, _failed;
    string _written;

    public static void AddTo(Transform world, Material model, Transform ground, byte[] flesh, byte[] bumps)
    {
        if (_skin == null)
        {
            _skin = Plainly(model, Skin, 0.35f);
            try { if (flesh != null) Clothe(_skin, flesh, bumps); } catch (System.Exception e) { Plugin.Log.LogWarning($"The sleeper's skin is plain. {e}"); }
            _rock = World.Stone(model);
            Skins = _skin;
            _eyeball = Plainly(model, Color.white, 0.85f);
            _eyeball.SetTexture("_BaseMap", Iris());
        }
        var sleeper = new GameObject("LockedMoon sleeper").AddComponent<Sleeper>();
        sleeper.transform.SetParent(world, false);
        sleeper._groundLayer = ground.gameObject.layer;
        // Everything is there until the index is known, so that a player or vehicle on a chunk doesn't fall while the save loads.
        for (int i = 0; i < Chasms.All.Length; i++) sleeper._limbs[i] = sleeper.Add(Chasms.All[i].Name + " limb", Shapes.Limb(Chasms.All[i]), _skin, 14);
        for (int i = 0; i < Chasms.All.Length; i++) LevelSign.AddTo(sleeper._limbs[i], LevelSign.Disappears, Chasms.All[i].Release);
        for (int i = 0; i < Chunks.All.Length; i++)
        {
            var chunk = sleeper._chunks[i] = sleeper.Add("Chunk " + i, Shapes.Chunk(Chunks.All[i]), _rock, 18);
            chunk.position = At(Chunks.All[i]);
        }
        try { sleeper.AddTendrils(); } catch (System.Exception e) { Plugin.Log.LogError($"No tendrils. {e}"); }
        try { sleeper.AddEye(); } catch (System.Exception e) { Plugin.Log.LogError($"No eye. {e}"); }
    }

    static void Clothe(Material skin, byte[] flesh, byte[] bumps)
    {
        skin.SetTexture("_BaseMap", Picture("LockedMoon flesh", flesh, false));
        skin.SetTextureScale("_BaseMap", Vector2.one);
        skin.SetColor("_BaseColor", Color.white);
        skin.SetFloat("_Smoothness", 0.55f); // it is damp
        if (!skin.HasProperty("_BumpMap")) return;
        skin.SetTexture("_BumpMap", Picture("LockedMoon flesh bumps", bumps, true));
        skin.SetTextureScale("_BumpMap", Vector2.one);
        skin.SetFloat("_BumpScale", 1.2f);
        skin.EnableKeyword("_NORMALMAP");

        static Texture2D Picture(string name, byte[] pixels, bool linear)
        {
            var picture = new Texture2D(Flesh.Pixels, Flesh.Pixels, TextureFormat.RGBA32, true, linear) { name = name, wrapMode = TextureWrapMode.Repeat, anisoLevel = 8, hideFlags = HideFlags.HideAndDontSave };
            picture.SetPixelData(pixels, 0);
            picture.Apply(true, true);
            return picture;
        }
    }

    public static Material Plainly(Material model, Color colour, float smoothness)
    {
        var material = new Material(model) { hideFlags = HideFlags.HideAndDontSave };
        material.SetTexture("_BaseMap", null);
        material.SetTexture("_BumpMap", null);
        material.DisableKeyword("_NORMALMAP");
        material.SetColor("_BaseColor", colour);
        material.SetFloat("_Smoothness", smoothness);
        return material;
    }

    static Vector3 At(Chunks.Chunk chunk) => new Vector3((float)chunk.X, (float)chunk.Top, (float)chunk.Z);

    Transform Add(string name, Shapes.Shape shape, Material material, float tile, Transform parent = null)
    {
        return Solid(parent != null ? parent : transform, name, shape, material, tile, _groundLayer, true);
    }

    /// <summary>Something to see and to stand on.</summary>
    public static Transform Solid(Transform parent, string name, Shapes.Shape shape, Material material, float tile, int layer, bool moves = false, bool solid = true)
    {
        var points = new Vector3[shape.Points.Length / 3];
        var uv = new Vector2[points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            points[i] = new Vector3(shape.Points[i * 3], shape.Points[i * 3 + 1], shape.Points[i * 3 + 2]);
            uv[i] = new Vector2(points[i].x + points[i].y * 0.6f, points[i].z + points[i].y * 0.6f) / tile; // with the height, so that steep sides aren't drawn out
        }
        var mesh = new Mesh { name = name, indexFormat = points.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16, vertices = points, uv = uv, triangles = shape.Triangles };
        mesh.RecalculateNormals();
        mesh.RecalculateTangents(); // for the bumps
        mesh.RecalculateBounds();
        var part = new GameObject(name) { layer = layer };
        part.transform.SetParent(parent, false);
        part.AddComponent<MeshFilter>().sharedMesh = mesh;
        part.AddComponent<MeshRenderer>().sharedMaterial = material;
        if (moves) part.AddComponent<Rigidbody>().isKinematic = true;
        if (solid) part.AddComponent<MeshCollider>().sharedMesh = mesh;
        return part.transform;
    }

    void Awake() => Instance = this;
    void OnDestroy() { if (Instance == this) Instance = null; }

    void Update()
    {
        try
        {
            Look();
            if (Time.time < _next) return;
            _next = Time.time + 0.5f;
            Check();
        }
        catch (System.Exception e)
        {
            if (!_failed) Plugin.Log.LogError($"The sleeper failed. {e}");
            _failed = true;
        }
    }

    void Check()
    {
        var units = Managers.GetManager<WorldUnitsHandler>();
        var network = NetworkManager.Singleton;
        if (units == null || network == null || !units.AreUnitsInited(Moon.Id) || !Managers.GetManager<PlanetLoader>().GetIsLoaded()) return;
        if (_loadedAt < 0) _loadedAt = Time.time;
        if (!network.IsServer && _index < 0 && Time.time < _loadedAt + WaitForHost) return;
        var unit = units.GetUnit(DataConfig.WorldUnitType.Terraformation, Moon.Id);
        if (unit == null) return;
        double before = _index;
        _index = unit.GetValue();
        for (int i = 0; i < _limbs.Length; i++)
        {
            if (_gone[i] || _index < Chasms.All[i].Release) continue;
            _gone[i] = true;
            if (Stages.Watched(before, Chasms.All[i].Release)) StartCoroutine(Sink(_limbs[i], Middle(Chasms.All[i])));
            else _limbs[i].gameObject.SetActive(false);
        }
        LetGo(before);
        if (Life.Instance != null && Life.Instance.OreIsOut)
            for (int i = 0; i < _limbs.Length; i++)
            {
                // Nobody can reach under a limb. What lay there can be mined once it has gone.
                if (_floorIsOut[i] || !_gone[i] || _limbs[i].gameObject.activeSelf) continue;
                _floorIsOut[i] = true;
                Life.Instance.LayOut(Chasms.OnTheFloor().FindAll(o => Chasms.OfFloor(o.Id) == i && !Ruins.Taken(o.X, o.Z)));
            }
        if (before < 0 && _index < Stages.Thaw) { foreach (var chunk in _chunks) chunk.gameObject.SetActive(false); foreach (var way in _ways) way.gameObject.SetActive(false); }
        if (!_chunksUp && _index >= Stages.Thaw)
        {
            _chunksUp = true;
            for (int i = 0; i < _chunks.Length; i++) StartCoroutine(Rise(i, Stages.Watched(before, Stages.Thaw)));
        }
        if (_eye != null && !_eye.gameObject.activeSelf && _index >= Stages.Eye) _eye.gameObject.SetActive(true);

        End(before >= 0);
        try { Give(); } catch (System.Exception e) { if (!_giftsFailed) Plugin.Log.LogError($"No gifts. {e}"); _giftsFailed = true; }
        try { Bridge(); } catch (System.Exception e) { if (!_bridgesFailed) Plugin.Log.LogError($"No paths across the chasms. {e}"); _bridgesFailed = true; }
        try { NameArea(); } catch (System.Exception e) { if (!_areasFailed) Plugin.Log.LogError($"No names of places. {e}"); _areasFailed = true; }
        double safe = _outcome != Outcome.None ? Climate.Everywhere : Stages.At(_index).Safe;
        if (safe != Climate.Safe)
        {
            Climate.Safe = safe;
            MapShade.Refresh();
            Life.Instance?.RefreshLight();
        }
        if (network.IsServer && Life.Instance != null && Life.Instance.OreIsOut) Write();
    }

    /// <summary>The game ignores a message that has already arrived, and stores and shares the rest.</summary>
    void Write()
    {
        var stage = Stages.At(_index);
        if (stage.Id == _written || MessagesHandler.Instance == null) return;
        _written = stage.Id;
        foreach (var each in Stages.All)
            if (each.Message != null && each.Start <= stage.Start) MessagesHandler.Instance.AddNewReceivedMessage(Messages.Find(Stages.MessageId(each)));
    }

    readonly bool[] _given = new bool[Gifts.Count];
    readonly HashSet<string> _named = new HashSet<string>();
    bool _giftsFailed, _areasFailed;

    readonly Transform[] _bridges = new Transform[Bridges.All.Length];
    bool _bridgesFailed, _bridgesLooked;

    /// <summary>Lays limbs across the chasms that have been warmed. The Turning takes them away with the rest.</summary>
    void Bridge()
    {
        if (Life.Instance == null || !Life.Instance.OreIsOut) return;
        for (int i = 0; i < _bridges.Length; i++)
        {
            if (_bridges[i] != null || _outcome == Outcome.Turning || !Flags.Has(Bridges.Flag(Bridges.All[i]))) continue;
            _bridges[i] = Add("Path " + i, Bridges.Shape(Bridges.All[i]), _skin, 14);
            if (_bridgesLooked) StartCoroutine(Reach(_bridges[i], Middle(Bridges.All[i].Over), true));
        }
        if (_outcome == Outcome.Turning)
            foreach (var bridge in _bridges) if (bridge != null && bridge.gameObject.activeSelf && !_leaving.Contains(bridge)) { _leaving.Add(bridge); StartCoroutine(Reach(bridge, bridge.GetComponent<MeshRenderer>().bounds.center, false)); }
        _bridgesLooked = true;
    }

    readonly List<Transform> _leaving = new List<Transform>();

    /// <summary>A limb that comes up out of its chasm, or goes back down.</summary>
    IEnumerator Reach(Transform limb, Vector3 middle, bool up)
    {
        if (up) limb.position = Vector3.down * SinkDepth;
        Managers.GetManager<BaseHudHandler>()?.DisplayCursorText(Moon.Tremor, 6);
        var sound = Rumble(middle);
        for (float t = 0; t < 1; t += Time.deltaTime / SinkSeconds)
        {
            limb.position = Vector3.down * SinkDepth * (up ? Mathf.Pow(1 - t, 2) : t * t);
            Shake(middle, 0.5f);
            sound.volume = Mathf.Min(1, 8 * Mathf.Min(t, 1 - t));
            yield return null;
        }
        limb.position = up ? Vector3.zero : Vector3.down * SinkDepth;
        limb.gameObject.SetActive(up);
        Destroy(sound.gameObject);
    }

    /// <summary>Stillglass for each kindness. Pieces that were taken stay taken.</summary>
    void Give()
    {
        if (Life.Instance == null || !Life.Instance.OreIsOut) return;
        for (int i = 0; i < _given.Length; i++)
        {
            if (_given[i] || !Flags.Has(Gifts.Flag(i))) continue;
            _given[i] = true;
            Life.Instance.LayOut(Gifts.At(i));
        }
    }

    /// <summary>Says where a player is, the first time in each session.</summary>
    void NameArea()
    {
        var player = Managers.GetManager<PlayersManager>()?.GetActivePlayerController();
        if (player == null || _named.Count >= 40) return;
        var place = player.transform.position;
        string name = Areas.At(place.z - Ground.CentreZ, place.x - Ground.CentreX, _index, n => Flags.Has(Waters.WetFlag(n)));
        if (name != null && _named.Add(name)) Managers.GetManager<BaseHudHandler>()?.DisplayCursorText(Areas.Text(name), 5);
    }

    Transform[] _free;

    /// <summary>Limbs that nobody has to hold on with any more. Only a look: they can't push anybody.</summary>
    void Wander(double time)
    {
        if (_free == null)
        {
            _free = new Transform[Chasms.Wandering.Length];
            for (int i = 0; i < _free.Length; i++)
            {
                _free[i] = Add(Chasms.Wandering[i].Name, Shapes.Limb(Chasms.Wandering[i]), _skin, 14);
                Destroy(_free[i].GetComponent<MeshCollider>());
            }
        }
        for (int i = 0; i < _free.Length; i++) _free[i].position = Vector3.down * (float)Chasms.Down(i, time);
    }

    Transform _body;
    readonly List<Transform> _tendrils = new List<Transform>(), _ways = new List<Transform>();
    readonly HashSet<int> _loose = new HashSet<int>();

    void AddTendrils()
    {
        var all = Tendrils.Land;
        for (int i = 0; i < all.Count; i++) { var one = Add("Tendril " + i, Tendrils.Shape(all[i], i), _skin, 11); _tendrils.Add(one); Hide(one); LevelSign.AddTo(one, LevelSign.Disappears, all[i].Release); }
        foreach (var shape in Tendrils.Ways())
        {
            var way = Add("Way", shape, _skin, 9);
            way.gameObject.AddComponent<HomemadeTag>().homemadeTag = DataConfig.HomemadeTag.SurfaceTerrain;
            _ways.Add(way);
        }
        Plugin.Log.LogInfo($"Set up {_tendrils.Count} tendrils over the land and {_ways.Count} ways over the West Chasm.");

        static void Hide(Transform one)
        {
            var levels = one.gameObject.AddComponent<LODGroup>();
            levels.SetLODs(new[] { new LOD(0.02f, new Renderer[] { one.GetComponent<MeshRenderer>() }) });
            levels.RecalculateBounds();
        }
    }

    /// <summary>One tendril after the other leaves the land.</summary>
    void LetGo(double before)
    {
        for (int i = 0; i < _tendrils.Count; i++)
        {
            double release = Tendrils.Land[i].Release;
            if (_index < release && _outcome != Outcome.Turning || !_loose.Add(i)) continue;
            if (_outcome == Outcome.Turning || Stages.Watched(before, release)) StartCoroutine(Slip(_tendrils[i])); else _tendrils[i].gameObject.SetActive(false);
        }
        if (_outcome == Outcome.Turning) foreach (var way in _ways) if (way.gameObject.activeSelf && !_leaving.Contains(way)) { _leaving.Add(way); StartCoroutine(Slip(way)); }
    }

    IEnumerator Slip(Transform one)
    {
        for (float t = 0; t < 1; t += Time.deltaTime / 30) { one.position = new Vector3(0.12f * Mathf.Sin(Time.time * 4), -40 * t * t, 0.12f * Mathf.Cos(Time.time * 3)); yield return null; }
        one.gameObject.SetActive(false);
    }

    /// <summary>The ways between the risen pieces reach across once they all are in their places.</summary>
    IEnumerator Join(bool watched)
    {
        if (_outcome == Outcome.Turning || System.Array.Exists(_fallen, f => f)) yield break;
        foreach (var way in _ways) way.gameObject.SetActive(true);
        if (!watched) yield break;
        for (float t = 0; t < 1; t += Time.deltaTime / 20) { foreach (var way in _ways) way.position = Vector3.down * 60 * (1 - t) * (1 - t); yield return null; }
        foreach (var way in _ways) way.position = Vector3.zero;
    }

    /// <summary>Whatever still holds on rises and falls a little.</summary>
    void Breathe(double time)
    {
        for (int i = 0; i < _limbs.Length; i++) if (!_gone[i] && _limbs[i].gameObject.activeSelf) _limbs[i].position = Vector3.up * (float)Wonders.Breath(time + 13 * i, _index, Chasms.All[i].Release);
        for (int i = 0; i < _tendrils.Count; i++)
        {
            if (_loose.Contains(i)) continue;
            float s = 0.12f * Mathf.Sin((float)(time % 3600) * 0.35f + i * 1.7f);
            _tendrils[i].position = new Vector3(s * 0.5f, s, s * 0.5f);
        }
        if (_body != null && _eye.gameObject.activeInHierarchy && _outcome != Outcome.Breaker) _body.localScale = new Vector3(1, 1 + 0.025f * Mathf.Sin((float)(time % 3600) * 0.45f), 1);
    }

    AudioClip _hiss;

    /// <summary>Steam that comes out of the ground.</summary>
    public void Hiss(Vector3 at)
    {
        if (_hiss == null)
        {
            const int rate = 22050;
            var wave = new float[(int)(rate * Wonders.VentSeconds)];
            var random = new System.Random(3);
            float low = 0;
            for (int i = 0; i < wave.Length; i++) { low += 0.35f * ((float)random.NextDouble() * 2 - 1 - low); wave[i] = low * 0.5f * Mathf.Min(1, Mathf.Min(i / (rate * 1.5f), (wave.Length - i) / (rate * 3f))); }
            int position = 0;
            _hiss = AudioClip.Create("LockedMoon steam", wave.Length, 1, rate, false, data => { for (int i = 0; i < data.Length; i++) data[i] = position < wave.Length ? wave[position++] : 0; }, p => position = p);
        }
        var source = new GameObject("LockedMoon steam").AddComponent<AudioSource>();
        source.transform.SetParent(transform, false);
        source.transform.position = at;
        source.clip = _hiss;
        source.spatialBlend = 1;
        source.minDistance = 8;
        source.maxDistance = 220;
        source.volume = 0.6f;
        source.Play();
        Destroy(source.gameObject, (float)Wonders.VentSeconds + 1);
    }

    Outcome _outcome;
    readonly GameObject[] _chunkOre = new GameObject[Chunks.All.Length];
    readonly bool[] _fallen = new bool[Chunks.All.Length];

    /// <summary>Shows an ending when it begins, and what it left when the save is loaded later.</summary>
    void End(bool watched)
    {
        for (int i = 0; i < _chunks.Length; i++)
        {
            if (_fallen[i] || !_chunksUp || !Flags.Has(Ending.FallenFlag(i))) continue;
            _fallen[i] = true;
            StartCoroutine(Fall(i, watched));
        }
        if (_outcome != Outcome.None) return;
        _outcome = Flags.Chosen();
        if (_outcome == Outcome.None) return;
        StartCoroutine(PlayAndClose(_outcome, watched));
    }

    IEnumerator Fall(int number, bool watched)
    {
        var chunk = _chunks[number];
        yield return new WaitForSeconds(watched ? 40 + number * 4 : 0);
        if (_chunkOre[number] != null) Destroy(_chunkOre[number]);
        if (watched)
        {
            var from = chunk.position;
            for (float t = 0; t < 9; t += Time.deltaTime)
            {
                chunk.position = from + Vector3.down * (3 * t * t);
                Shake(from, 0.6f);
                yield return null;
            }
        }
        chunk.gameObject.SetActive(false);
        foreach (var way in _ways) if (way != null) way.gameObject.SetActive(false);
    }

    IEnumerator Play(Outcome outcome, bool watched)
    {
        var eye = Middle(Chasms.All[2]);
        if (watched)
        {
            Managers.GetManager<BaseHudHandler>()?.DisplayCursorText(Moon.Tremor, 6);
            if (outcome == Outcome.Breaker) yield return Strike(eye);
            if (outcome == Outcome.Turning) StartCoroutine(Thrust.Burn(transform, 43));
            var sound = Rumble(Camera.main != null ? Camera.main.transform.position : eye);
            for (float t = 0; t < 1; t += Time.deltaTime / 40)
            {
                sound.volume = Mathf.Min(1, 8 * Mathf.Min(t, 1 - t));
                if (Camera.main != null) Shake(Camera.main.transform.position, 0.5f * (1 - t));
                if (outcome == Outcome.Turning && _eye != null) _eye.position += Vector3.down * Time.deltaTime * 1.5f;
                Climate.Turned = t;
                yield return null;
            }
            Destroy(sound.gameObject);
        }
        Climate.Turned = 1;
        if (outcome == Outcome.Breaker && Ship() != null) Ship().gameObject.SetActive(false);
        if (_eye == null) yield break;
        if (outcome == Outcome.Turning) _eye.gameObject.SetActive(false);
        if (outcome == Outcome.Breaker) { Open(1); _glow.enabled = false; _ball.GetComponent<MeshRenderer>().sharedMaterial = _rock; }
        Life.Instance?.RefreshLight();
    }

    IEnumerator PlayAndClose(Outcome outcome, bool watched)
    {
        yield return Play(outcome, watched);
        if (watched) yield return Closing.Show(outcome);
    }

    Transform Ship() => transform.parent.Find("LockedMoon ruins/Launch frame/RocketMap1");

    /// <summary>The ship leaves its frame and comes down in the East Chasm.</summary>
    IEnumerator Strike(Vector3 target)
    {
        var ship = Ship();
        if (ship == null) yield break;
        var start = ship.position;
        var fire = new GameObject("Fire").AddComponent<Light>();
        fire.transform.SetParent(ship, false);
        fire.transform.localPosition = Vector3.down * 1.2f;
        fire.color = new Color(1f, 0.6f, 0.25f);
        fire.range = 120;
        fire.intensity = 80;
        const float up = 14, down = 7, height = 900;
        for (float t = 0; t < up; t += Time.deltaTime) { ship.position = start + Vector3.up * (height * t * t / up / up); Shake(start, 1); yield return null; }
        var bottom = new Vector3(target.x, Ground.Height(target.x, target.z), target.z);
        ship.rotation = Quaternion.Euler(180, 0, 0);
        for (float t = 0; t < down; t += Time.deltaTime) { ship.position = bottom + Vector3.up * height * (1 - t * t / down / down); yield return null; }
        fire.transform.SetParent(transform, true);
        ship.gameObject.SetActive(false);
        fire.transform.position = bottom + Vector3.up * 40;
        fire.range = 900;
        for (float t = 0; t < 3; t += Time.deltaTime) { fire.intensity = 4000 * (1 - t / 3); Shake(bottom, 1); Open(Mathf.Clamp01(t)); yield return null; }
        Destroy(fire.gameObject);
    }

    AudioClip _thump;

    /// <summary>One beat, like the sleeper's own.</summary>
    public void Thump(Vector3 at, float volume = 1, float reach = 60, bool always = false)
    {
        if (_thump == null)
        {
            const int rate = 22050;
            var wave = new float[rate / 2];
            for (int i = 0; i < wave.Length; i++) { float t = (float)i / rate; wave[i] = Mathf.Sin(2 * Mathf.PI * (48 * t + 1.4f * (1 - Mathf.Exp(-t * 18)))) * Mathf.Exp(-t * 9) * Mathf.Min(1, t * 200); }
            int position = 0;
            _thump = AudioClip.Create("LockedMoon beat", wave.Length, 1, rate, false, data => { for (int i = 0; i < data.Length; i++) data[i] = position < wave.Length ? wave[position++] : 0; }, p => position = p);
        }
        var source = new GameObject("LockedMoon beat").AddComponent<AudioSource>();
        source.transform.SetParent(transform, false);
        source.transform.position = at;
        source.clip = _thump;
        source.ignoreListenerVolume = always;
        source.spatialBlend = 1;
        source.minDistance = reach / 6;
        source.maxDistance = reach * 4;
        source.volume = volume;
        source.Play();
        Destroy(source.gameObject, 1);
    }

    /// <summary>Whether its heart can still be heard.</summary>
    public static bool Beating => Instance != null && Instance._outcome != Outcome.Turning && Instance._outcome != Outcome.Breaker;

    double _lastBeat = -1;

    /// <summary>Heard around the East Chasm, at the same moment by everyone: one, a wait, two, a wait.</summary>
    void HearBeat(double time)
    {
        if (!Beating) return;
        double at = time % Eye.BeatSeconds;
        foreach (double beat in Eye.Beats) if (_lastBeat >= 0 && _lastBeat < beat && at >= beat) Thump(Middle(Chasms.All[2]), 0.8f, 260);
        _lastBeat = at < _lastBeat ? 0 : at;
    }

    static Vector3 Middle(Chasms.Chasm c)
    {
        Chasms.Place(c, 0, 0, out double x, out double z);
        return new Vector3((float)x, Ground.Surface(x, z), (float)z);
    }

    IEnumerator Sink(Transform limb, Vector3 middle)
    {
        Managers.GetManager<BaseHudHandler>()?.DisplayCursorText(Moon.Tremor, 6);
        var sound = Rumble(middle);
        for (float t = 0; t < 1; t += Time.deltaTime / SinkSeconds)
        {
            float shiver = 0.25f * Mathf.Sin(Time.time * 21) * (1 - t);
            limb.position = new Vector3(shiver, -SinkDepth * t * t, shiver);
            Shake(middle, 1 - t * 0.6f);
            sound.volume = Mathf.Min(1, 8 * Mathf.Min(t, 1 - t));
            yield return null;
        }
        limb.gameObject.SetActive(false);
        Destroy(sound.gameObject);
    }

    IEnumerator Rise(int number, bool watched)
    {
        var info = Chunks.All[number];
        var chunk = _chunks[number];
        var end = At(info);
        if (watched)
        {
            chunk.gameObject.SetActive(false);
            yield return new WaitForSeconds(SinkSeconds * 0.8f + number * 6);
            chunk.gameObject.SetActive(true);
            var start = new Vector3(end.x, Ground.Height(end.x, end.z) - 8, end.z);
            for (float t = 0; t < 1; t += Time.deltaTime / (float)Chunks.RiseSeconds)
            {
                chunk.position = Vector3.Lerp(start, end, Mathf.SmoothStep(0, 1, t));
                Shake(chunk.position, 0.3f * (1 - t));
                yield return null;
            }
        }
        chunk.gameObject.SetActive(true);
        chunk.position = end;
        if (number == _chunks.Length - 1) StartCoroutine(Join(watched));
        // Like the ground from now on: it can be built on, and it has ore.
        chunk.gameObject.AddComponent<HomemadeTag>().homemadeTag = DataConfig.HomemadeTag.SurfaceTerrain;
        while (Life.Instance == null || !Life.Instance.OreIsOut) yield return null;
        if (!_fallen[number]) _chunkOre[number] = Life.Instance.LayOut(Chunks.Ore(info));
        if (!_fallen[number] && number == _chunks.Length - 1) RuinScene.AddPrize(_chunkOre[number].transform, end + Vector3.down * 0.05f, Chunks.Prize);
    }

    public static void Shake(Vector3 from, float strength)
    {
        var player = Managers.GetManager<PlayersManager>()?.GetActivePlayerController();
        if (player == null) return;
        float near = 1 - Mathf.Clamp01(Vector3.Distance(player.transform.position, from) / 900);
        if (near > 0.02f) player.GetPlayerCameraShake().SetShaking(0.09f * near * strength, 0.3f, stopPrevious: false);
    }

    AudioSource Rumble(Vector3 at)
    {
        if (_rumble == null)
        {
            const int rate = 22050, seconds = 6;
            var wave = new float[rate * seconds];
            var random = new System.Random(5);
            float slow = 0, slower = 0;
            for (int i = 0; i < wave.Length; i++)
            {
                slow += 0.012f * ((float)random.NextDouble() * 2 - 1 - slow);
                slower += 0.02f * (slow - slower);
                wave[i] = Mathf.Clamp(slower * 22, -1, 1) * Mathf.Min(1, Mathf.Min(i, wave.Length - i) / 4000f);
            }
            int played = 0;
            _rumble = AudioClip.Create("LockedMoon rumble", wave.Length, 1, rate, false, data => { for (int i = 0; i < data.Length; i++) data[i] = wave[played++ % wave.Length]; });
        }
        var source = new GameObject("LockedMoon rumble").AddComponent<AudioSource>();
        source.transform.SetParent(transform, false);
        source.transform.position = at;
        source.clip = _rumble;
        source.loop = true;
        source.volume = 0;
        source.spatialBlend = 1;
        source.minDistance = 120;
        source.maxDistance = 1500;
        source.Play();
        return source;
    }

    void AddEye()
    {
        var chasm = Chasms.All[2];
        var place = Middle(chasm);
        const float radius = (float)Eye.Radius;
        _eye = new GameObject("Eye").transform;
        _eye.SetParent(transform, false);
        _eye.position = new Vector3(place.x, (float)Edits.Height(place.x, place.z) - radius * 0.35f, place.z);
        var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        _ball = ball.transform;
        _ball.SetParent(_eye, false);
        _ball.localScale = Vector3.one * radius * 2;
        ball.GetComponent<MeshRenderer>().sharedMaterial = _eyeball;
        _body = Add("Flesh", Shapes.EyeBody(), _skin, 11, _eye);
        foreach (var shape in Tendrils.AroundEye()) { var limb = Add("Limb at the eye", shape, _skin, 11, _eye); limb.position = Vector3.zero; }
        for (int i = 0; i < 2; i++) _lids[i] = Add("Lid " + i, Shapes.Lid(radius + 0.5, i == 1), _skin, 10, _eye);
        _glow = new GameObject("Glow").AddComponent<Light>();
        _glow.transform.SetParent(_eye, false);
        _glow.transform.localPosition = Vector3.up * (radius + 9);
        _glow.type = LightType.Point;
        _glow.color = new Color(1f, 0.72f, 0.3f);
        _glow.range = 70;
        _glow.enabled = false;
        _eye.gameObject.SetActive(false);
    }

    float _open;

    void Look()
    {
        if (NetworkManager.Singleton == null || _loadedAt < 0) return;
        double time = NetworkManager.Singleton.ServerTime.Time;
        HearBeat(time);
        Breathe(time);
        if (_outcome == Outcome.Waking) Wander(time);
        if (_eye == null || !_eye.gameObject.activeSelf || _outcome == Outcome.Turning || _outcome == Outcome.Breaker) return;
        bool awake = _outcome == Outcome.Waking;
        double turn = 0, tilt = 0;
        float open = awake ? Mathf.MoveTowards(_open, 0.85f, Time.deltaTime * 0.3f) : (float)Eye.Open(time, out turn, out tilt);
        if (Time.time > _nextLook) { _nextLook = Time.time + 1; _knowsUs = awake || Flags.Has(Ending.Beaten); }
        if (_knowsUs && open > 0 && Camera.main != null)
        {
            // It has heard its beat, so it looks at you. The iris is at the top of the ball.
            var towards = Camera.main.transform.position - _ball.position;
            towards.y = Mathf.Max(towards.y, towards.magnitude * 0.55f);
            var look = Quaternion.FromToRotation(Vector3.up, towards.normalized);
            _ball.localRotation = _open == 0 ? look : Quaternion.Slerp(_ball.localRotation, look, Time.deltaTime * 2);
        }
        else if (_open == 0 && open > 0) _ball.localRotation = Quaternion.Euler(0, (float)turn, 0) * Quaternion.Euler((float)tilt, 0, 0);
        if (open != _open) Open(open);
    }

    bool _knowsUs;
    float _nextLook;

    void Open(float open)
    {
        if (_eye == null) return;
        _open = open;
        _lids[0].localRotation = Quaternion.Euler(58 * open, 0, 0);
        _lids[1].localRotation = Quaternion.Euler(-58 * open, 0, 0);
        _glow.enabled = open > 0;
        _glow.intensity = 60 * open;
    }

    /// <summary>The engine's sphere has its texture's upper edge at the top, so rings in it lie around the top.</summary>
    static Texture2D Iris()
    {
        const int width = 512, height = 512;
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, true) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Repeat };
        var pixels = new Color[width * height];
        Color white = new Color(0.62f, 0.56f, 0.47f), inner = new Color(1f, 0.75f, 0.25f), outer = new Color(0.55f, 0.2f, 0.05f);
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float fromTop = 180 * (1 - y / (height - 1f)), streak = Mathf.PerlinNoise(x * 0.11f, fromTop * 0.05f), slit = 4 + 9 * Mathf.Abs(Mathf.Cos(2 * Mathf.PI * x / width));
                pixels[y * width + x] = fromTop < slit ? Color.black : fromTop < 33 ? Color.Lerp(inner, outer, (fromTop - 8) / 25 * 0.7f + streak * 0.4f)
                    : fromTop < 35 ? new Color(0.12f, 0.05f, 0.03f) : Color.Lerp(white, new Color(0.45f, 0.13f, 0.1f), Mathf.Clamp01(streak * 1.6f - 0.7f));
            }
        texture.SetPixels(pixels);
        texture.Apply(true);
        return texture;
    }
}
