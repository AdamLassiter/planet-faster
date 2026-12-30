using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace LockedMoon.Editor
{
    /// <summary>The window with everything that Unity's own tools don't do.</summary>
    class MoonWindow : EditorWindow
    {
        [MenuItem("Locked Moon/Open window")] public static void ShowWindow() => GetWindow<MoonWindow>("Locked Moon");
        [MenuItem("Locked Moon/Drop to ground %g")] static void DropSelected() => Drop();

        static readonly string[] Looks = { "Warm", "Cold", "Glass" }, LookNames = { "Rock", "Ice", "Black glass" }, Crews = { "White", "Everybody's (warm white)", "Day crew's (orange)", "Night crew's (blue)", "Violet" };
        Vector2 _scroll;
        int _rock, _look, _building, _crew = 1, _place;
        float _high = 6;
        string _said = "";
        Process _running;
        readonly StringBuilder _heard = new StringBuilder();
        string[] _places;
        Vector3[] _spots;

        void OnEnable() { minSize = new Vector2(300, 300); Selection.selectionChanged += Repaint; EditorApplication.update += Watch; }
        void OnDisable() { Selection.selectionChanged -= Repaint; EditorApplication.update -= Watch; }

        void Watch()
        {
            if (_running == null || !_running.HasExited) return;
            _running.WaitForExit();
            string heard; lock (_heard) heard = _heard.ToString();
            var bad = new List<string>();
            foreach (string line in heard.Split('\n')) if (line.StartsWith("FAIL") || line.Contains(": error ") || line.StartsWith("Installed")) bad.Add(line.Trim());
            if (_running.ExitCode == 0) _said = bad.Count > 0 ? string.Join("\n", bad) : "Checked: everything is in order.";
            else { _said = "There are problems:\n" + string.Join("\n", bad.Count > 0 ? bad.GetRange(0, Math.Min(12, bad.Count)) : new List<string> { heard.Length > 600 ? heard.Substring(heard.Length - 600) : heard }); Debug.LogWarning(_said); }
            _running = null;
            Repaint();
        }

        void Run(bool install)
        {
            if (install && Process.GetProcessesByName("Planet Crafter").Length > 0) { _said = "Close the game first, then install again."; return; }
            string repo = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", ".."));
            lock (_heard) _heard.Clear();
            _running = new Process { StartInfo = new ProcessStartInfo("powershell", "-NoProfile -ExecutionPolicy Bypass -File \"" + Path.Combine(repo, "build.ps1") + "\" -Mod LockedMoon" + (install ? " -Install" : "")) { WorkingDirectory = repo, UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true } };
            void Hear(object _, DataReceivedEventArgs e) { if (e.Data != null) lock (_heard) _heard.Append(e.Data).Append('\n'); }
            _running.OutputDataReceived += Hear; _running.ErrorDataReceived += Hear;
            _running.Start(); _running.BeginOutputReadLine(); _running.BeginErrorReadLine();
            _said = install ? "Building, checking and installing. This takes about a minute." : "Building and checking. This takes about a minute.";
        }

        void OnGUI()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(Moon.Loaded ? "Load again" : "Load the moon", GUILayout.Height(28)) && (!Moon.Changed || EditorUtility.DisplayDialog("Locked Moon", "Changes since the last save will be lost.", "Load again", "Cancel")))
                    Try(() => { Moon.Load(); _places = null; _said = "Loaded."; Go(new Vector3(Ground.CentreX, 160, Ground.CentreZ), 160); });
                using (new EditorGUI.DisabledScope(!Moon.Loaded)) if (GUILayout.Button(Moon.Changed ? "Save *" : "Save", GUILayout.Height(28))) Try(() => _said = Moon.Save());
            }
            using (new EditorGUI.DisabledScope(_running != null))
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Save and check")) Try(() => { Store(); Run(false); });
                if (GUILayout.Button("Save, check and install")) Try(() => { Store(); Run(true); });
            }
            if (_said.Length > 0) EditorGUILayout.HelpBox(_said, MessageType.Info);
            if (!Models.Any) EditorGUILayout.HelpBox("The game's models are missing, so everything looks like boxes. Close Unity and start it with editor.ps1.", MessageType.Warning);
            if (Moon.Loaded) { Chosen(); Places(); Adding(); Showing(); Help(); }
            EditorGUILayout.EndScrollView();
        }

        static void Store() { if (Moon.Loaded && Moon.Changed) Moon.Save(); }

        void Try(Action action) { try { action(); } catch (Exception e) { _said = e.Message; Debug.LogException(e); } }

        static void Title(string text) { EditorGUILayout.Space(8); EditorGUILayout.LabelField(text, EditorStyles.boldLabel); }

        void Chosen()
        {
            Title("Selected");
            var chosen = new List<MoonThing>();
            foreach (var one in Selection.gameObjects) { var thing = one.GetComponentInParent<MoonThing>(); if (thing != null && !chosen.Contains(thing)) chosen.Add(thing); }
            if (chosen.Count == 0) { EditorGUILayout.LabelField("Nothing. Click something in the scene."); return; }
            var first = chosen[0];
            var p = first.transform.position;
            double west = p.z - Ground.CentreZ, north = p.x - Ground.CentreX;
            EditorGUILayout.LabelField(chosen.Count > 1 ? chosen.Count + " things" : first.name);
            EditorGUILayout.LabelField($"{Math.Abs(west):0} m {(west < 0 ? "east" : "west")}, {Math.Abs(north):0} m {(north < 0 ? "south" : "north")}, {p.y - Moon.GroundAt(p):0.0} m above the ground");
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Drop to ground")) Drop();
                using (new EditorGUI.DisabledScope(chosen.TrueForAll(t => t.New))) if (GUILayout.Button("Put back")) chosen.ForEach(Moon.PutBack);
                if (GUILayout.Button("Turn by chance")) foreach (var t in chosen) { Undo.RecordObject(t.transform, "Turn"); t.transform.Rotate(0, UnityEngine.Random.value * 360, 0, Space.World); }
            }
            if (chosen.Count > 1 || !first.New)
            {
                if (chosen.Count == 1 && first.Text.Length > 0) EditorGUILayout.HelpBox(first.What + "\n\n" + first.Text, MessageType.None);
                return;
            }
            // Only new things have a text or contents that can be changed here.
            EditorGUI.BeginChangeCheck();
            string what = first.What, text = first.Text;
            if (first.Kind == "note") what = EditorGUILayout.DelayedTextField("Written by", what);
            if (first.Kind == "note" || first.Kind == "board") { EditorGUILayout.LabelField(first.Kind == "note" ? "Text" : "One board for each line"); text = EditorGUILayout.TextArea(text, GUILayout.MinHeight(70)); }
            if (Edits.IsChest(first.Kind)) { what = EditorGUILayout.DelayedTextField("Contents", what); EditorGUILayout.LabelField("Names of items with commas, or empty for a usual mix.", EditorStyles.miniLabel); }
            if (first.Kind == "lamp") what = EditorGUILayout.Popup("Light", int.TryParse(what, out int crew) ? crew : 1, Crews).ToString();
            if (!EditorGUI.EndChangeCheck()) return;
            Undo.RecordObject(first, "Change");
            first.What = what; first.Text = text;
            Moon.Refresh(first);
        }

        static void Drop()
        {
            foreach (var one in Selection.gameObjects)
            {
                var thing = one.GetComponentInParent<MoonThing>();
                if (thing == null) continue;
                Undo.RecordObject(thing.transform, "Drop to ground");
                var p = thing.transform.position; p.y = Moon.GroundAt(p); thing.transform.position = p;
            }
        }

        void Places()
        {
            Title("Go to");
            if (_places == null)
            {
                var names = new List<string>(); var spots = new List<Vector3>();
                void Add(string name, double west, double north) { names.Add(name); double x = Ground.CentreX + north, z = Ground.CentreZ + west; spots.Add(new Vector3((float)x, (float)Edits.Height(x, z), (float)z)); }
                foreach (var place in Valleys.Places) Add(place.name, place.west, place.north);
                foreach (var chasm in Chasms.All) { Chasms.Place(chasm, 0, 0, out double x, out double z); Add(chasm.Name, z - Ground.CentreZ, x - Ground.CentreX); }
                foreach (var wreck in Wrecks.All) Add("Wreck/" + wreck.Name, wreck.West, wreck.North);
                foreach (var water in Waters.All) Add("Water/" + water.Name, water.West, water.North);
                foreach (var h in Hollows.All) Add((h.Cave ? "Cave/" : "Side valley/") + (h.Number + 1) + (h.Closed == Hollows.Plug.None ? "" : ", closed by " + h.Closed.ToString().ToLower()), h.Points[0].west, h.Points[0].north);
                foreach (var f in Formations.All) Add("Formation/" + f.Kind + "/" + f.Number, f.West, f.North);
                _places = names.ToArray(); _spots = spots.ToArray();
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                _place = Mathf.Min(EditorGUILayout.Popup(_place, _places), _places.Length - 1);
                if (GUILayout.Button("Go", GUILayout.Width(40))) Go(_spots[_place], 45);
                if (GUILayout.Button("Whole map", GUILayout.Width(80))) { var view = SceneView.lastActiveSceneView; if (view != null) view.LookAt(new Vector3(Ground.CentreX, 150, Ground.CentreZ), Quaternion.Euler(89, 90, 0), 2100); }
            }
        }

        static void Go(Vector3 to, float size)
        {
            var view = SceneView.lastActiveSceneView;
            if (view == null) return;
            view.LookAt(to, Quaternion.Euler(35, 60, 0), size);
            view.cameraSettings.dynamicClip = false; view.cameraSettings.nearClip = 0.3f; view.cameraSettings.farClip = 6000;
        }

        void Adding()
        {
            Title("Add in the middle of the view");
            var shapes = new List<Models.Shape>(Models.Claws); shapes.AddRange(Models.Boulders);
            if (shapes.Count > 0)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    _look = EditorGUILayout.Popup(_look, LookNames, GUILayout.Width(90));
                    _rock = Mathf.Min(EditorGUILayout.Popup(_rock, shapes.ConvertAll(s => (s.Boulder ? "Boulder " : "Claw ") + (1 + (s.Boulder ? Models.Boulders : Models.Claws).IndexOf(s))).ToArray()), shapes.Count - 1);
                    _high = Mathf.Clamp(EditorGUILayout.FloatField(_high, GUILayout.Width(36)), 0.2f, 80); GUILayout.Label("m", GUILayout.Width(16));
                    if (GUILayout.Button("Add", GUILayout.Width(44))) Try(() => Moon.Add("rock", Looks[_look] + "|" + shapes[_rock].Name, "", Vector3.one * _high));
                }
            }
            var buildings = Models.Buildings();
            if (buildings.Length > 0)
                using (new EditorGUILayout.HorizontalScope())
                {
                    _building = Mathf.Min(EditorGUILayout.Popup(_building, buildings), buildings.Length - 1);
                    if (GUILayout.Button("Add", GUILayout.Width(44))) Try(() => Moon.Add("building", buildings[_building], "", Vector3.one));
                }
            using (new EditorGUILayout.HorizontalScope())
            {
                _crew = EditorGUILayout.Popup(_crew, Crews);
                if (GUILayout.Button("Add lamp", GUILayout.Width(80))) Try(() => Moon.Add("lamp", _crew.ToString(), "", Vector3.one));
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Blue box")) Try(() => Moon.Add("chest", "", "", Vector3.one));
                if (GUILayout.Button("Golden box")) Try(() => Moon.Add("gold", "", "", Vector3.one));
                if (GUILayout.Button("Note")) Try(() => Moon.Add("note", "Somebody", "Write something here.", Vector3.one));
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Sign")) Try(() => Moon.Add("board", "", "Lowgate", Vector3.one));
                if (GUILayout.Button("Wall or floor")) Try(() => Moon.Add("slab", "", "", new Vector3(6, 3, 0.5f)));
            }
            if (GUILayout.Button("Lower the ground where it buries what is built in Chill-1"))
                Try(() => { Moon.Uncover(); _said = "Nothing is buried any more. Save to keep it, or undo with Ctrl+Z."; });
            if (GUILayout.Button("Bring back what was deleted near here"))
                Try(() =>
                {
                    var view = SceneView.lastActiveSceneView;
                    var missing = Moon.Missing(view != null ? view.pivot : Vector3.zero, 80);
                    Moon.BringBack(missing);
                    _said = $"Brought back {missing.Count} things within 80 m.";
                });
        }

        void Showing()
        {
            Title("Show");
            foreach (string group in Sights.Groups)
            {
                var sight = Sights.Find(group);
                if (sight == null) continue;
                bool on = EditorGUILayout.ToggleLeft(group, sight.gameObject.activeSelf);
                if (on != sight.gameObject.activeSelf) sight.gameObject.SetActive(on);
            }
        }

        static void Help()
        {
            Title("How to");
            EditorGUILayout.HelpBox("Ground: select \"Ground (sculpt me)\" in the Hierarchy, then the brush in the Inspector (Raise or Lower, Smooth, Set Height). Shift lowers.\n\n" +
                "Things: click them; W moves, E turns, R resizes, Ctrl+D copies, Delete removes, Ctrl+G drops to the ground. Ctrl+Z undoes.\n\n" +
                "Ctrl+S saves. Yellow plates mark what is built in Chill-1. The ground may not rise above them.\n\nIn multiplayer everybody needs the same version of the mod.", MessageType.None);
        }
    }
}
