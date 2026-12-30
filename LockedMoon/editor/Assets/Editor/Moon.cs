using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LockedMoon.Editor
{
    /// <summary>Builds the moon in the scene and writes down what was changed. The scene itself holds nothing: it is built from the mod each time.</summary>
    [InitializeOnLoad]
    static class Moon
    {
        public const string RootName = "Locked Moon", SightsName = "Sights (locked)";
        const string ScenePath = "Assets/Moon.unity";
        /// <summary>Where the changes are kept. The tests use another place.</summary>
        public static string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "map"));
        static string GroundFile => Path.Combine(Folder, "ground.bin");
        static string ThingsFile => Path.Combine(Folder, "things.txt");

        public static bool Changed { get; private set; }
        static bool _busy;
        static float[,] _calculated; // the ground without changes, in metres: [z, x]

        static Moon()
        {
            ObjectChangeEvents.changesPublished += OnChanges;
            TerrainCallbacks.heightmapChanged += OnGround;
            EditorApplication.update += Watch;
            EditorSceneManager.sceneSaving += (scene, path) => { if (Loaded && !_busy) { if (Changed) Save(); Hide(true); } };
            EditorSceneManager.sceneSaved += scene => { if (Loaded) Hide(false); };
            EditorApplication.delayCall += () => { if (!Application.isBatchMode) MoonWindow.ShowWindow(); };
        }

        public static GameObject Root => GameObject.Find("/" + RootName);
        public static bool Loaded => Root != null;
        public static Terrain Land { get { var root = Root; return root != null ? root.GetComponentInChildren<Terrain>() : null; } }
        public static MoonThing[] Things { get { var root = Root; return root != null ? root.GetComponentsInChildren<MoonThing>(true) : new MoonThing[0]; } }

        /// <summary>Unity writes the scene to a file with Ctrl+S. The moon in it is far too large and not needed.</summary>
        static void Hide(bool hide)
        {
            foreach (var part in Root.GetComponentsInChildren<Transform>(true)) part.gameObject.hideFlags = hide ? HideFlags.DontSave : HideFlags.None;
        }

        static void Touch() { if (_busy || !Loaded) return; Changed = true; EditorSceneManager.MarkSceneDirty(Root.scene); }

        static void OnChanges(ref ObjectChangeEventStream stream)
        {
            if (_busy || !Loaded) return;
            for (int i = 0; i < stream.length; i++)
                switch (stream.GetEventType(i))
                {
                    case ObjectChangeKind.CreateGameObjectHierarchy: EditorApplication.delayCall += () => { if (!_busy) Twins(); }; Touch(); return;
                    case ObjectChangeKind.DestroyGameObjectHierarchy: case ObjectChangeKind.ChangeGameObjectOrComponentProperties: case ObjectChangeKind.ChangeGameObjectStructure: Touch(); return;
                }
        }

        public static float GroundAt(Vector3 at) => Land.SampleHeight(at) + Land.transform.position.y;

        /// <summary>The calculated height, unless the ground has been changed there since it was loaded.</summary>
        static float Level(Vector3 at) { float exact = (float)Edits.Height(at.x, at.z), seen = GroundAt(at); return Mathf.Abs(exact - seen) < 0.6f ? exact : seen; }

        static bool _groundMoved;

        static void OnGround(Terrain terrain, RectInt region, bool synced)
        {
            if (_busy || terrain != Land) return;
            Touch();
            _groundMoved = true;
        }

        static void Watch()
        {
            // While a brush is held down Unity doesn't know the new heights yet.
            if (GUIUtility.hotControl != 0 || _busy) return;
            if (_groundMoved || Selection.activeGameObject != null) if (Loaded) Settle();
        }

        /// <summary>What stands on the ground goes up and down with it. Whatever was moved sideways is only measured.</summary>
        public static void Settle()
        {
            var land = Land;
            if (_groundMoved) land.terrainData.SyncHeightmap();
            _groundMoved = false;
            foreach (var thing in Things)
            {
                var p = thing.transform.position;
                float ground = GroundAt(p), by = ground - thing.Under;
                if (by == 0 && p.x == thing.Known.x && p.z == thing.Known.z) continue;
                if (p.x == thing.Known.x && p.z == thing.Known.z) { p.y += by; thing.transform.position = p; }
                Note(thing);
            }
        }

        static void Note(MoonThing thing) { thing.Known = thing.transform.position; thing.Under = GroundAt(thing.Known); }

        static float[] _built; // west, north, up of each place

        /// <summary>Where something is built in Chill-1.</summary>
        public static float[] Built()
        {
            if (_built != null) return _built;
            var all = new List<float>();
            string file = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "tests", "built.txt"));
            if (File.Exists(file)) foreach (string line in File.ReadAllLines(file)) if (line.Length > 0 && line[0] != '#') foreach (string part in line.Split(' ')) all.Add(float.Parse(part, System.Globalization.CultureInfo.InvariantCulture));
            return _built = all.ToArray();
        }

        static float Buried(float[] built, int i) => GroundAt(new Vector3(Ground.CentreX + built[i + 1], 0, Ground.CentreZ + built[i])) - built[i + 2];

        /// <summary>At how many of those places the ground is higher than what is built. Lower does no harm.</summary>
        public static int BuriedBuildings()
        {
            int n = 0; var built = Built();
            for (int i = 0; i < built.Length; i += 3) if (Buried(built, i) > 0.1f) n++;
            return n;
        }

        /// <summary>Lowers the ground where it buries what is built, and lets it run into the ground around that.</summary>
        public static void Uncover()
        {
            const float whole = 7, none = 24;
            const float step = Ground.Size / (float)(Ground.Points - 1);
            var data = Land.terrainData; var built = Built();
            Undo.RegisterCompleteObjectUndo(data, "Lower ground");
            var heights = data.GetHeights(0, 0, Ground.Points, Ground.Points);
            var down = new Dictionary<long, float>();
            int reach = Mathf.CeilToInt(none / step);
            for (int b = 0; b < built.Length; b += 3)
            {
                float deep = Buried(built, b);
                if (deep <= 0.1f) continue;
                float x = (Ground.CentreX + built[b + 1] - Ground.MinX) / step, z = (Ground.CentreZ + built[b] - Ground.MinZ) / step;
                for (int j = Mathf.RoundToInt(z) - reach; j <= z + reach; j++)
                    for (int i = Mathf.RoundToInt(x) - reach; i <= x + reach; i++)
                    {
                        if (i < 0 || j < 0 || i >= Ground.Points || j >= Ground.Points) continue;
                        float far = new Vector2(i - x, j - z).magnitude * step; long key = (long)j * Ground.Points + i;
                        if (far >= none) continue;
                        float less = deep * (1 - Mathf.SmoothStep(0, 1, (far - whole) / (none - whole)));
                        if (!down.TryGetValue(key, out float other) || less > other) down[key] = less;
                    }
            }
            foreach (var pair in down)
            {
                int j = (int)(pair.Key / Ground.Points), i = (int)(pair.Key % Ground.Points);
                heights[j, i] = Mathf.Max(0, heights[j, i] - pair.Value / Ground.MaxHeight);
            }
            data.SetHeights(0, 0, heights);
            _groundMoved = true;
            Settle();
            Touch();
        }

        // Loading

        static void ReadEdits()
        {
            Edits.Clear();
            if (File.Exists(GroundFile)) using (var from = File.OpenRead(GroundFile)) Edits.ReadGround(from);
            if (File.Exists(ThingsFile)) Edits.ReadThings(File.ReadAllText(ThingsFile));
        }

        static float[,] Calculated()
        {
            if (_calculated != null) return _calculated;
            var all = new float[Ground.Points, Ground.Points];
            const double step = Ground.Size / (double)(Ground.Points - 1);
            System.Threading.Tasks.Parallel.For(0, Ground.Points, j => { for (int i = 0; i < Ground.Points; i++) all[j, i] = (float)Edits.Calculated(Ground.MinX + i * step, Ground.MinZ + j * step); });
            return _calculated = all;
        }

        public static void Load()
        {
            _busy = true;
            try
            {
                Progress("Calculating the ground", 0.05f);
                ReadEdits();
                if (File.Exists(ScenePath)) EditorSceneManager.OpenScene(ScenePath);
                else { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene); EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath); }
                var root = new GameObject(RootName).transform;
                AddGround(root);
                Progress("Placing things", 0.5f);
                foreach (var one in Calculate.All())
                {
                    var change = Edits.Find(one.Kind, one.West, one.North);
                    if (change == null || !change.Gone) Place(root, one, change);
                }
                foreach (var added in Edits.New) PlaceNew(root, added.Kind, added.What, added.Text, added.Pose, added.Id);
                Progress("Shaping caves and limbs", 0.8f);
                Sights.AddTo(root);
                AddLight(root);
                Changed = false;
            }
            finally { _busy = false; EditorUtility.ClearProgressBar(); }
        }

        static void Progress(string what, float part) { if (!Application.isBatchMode) EditorUtility.DisplayProgressBar("Locked Moon", what, part); }

        static void AddGround(Transform root)
        {
            var calculated = Calculated();
            var heights = new float[Ground.Points, Ground.Points];
            for (int j = 0; j < Ground.Points; j++) for (int i = 0; i < Ground.Points; i++) heights[j, i] = (calculated[j, i] + (float)Edits.Raised(i, j)) / Ground.MaxHeight;
            var data = new TerrainData { name = "Ground", heightmapResolution = Ground.Points, alphamapResolution = Ground.TexturePoints };
            data.size = new Vector3(Ground.Size, Ground.MaxHeight, Ground.Size);
            foreach (var (i, j) in Mine.Holes()) data.SetHoles(i, j, new bool[1, 1]);
            data.terrainLayers = Models.Ground();
            data.SetHeights(0, 0, heights);
            data.SetAlphamaps(0, 0, Ground.Textures(heights, 3));
            var land = Terrain.CreateTerrainGameObject(data);
            land.name = "Ground (sculpt me)";
            land.transform.SetParent(root, false);
            land.transform.position = new Vector3(Ground.MinX, 0, Ground.MinZ);
            var terrain = land.GetComponent<Terrain>();
            terrain.materialTemplate = new Material(Shader.Find("Nature/Terrain/Standard"));
            terrain.heightmapPixelError = 3;
            terrain.basemapDistance = 900;
        }

        static void AddLight(Transform root)
        {
            var sun = new GameObject("Light").AddComponent<Light>();
            sun.transform.SetParent(root, false);
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(45, 170, 0);
            sun.intensity = 1.1f;
            sun.shadows = LightShadows.Soft;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.44f, 0.5f);
        }

        static Transform Group(Transform root, string kind)
        {
            string name = kind == "rock" ? "Rocks" : kind == "lamp" ? "Lamps" : kind == "note" ? "Notes" : Edits.IsChest(kind) ? "Chests" : kind == "sign" || kind == "beacon" || kind == "board" ? "Signs and beacons" : "Buildings";
            var group = root.Find(name);
            if (group != null) return group;
            group = new GameObject(name).transform;
            group.SetParent(root, false);
            return group;
        }

        static Vector3 Point(double west, double north, double above)
        {
            double x = Ground.CentreX + north, z = Ground.CentreZ + west;
            return new Vector3((float)x, (float)(Edits.Height(x, z) + above), (float)z);
        }

        /// <summary>A calculated thing, where it is or where it was moved to.</summary>
        static MoonThing Place(Transform root, Calculate.One one, Edits.Change change)
        {
            var thing = new GameObject(one.Name).AddComponent<MoonThing>();
            thing.transform.SetParent(Group(root, one.Kind), false);
            thing.Kind = one.Kind; thing.West = one.West; thing.North = one.North; thing.What = one.What ?? ""; thing.Text = one.Text ?? "";
            thing.transform.position = Point(one.West, one.North, 0);
            var look = new GameObject("Look").transform;
            look.SetParent(thing.transform, false);
            one.Show(look);
            if (change != null) Pose(thing.transform, change.Pose);
            Remember(thing);
            return thing;
        }

        public static MoonThing PlaceNew(Transform root, string kind, string what, string text, Edits.Pose pose, int id)
        {
            var thing = new GameObject(Calculate.NameOf(kind, what)).AddComponent<MoonThing>();
            thing.transform.SetParent(Group(root, kind), false);
            thing.Kind = kind; thing.What = what; thing.Text = text; thing.New = true; thing.Id = id;
            Pose(thing.transform, pose);
            var look = new GameObject("Look").transform;
            look.SetParent(thing.transform, false);
            Calculate.ShowNew(look, kind, what, text);
            Remember(thing);
            return thing;
        }

        static void Pose(Transform to, Edits.Pose p)
        {
            to.SetPositionAndRotation(Point(p.West, p.North, p.Above), Quaternion.Euler((float)p.TiltX, (float)p.Turn, (float)p.TiltZ));
            to.localScale = new Vector3((float)p.SizeX, (float)p.SizeY, (float)p.SizeZ);
        }

        /// <summary>Heights are measured from the ground as Unity draws it, which on cliffs is not quite the calculated one.</summary>
        static void Remember(MoonThing thing)
        {
            var t = thing.transform;
            float above = t.position.y - GroundAt(t.position);
            thing.Start = t.position; thing.StartTurn = t.eulerAngles; thing.StartSize = t.localScale; thing.StartAbove = above;
            Note(thing);
        }

        // Changing

        /// <summary>A copy of a calculated thing can't be known by the same place, so it becomes a new thing.</summary>
        static void Twins()
        {
            if (!Loaded) return;
            var first = new Dictionary<string, MoonThing>(); var ids = new HashSet<int>();
            foreach (var thing in Things)
            {
                if (thing.New) { if (thing.Id != 0 && !ids.Add(thing.Id)) thing.Id = 0; continue; }
                string key = Edits.Key(thing.Kind, thing.West, thing.North);
                if (!first.TryGetValue(key, out var other)) first[key] = thing;
                // Unity puts a copy behind its original.
                else MakeNew(thing);
            }
        }

        /// <summary>Turns a calculated thing into a new one that looks the same.</summary>
        public static bool MakeNew(MoonThing thing)
        {
            string kind = thing.Kind;
            if (kind == "beacon") { Debug.LogWarning("Beacons can be moved but not copied."); Object.DestroyImmediate(thing.gameObject); return false; }
            var t = thing.transform;
            if (kind == "sign") { thing.Kind = "board"; }
            else if (kind == "chest") thing.Kind = thing.What == "gold" || thing.What == "safe" ? thing.What : "chest";
            else if (kind != "rock" && kind != "lamp" && kind != "note")
            {
                thing.What = kind;
                thing.Kind = kind == "slab" ? "slab" : "building";
            }
            if (Edits.IsChest(thing.Kind)) thing.What = "";
            // The new thing takes over the turn and size that its look had inside.
            var look = t.Find("Look");
            var inner = look != null && look.childCount == 1 ? look.GetChild(0) : null;
            if (thing.Kind == "rock" || thing.Kind == "building" || thing.Kind == "slab")
                if (inner != null)
                {
                    Vector3 place = inner.position, size = inner.lossyScale; var turn = inner.rotation;
                    t.SetPositionAndRotation(place, turn);
                    t.localScale = size;
                }
            if (look != null) Object.DestroyImmediate(look.gameObject);
            look = new GameObject("Look").transform;
            look.SetParent(t, false);
            Calculate.ShowNew(look, thing.Kind, thing.What, thing.Text);
            thing.New = true; thing.Id = 0;
            t.name = Calculate.NameOf(thing.Kind, thing.What);
            Note(thing);
            return true;
        }

        /// <summary>Shows a new thing again after its text or kind was changed.</summary>
        public static void Refresh(MoonThing thing)
        {
            var look = thing.transform.Find("Look");
            if (look != null) Object.DestroyImmediate(look.gameObject);
            look = new GameObject("Look").transform;
            look.SetParent(thing.transform, false);
            Calculate.ShowNew(look, thing.Kind, thing.What, thing.Text);
            thing.name = Calculate.NameOf(thing.Kind, thing.What);
            Touch();
        }

        /// <summary>Adds something where the view looks at the ground.</summary>
        public static MoonThing Add(string kind, string what, string text, Vector3 size)
        {
            var view = SceneView.lastActiveSceneView;
            var at = view != null ? view.pivot : new Vector3(Ground.CentreX, 0, Ground.CentreZ);
            if (view != null && Land.GetComponent<TerrainCollider>().Raycast(new Ray(view.camera.transform.position, view.camera.transform.forward), out var hit, 5000)) at = hit.point;
            at.y = GroundAt(at);
            var thing = PlaceNew(Root.transform, kind, what, text, new Edits.Pose { West = at.z - Ground.CentreZ, North = at.x - Ground.CentreX, SizeX = size.x, SizeY = size.y, SizeZ = size.z }, 0);
            thing.transform.position = at; // the ground may have changed since it was read
            Note(thing);
            Undo.RegisterCreatedObjectUndo(thing.gameObject, "Add " + kind);
            Selection.activeGameObject = thing.gameObject;
            Touch();
            return thing;
        }

        /// <summary>Puts calculated things back to their calculated place.</summary>
        public static void PutBack(MoonThing thing)
        {
            if (thing.New) return;
            Undo.RecordObject(thing.transform, "Put back"); Undo.RecordObject(thing, "Put back");
            var at = new Vector3((float)(Ground.CentreX + thing.North), 0, (float)(Ground.CentreZ + thing.West));
            at.y = Level(at);
            thing.transform.SetPositionAndRotation(at, Quaternion.identity);
            thing.transform.localScale = Vector3.one;
            Note(thing);
            Touch();
        }

        /// <summary>Calculated things that were deleted, near a place.</summary>
        public static List<Calculate.One> Missing(Vector3 near, float reach)
        {
            var there = new HashSet<string>();
            foreach (var thing in Things) if (!thing.New) there.Add(Edits.Key(thing.Kind, thing.West, thing.North));
            return Calculate.All().FindAll(o => !there.Contains(Edits.Key(o.Kind, o.West, o.North)) && new Vector2((float)(Ground.CentreX + o.North) - near.x, (float)(Ground.CentreZ + o.West) - near.z).magnitude < reach);
        }

        public static void BringBack(List<Calculate.One> missing)
        {
            foreach (var one in missing)
            {
                var thing = Place(Root.transform, one, null);
                var p = thing.transform.position; p.y = Level(p); thing.transform.position = p; Note(thing);
                Undo.RegisterCreatedObjectUndo(thing.gameObject, "Bring back");
            }
            Touch();
        }

        // Saving

        static bool Same(MoonThing thing, float above)
        {
            var t = thing.transform;
            return new Vector2(t.position.x - thing.Start.x, t.position.z - thing.Start.z).magnitude < 0.004f && Mathf.Abs(above - thing.StartAbove) < 0.05f
                && Quaternion.Angle(t.rotation, Quaternion.Euler(thing.StartTurn)) < 0.05f && (t.localScale - thing.StartSize).magnitude < 0.002f;
        }

        static double Round(double v) => Math.Round(v, 3);

        static Edits.Pose Read(MoonThing thing)
        {
            var t = thing.transform;
            double above = t.position.y - Edits.Height(t.position.x, t.position.z);
            var turn = t.eulerAngles;
            return new Edits.Pose { West = Round(t.position.z - (double)Ground.CentreZ), North = Round(t.position.x - (double)Ground.CentreX), Above = Round(above), TiltX = Round(turn.x), Turn = Round(turn.y), TiltZ = Round(turn.z), SizeX = Round(t.localScale.x), SizeY = Round(t.localScale.y), SizeZ = Round(t.localScale.z) };
        }

        /// <summary>Writes the difference between the scene and the calculated moon to the two files.</summary>
        public static string Save()
        {
            if (!Loaded) return "Load the moon first.";
            _busy = true;
            try
            {
                Settle();
                Twins(); // in case a copy was made just now
                // The ground.
                var calculated = Calculated();
                var now = Land.terrainData.GetHeights(0, 0, Ground.Points, Ground.Points);
                int points = 0;
                var raised = new short[Ground.Points, Ground.Points];
                for (int j = 0; j < Ground.Points; j++)
                    for (int i = 0; i < Ground.Points; i++)
                    {
                        double was = Edits.Raised(i, j), by = now[j, i] * (double)Ground.MaxHeight - calculated[j, i];
                        // Unity rounds heights to about 2 cm.
                        if (Math.Abs(by - was) < 0.03) by = was;
                        if (Math.Abs(by) < 0.03) by = 0;
                        raised[j, i] = (short)Math.Max(short.MinValue, Math.Min(short.MaxValue, Math.Round(by / Edits.Fine)));
                        if (raised[j, i] != 0) points++;
                    }
                Edits.SetGround((i, j) => raised[j, i]);

                // Things.
                var old = new Dictionary<string, Edits.Change>(Edits.Changes); var oldNew = new List<Edits.Added>(Edits.New);
                var there = new HashSet<string>();
                Edits.Changes.Clear(); Edits.New.Clear();
                int moved = 0, gone = 0;
                foreach (var thing in Things)
                {
                    float above = thing.transform.position.y - GroundAt(thing.transform.position);
                    bool same = Same(thing, above);
                    var size = thing.transform.localScale;
                    // A calculated thing can only grow as a whole. Stretched, it is a new one.
                    if (!thing.New && !same && (Mathf.Abs(size.x - size.y) > 0.002f || Mathf.Abs(size.z - size.y) > 0.002f))
                    {
                        if (thing.Kind == "lamp" || thing.Kind == "note" || thing.Kind == "chest" || thing.Kind == "sign" || thing.Kind == "beacon") thing.transform.localScale = Vector3.one * size.y;
                        else MakeNew(thing);
                    }
                    if (thing.New)
                    {
                        if (thing.Id == 0) thing.Id = Edits.NextId++;
                        var before = oldNew.Find(a => a.Id == thing.Id);
                        Edits.New.Add(new Edits.Added { Id = thing.Id, Kind = thing.Kind, What = thing.What ?? "", Text = thing.Text ?? "", Pose = same && before != null ? before.Pose : Read(thing) });
                        continue;
                    }
                    string key = Edits.Key(thing.Kind, thing.West, thing.North);
                    there.Add(key);
                    if (same) { if (old.TryGetValue(key, out var kept) && !kept.Gone) Edits.Changes[key] = kept; continue; }
                    var pose = Read(thing);
                    // Back where it was calculated.
                    if (Math.Abs(pose.West - thing.West) < 0.005 && Math.Abs(pose.North - thing.North) < 0.005 && Math.Abs(pose.Above) < 0.25 && Quaternion.Angle(thing.transform.rotation, Quaternion.identity) < 0.05f && Math.Abs(pose.SizeX - 1) < 0.002) continue;
                    Edits.Changes[key] = new Edits.Change { Kind = thing.Kind, West = thing.West, North = thing.North, Pose = pose };
                }
                foreach (var one in Calculate.All())
                {
                    string key = Edits.Key(one.Kind, one.West, one.North);
                    if (there.Contains(key)) continue;
                    Edits.Changes[key] = new Edits.Change { Kind = one.Kind, West = one.West, North = one.North, Gone = true };
                }
                foreach (var c in Edits.Changes.Values) if (c.Gone) gone++; else moved++;

                Directory.CreateDirectory(Folder);
                if (File.Exists(GroundFile)) File.Copy(GroundFile, GroundFile + ".before", true);
                if (File.Exists(ThingsFile)) File.Copy(ThingsFile, ThingsFile + ".before", true);
                if (points > 0) using (var to = File.Create(GroundFile)) Edits.WriteGround(to); else File.Delete(GroundFile);
                // Numbers of new things are never used again, so the file stays once there was one.
                if (moved + gone + Edits.New.Count > 0 || Edits.NextId > 1) File.WriteAllText(ThingsFile, Edits.WriteThings()); else File.Delete(ThingsFile);

                foreach (var thing in Things)
                {
                    float above = thing.transform.position.y - GroundAt(thing.transform.position);
                    if (!Same(thing, above)) Remember(thing);
                }
                Changed = false;
                int under = BuriedBuildings();
                return $"Saved: {points * (Ground.Size / (Ground.Points - 1)) * (Ground.Size / (Ground.Points - 1)):N0} m² of ground changed, {moved} things moved, {gone} removed, {Edits.New.Count} new." + (under > 0 ? $"\n\nThe ground buries what is built in Chill-1 at {under} places." : "");
            }
            finally { _busy = false; }
        }
    }
}
