using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using SpaceCraft;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LockedMoon;

/// <summary>Builds the moon's scene. It loads the game's own Selenea scene, keeps its sky, borders and one piece of ground,
/// takes everything else out before it starts, and gives the ground our shape.</summary>
static class World
{
    static readonly HashSet<string> Kept = new HashSet<string>
    {
        "Planets", "Limits", "WorldPlanetUndergroundLayers", "Terrains", "OreVeins", "OnlyOnMap", "Probe Meshes", "Asteroids", Plain.Name, WaterScene.Name,
    };
    /// <summary>Worked out together with the ground.</summary>
    public static List<Waymarks.Rock> Rocks = new List<Waymarks.Rock>();
    public static List<Wonders.Vent> Vents = new List<Wonders.Vent>();
    public static byte[] Plates;
    static byte[] _flesh, _bumps;
    static TerrainLayer[] _layers = new TerrainLayer[0];
    static Color[] _plainColours;
    static Material _stone, _soil;
    static float[,] _heights; // only while building: these are large
    static float[,,] _textures;
    /// <summary>The walls of the mine.</summary>
    public static List<Mine.Piece> Tunnels;
    static List<(int i, int j)> _holes;
    static TerrainData _ground;
    const int Textures = 3;

    public static IEnumerator Build()
    {
        var time = Stopwatch.StartNew();
        var task = Task.Run(() => { _ = Ruins.Sites; _ = Bridges.All; _ = Tendrils.Land; _heights = Ground.Heights(); _textures = Ground.Textures(_heights, Textures); Rocks = Waymarks.Rocks(); Vents = Wonders.Vents(); _ = Later.All; _holes = Mine.Holes(); if (Plates == null) Plates = Wrecks.Plates(); });
        var skin = Task.Run(() => { if (_flesh == null) { Flesh.Make(out var colours, out var bumps); _bumps = bumps; _flesh = colours; } });
        var tunnels = Task.Run(() => { if (Tunnels == null) Tunnels = Mine.Walls(); });
        while (!task.IsCompleted || !skin.IsCompleted || !tunnels.IsCompleted) yield return null;
        task.GetAwaiter().GetResult(); // throws what went wrong there
        if (skin.IsFaulted) Plugin.Log.LogWarning($"The sleeper's skin is plain. {skin.Exception}");

        var borrowing = Borrowed.Fetch();
        while (borrowing.MoveNext()) yield return borrowing.Current;
        string modelScene = "Planet-" + Moon.ModelId;
        GameObject world = null;
        System.Exception error = null;
        // This runs after Awake but before Start, so what is removed here never does anything.
        void Loaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != modelScene) return;
            SceneManager.sceneLoaded -= Loaded;
            try { world = TakeOver(scene); }
            catch (System.Exception e) { error = e; }
        }
        SceneManager.sceneLoaded += Loaded;
        var loading = SceneManager.LoadSceneAsync(modelScene, LoadSceneMode.Additive);
        if (loading == null) { SceneManager.sceneLoaded -= Loaded; throw new System.InvalidOperationException($"no scene {modelScene}"); }
        while (!loading.isDone) yield return null;
        Borrowed.Clear();
        if (error != null) throw error;
        if (world == null) throw new System.InvalidOperationException($"{modelScene} loaded without its world");

        var unloading = SceneManager.UnloadSceneAsync(modelScene);
        while (unloading != null && !unloading.isDone) yield return null;
        Plugin.Log.LogInfo($"Built the moon in {time.Elapsed.TotalSeconds:0.0} s.");
    }

    static GameObject TakeOver(Scene model)
    {
        GameObject world = null;
        foreach (var root in model.GetRootGameObjects()) if (root.name == "World") world = root;
        if (world == null) throw new System.InvalidOperationException("no World object");

        Material plain = null;
        foreach (var renderer in Part(world, "Always_Visibles").GetComponentsInChildren<MeshRenderer>(true)) if (renderer.name.StartsWith("SandBorder")) plain = renderer.sharedMaterial;
        if (plain != null) Plain.AddTo(world.transform, plain);
        else Plugin.Log.LogWarning("No material for the plain around the map.");
        try { WaterScene.AddTo(world.transform); } catch (System.Exception e) { Plugin.Log.LogError($"No water. {e}"); }
        WaymarkScene.Quarry quarry = null;
        try { quarry = WaymarkScene.FindRocks(world.transform); } catch (System.Exception e) { Plugin.Log.LogWarning($"No rocks to copy. {e}"); }
        foreach (var part in Children(world.transform)) if (!Kept.Contains(part.name)) Object.DestroyImmediate(part.gameObject);
        SetGround(Part(world, "Terrains"));
        SetLimits(Part(world, "Limits"));
        SetVeins(Part(world, "OreVeins"));
        // Selenea is smaller, so its meteor zones are spread out.
        var meteors = Part(world, "Asteroids");
        var place = meteors.position;
        meteors.position = new Vector3(Ground.CentreX + 1.5f * (place.x - Ground.CentreX), place.y, Ground.CentreZ + 1.5f * (place.z - Ground.CentreZ));
        meteors.localScale = new Vector3(1.5f, 1, 1.5f);
        foreach (var switcher in world.GetComponentsInChildren<ForceEnableDisableGameObjects>(true))
        {
            switcher.forceEnableGameObjects.RemoveAll(o => o == null);
            switcher.forceDisableGameObjects.RemoveAll(o => o == null);
        }
        new GameObject("LockedMoon life").AddComponent<Life>().transform.SetParent(world.transform, false);
        new GameObject("LockedMoon endings").AddComponent<Choice>().transform.SetParent(world.transform, false);
        Climate.Safe = Climate.Strip;
        Climate.Turned = 0;
        var ground = Part(world, "Terrains").GetComponentInChildren<Terrain>(true).transform;
        WaymarkScene marks = null;
        try { marks = WaymarkScene.AddTo(world.transform, plain, quarry, ground.gameObject.layer); } catch (System.Exception e) { Plugin.Log.LogError($"No waymarks. {e}"); }
        try { Sleeper.AddTo(world.transform, plain, ground, _flesh, _bumps); } catch (System.Exception e) { Plugin.Log.LogError($"No sleeper, so the chasms are open. {e}"); }
        try { HollowScene.AddTo(world.transform, plain, quarry, Stone(plain), Soil(plain), ground.gameObject.layer); } catch (System.Exception e) { Plugin.Log.LogError($"No caves and wrecks. {e}"); }
        try { WonderScene.AddTo(world.transform, plain); } catch (System.Exception e) { Plugin.Log.LogError($"No lava, steam or lights. {e}"); }
        try { RuinScene.AddTo(world.transform, plain); } catch (System.Exception e) { Plugin.Log.LogError($"No ruins. {e}"); }
        try { LaterScene.AddTo(world.transform, plain, marks, quarry, ground.gameObject.layer); } catch (System.Exception e) { Plugin.Log.LogError($"No Lowgate and no regions. {e}"); }
        try { AddedScene.AddTo(world.transform, marks, quarry); } catch (System.Exception e) { Plugin.Log.LogError($"Nothing from the map editor. {e}"); }
        try { PlantScene.AddTo(world.transform); } catch (System.Exception e) { Plugin.Log.LogError($"No plants. {e}"); }
        try { CoverScene.AddTo(world.transform, plain, Stone(plain)); } catch (System.Exception e) { Plugin.Log.LogError($"Nothing on the ground. {e}"); }
        try { AliveScene.AddTo(world.transform, plain); } catch (System.Exception e) { Plugin.Log.LogError($"Nothing moves. {e}"); }
        try { MapShade.AddTo(world.transform); } catch (System.Exception e) { Plugin.Log.LogError($"No light and dark on the map. {e}"); }
        SceneManager.MoveGameObjectToScene(world, SceneManager.CreateScene(Moon.SceneName));
        return world;
    }

    static void SetGround(Transform terrains)
    {
        var all = terrains.GetComponentsInChildren<Terrain>(true);
        if (all.Length == 0) throw new System.InvalidOperationException("no terrain");
        var terrain = all[0]; // keeps its material, layer, tag and collider
        for (int i = 1; i < all.Length; i++) Object.DestroyImmediate(all[i].gameObject);
        var layers = System.Array.FindAll(terrain.terrainData.terrainLayers, l => l != null);
        if (layers.Length > Textures) System.Array.Resize(ref layers, Textures);
        if (layers.Length < Textures) throw new System.InvalidOperationException("too few ground textures");

        // Our own, because their colours change.
        foreach (var old in _layers) if (old != null) Object.Destroy(old);
        layers = _layers = System.Array.ConvertAll(layers, l => { var own = Object.Instantiate(l); own.name = l.name; own.hideFlags = HideFlags.DontUnloadUnusedAsset; return own; });
        _plainColours = System.Array.ConvertAll(layers, l => (Color)l.diffuseRemapMax);

        if (_ground != null) Object.Destroy(_ground);
        _ground = new TerrainData { name = "TerrainData_" + Moon.Id, hideFlags = HideFlags.DontUnloadUnusedAsset };
        _ground.heightmapResolution = Ground.Points; // before the size, which it changes
        _ground.size = new Vector3(Ground.Size, Ground.MaxHeight, Ground.Size);
        _ground.alphamapResolution = Ground.TexturePoints;
        _ground.terrainLayers = layers;
        _ground.SetHeights(0, 0, _heights);
        if (_holes != null) foreach (var (i, j) in _holes) _ground.SetHoles(i, j, new bool[1, 1]);
        _ground.SetAlphamaps(0, 0, _textures);
        _heights = null;
        _textures = null;

        terrain.SetNeighbors(null, null, null, null);
        terrain.terrainData = _ground;
        terrain.GetComponent<TerrainCollider>().terrainData = _ground;
        terrain.transform.SetPositionAndRotation(new Vector3(Ground.MinX, 0, Ground.MinZ), Quaternion.identity);
        terrain.gameObject.SetActive(true);
        terrain.Flush();
    }

    /// <summary>Colours the ground, and the rock that belongs to it.</summary>
    public static void Tint((double r, double g, double b) by)
    {
        for (int i = 0; i < _layers.Length; i++)
        {
            if (_layers[i] == null) continue;
            var now = new Color(_plainColours[i].r * (float)by.r, _plainColours[i].g * (float)by.g, _plainColours[i].b * (float)by.b, _plainColours[i].a);
            Color was = _layers[i].diffuseRemapMax;
            if (Mathf.Abs(was.r - now.r) + Mathf.Abs(was.g - now.g) + Mathf.Abs(was.b - now.b) < 0.004f) continue;
            _layers[i].diffuseRemapMax = now;
            if (i == 0 && _stone != null) _stone.SetColor("_BaseColor", now);
            if (i == 1 && _soil != null) _soil.SetColor("_BaseColor", now);
        }
    }

    /// <summary>Like the cliffs.</summary>
    public static Material Stone(Material model) => _stone = Like(_stone, model, 0);
    /// <summary>Like the plain ground.</summary>
    public static Material Soil(Material model) => _soil = Like(_soil, model, 1);

    static Material Like(Material before, Material model, int layer)
    {
        if (before != null) return before;
        var material = Sleeper.Plainly(model, Color.white, 0.08f);
        var ground = _layers[layer];
        material.SetTexture("_BaseMap", ground.diffuseTexture);
        material.SetTextureScale("_BaseMap", Vector2.one);
        if (ground.normalMapTexture == null || !material.HasProperty("_BumpMap")) return material;
        // Terrain normal maps are ordinary ones here; the shader unpacks them the same way.
        material.SetTexture("_BumpMap", ground.normalMapTexture);
        material.SetTextureScale("_BumpMap", Vector2.one);
        material.SetFloat("_BumpScale", 1);
        material.EnableKeyword("_NORMALMAP");
        return material;
    }

    /// <summary>Four invisible walls on the slope around the map.</summary>
    static void SetLimits(Transform limits)
    {
        BoxCollider wall = null;
        foreach (var part in Children(limits))
            if (wall == null && part.name.StartsWith("WorldLimit") && part.TryGetComponent(out wall)) continue;
            else Object.DestroyImmediate(part.gameObject);
        if (wall == null) throw new System.InvalidOperationException("no world limit");
        const float out_ = (float)Ground.WallEnd - 40;
        for (int side = 0; side < 4; side++)
        {
            var box = side == 0 ? wall : Object.Instantiate(wall, limits);
            bool x = side < 2;
            float sign = side % 2 == 0 ? 1 : -1;
            box.name = "WorldLimit " + side;
            box.transform.localScale = Vector3.one;
            box.transform.SetPositionAndRotation(new Vector3(Ground.CentreX + (x ? sign * out_ : 0), 500, Ground.CentreZ + (x ? 0 : sign * out_)), Quaternion.identity);
            box.center = Vector3.zero;
            box.size = new Vector3(x ? 40 : Ground.Size, 3000, x ? Ground.Size : 40);
        }
    }

    static void SetVeins(Transform veins)
    {
        foreach (var part in Children(veins)) if (part.name != "Ores") Object.DestroyImmediate(part.gameObject);
        var all = veins.GetComponentsInChildren<MachineGenerationGroupVein>(true);
        if (all.Length == 0) throw new System.InvalidOperationException("no ore vein");
        var model = all[0];
        for (int i = 1; i < all.Length; i++) Object.DestroyImmediate(all[i].gameObject);
        foreach (var (ore, west, north) in Deposits.Veins)
        {
            var group = GroupsHandler.GetGroupViaId(ore);
            if (group == null) { Plugin.Log.LogWarning($"There is no {ore} for a vein."); continue; }
            var vein = Object.Instantiate(model, model.transform.parent);
            vein.name = ore;
            vein.groups = new List<GroupData> { group.GetGroupData() };
            vein.transform.position = new Vector3(Ground.CentreX + north, model.transform.position.y, Ground.CentreZ + west);
        }
        Object.DestroyImmediate(model.gameObject);
    }

    static Transform Part(GameObject world, string name)
    {
        var part = world.transform.Find(name);
        return part != null ? part : throw new System.InvalidOperationException($"no {name} in the world");
    }

    static List<Transform> Children(Transform parent)
    {
        var children = new List<Transform>();
        foreach (Transform child in parent) children.Add(child);
        return children;
    }
}
