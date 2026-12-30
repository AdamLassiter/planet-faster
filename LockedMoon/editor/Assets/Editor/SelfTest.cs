using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TerrainTools;

namespace LockedMoon.Editor
{
    /// <summary>Changes the moon, saves it to a temporary folder and loads it again. Run with -executeMethod LockedMoon.Editor.SelfTest.Run.</summary>
    static class SelfTest
    {
        static int _bad;
        static void Check(bool ok, string what) { if (!ok) { _bad++; Debug.LogError("SELFTEST FAIL " + what); } }

        public static void Run()
        {
            try { All(); } catch (Exception e) { _bad++; Debug.LogException(e); }
            Debug.Log(_bad == 0 ? "SELFTEST PASSED" : "SELFTEST " + _bad + " FAILURES");
            EditorApplication.Exit(_bad == 0 ? 0 : 1);
        }

        static MoonThing Find(Predicate<MoonThing> which) => Array.Find(Moon.Things, which);

        static void All()
        {
            Moon.Folder = Path.Combine(Path.GetTempPath(), "LockedMoonSelfTest" + System.Diagnostics.Process.GetCurrentProcess().Id);
            Directory.CreateDirectory(Moon.Folder);
            string ground = Path.Combine(Moon.Folder, "ground.bin"), things = Path.Combine(Moon.Folder, "things.txt");
            var time = System.Diagnostics.Stopwatch.StartNew();
            Moon.Load();
            Debug.Log($"SELFTEST loaded in {time.Elapsed.TotalSeconds:0.0} s: {Moon.Things.Length} things, {Models.Claws.Count} claws, {Models.Boulders.Count} boulders, {Models.Buildings().Length} buildings");
            Check(Models.Claws.Count == 9 && Models.Boulders.Count == 6, "all rocks have shapes");
            Check(Calculate.All().Count == Moon.Things.Length, "everything is there");
            time.Restart(); Debug.Log("SELFTEST " + Moon.Save() + $" ({time.Elapsed.TotalSeconds:0.0} s)");
            Check(!File.Exists(ground) && !File.Exists(things), "without changes nothing is written");

            // Raise a hill under a rock, move a rock, delete one, copy one, copy a building, add new things.
            var rocks = Array.FindAll(Moon.Things, t => t.Kind == "rock");
            MoonThing onHill = rocks[10], moved = rocks[40], gone = rocks[80], copied = rocks[120];
            var land = Moon.Land; var data = land.terrainData;
            Vector3 hill = onHill.transform.position;
            float step = Ground.Size / (float)(Ground.Points - 1);
            int hi = Mathf.RoundToInt((hill.x - Ground.MinX) / step), hj = Mathf.RoundToInt((hill.z - Ground.MinZ) / step);
            var part = data.GetHeights(hi - 12, hj - 12, 25, 25);
            for (int j = 0; j < 25; j++) for (int i = 0; i < 25; i++) part[j, i] += 5 * Mathf.Clamp01(1.4f - new Vector2(i - 12, j - 12).magnitude / 10) / Ground.MaxHeight;
            data.SetHeights(hi - 12, hj - 12, part);
            Moon.Settle();
            Check(Mathf.Abs(onHill.transform.position.y - hill.y - 5) < 0.1f, $"a rock rises with its hill ({onHill.transform.position.y - hill.y:0.00} m)");
            string movedKey = Edits.Key(moved.Kind, moved.West, moved.North), goneKey = Edits.Key(gone.Kind, gone.West, gone.North);
            moved.transform.position += new Vector3(3, 1, -2); moved.transform.Rotate(0, 40, 0); moved.transform.localScale *= 1.5f;
            Vector3 movedTo = moved.transform.position;
            gone_West = gone.West; gone_North = gone.North;
            UnityEngine.Object.DestroyImmediate(gone.gameObject);
            var twin = UnityEngine.Object.Instantiate(copied, copied.transform.parent); twin.transform.position += new Vector3(8, 0, 0);
            var twinLook = twin.GetComponentInChildren<MeshRenderer>(); var twinBounds = twinLook.bounds;
            var bed = Find(t => t.Kind == "BedSimple"); var bed2 = UnityEngine.Object.Instantiate(bed, bed.transform.parent); bed2.transform.position += new Vector3(0, 0, 6);
            var bedBounds = bed2.GetComponentInChildren<MeshRenderer>().bounds;
            Moon.Add("slab", "", "", new Vector3(2, 1, 1));
            var note = Moon.Add("note", "Tester", "One.\nTwo\\three.", Vector3.one);
            Moon.Add("chest", "ice, Iron", "", Vector3.one);
            string first = Moon.Save(); Debug.Log("SELFTEST " + first);
            Check(!twinLook || twin.New, "a copy becomes a new thing");
            var near = twin.GetComponentInChildren<MeshRenderer>().bounds;
            Check((near.center - twinBounds.center).magnitude < 0.05f && (near.size - twinBounds.size).magnitude < 0.1f, $"the copy of a rock looks the same ({(near.center - twinBounds.center).magnitude:0.00}, {(near.size - twinBounds.size).magnitude:0.00})");
            near = bed2.GetComponentInChildren<MeshRenderer>().bounds;
            Check((near.center - bedBounds.center).magnitude < 0.05f && (near.size - bedBounds.size).magnitude < 0.1f, "the copy of a bed looks the same");
            Check(Edits.Changes.TryGetValue(movedKey, out var change) && !change.Gone && Math.Abs(change.Pose.SizeX - 1.5) < 0.01 && Math.Abs(change.Pose.Turn - 40) < 0.1, "the move is written");
            Check(Edits.Changes.TryGetValue(goneKey, out change) && change.Gone, "the removal is written");
            Check(Edits.New.Exists(a => a.Kind == "slab"), "a slab is added");
            Check(Edits.New.Count == 5, $"five new things ({Edits.New.Count})");
            Check(Edits.Changes.Count == 2, $"two changes, and the rock on the hill is none ({Edits.Changes.Count})");
            Check(Math.Abs(Edits.Lift(Ground.MinX + hi * step, Ground.MinZ + hj * step) - 5) < 0.03, "the hill is written");
            string written = File.ReadAllText(things); byte[] shape = File.ReadAllBytes(ground);
            Moon.Save();
            Check(File.ReadAllText(things) == written && Same(File.ReadAllBytes(ground), shape), "saving again changes nothing");

            Moon.Load();
            Check(Mathf.Abs(Moon.GroundAt(hill) - hill.y - 5) < 0.1f, "the hill is there again");
            var again = Find(t => !t.New && Edits.Key(t.Kind, t.West, t.North) == movedKey);
            Check(again != null && (again.transform.position - movedTo).magnitude < 0.06f, "the moved rock is there again");
            Check(Find(t => !t.New && Edits.Key(t.Kind, t.West, t.North) == goneKey) == null, "the deleted rock stays away");
            var readAgain = Find(t => t.New && t.Kind == "note");
            Check(readAgain != null && readAgain.Text == "One.\nTwo\\three." && readAgain.What == "Tester", "the note is there again");
            Moon.Save();
            Check(File.ReadAllText(things) == written && Same(File.ReadAllBytes(ground), shape), "loading and saving changes nothing");
            Moon.PutBack(again); Moon.Save();
            Check(!Edits.Changes.ContainsKey(movedKey), "what is put back is no change any more");
            Moon.BringBack(Moon.Missing(new Vector3((float)(Ground.CentreX + gone_North), 0, (float)(Ground.CentreZ + gone_West)), 1));
            Moon.Save();
            Check(!Edits.Changes.ContainsKey(goneKey), "what is brought back is there");

            // Ctrl+S on the scene writes a small file.
            Moon.Add("lamp", "2", "", Vector3.one);
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            Check(new FileInfo("Assets/Moon.unity").Length < 200000, $"the scene file is small ({new FileInfo("Assets/Moon.unity").Length} bytes)");
            Check(!Moon.Changed && File.ReadAllText(things).Contains("\tlamp\t"), "saving the scene saves the moon");
            Check(Moon.Loaded && Moon.Things.Length > 1000 && Moon.Things[0].gameObject.hideFlags == HideFlags.None, "the moon is still there afterwards");

            Brush();
            string pictures = Environment.GetEnvironmentVariable("LOCKEDMOON_PICTURES");
            if (!string.IsNullOrEmpty(pictures)) Take(pictures);
            Directory.Delete(Moon.Folder, true);
        }

        /// <summary>Unity's own brush, a stroke of many dabs, as it is used by hand.</summary>
        static void Brush()
        {
            var rock = Array.FindAll(Moon.Things, t => t.Kind == "rock")[300];
            Vector3 before = rock.transform.position; float ground = Moon.GroundAt(before);
            var land = Moon.Land; var size = land.terrainData.size;
            var paint = TerrainPaintUtility.GetBuiltinPaintMaterial();
            for (int dab = 0; dab < 12; dab++)
            {
                var uv = new Vector2((before.x + dab - 6 - Ground.MinX) / size.x, (before.z - Ground.MinZ) / size.z);
                var brush = TerrainPaintUtility.CalculateBrushTransform(land, uv, 40, 0);
                var context = TerrainPaintUtility.BeginPaintHeightmap(land, brush.GetBrushXYBounds());
                paint.SetTexture("_BrushTex", Texture2D.whiteTexture);
                paint.SetVector("_BrushParams", new Vector4(0.0008f, 0, 0, 0));
                TerrainPaintUtility.SetupTerrainToolMaterialProperties(context, brush, paint);
                Graphics.Blit(context.sourceRenderTexture, context.destinationRenderTexture, paint, (int)TerrainBuiltinPaintMaterialPasses.RaiseLowerHeight);
                TerrainPaintUtility.EndPaintHeightmap(context, "Test");
            }
            Debug.Log($"SELFTEST during the stroke the ground seems {Moon.GroundAt(before) - ground:0.00} m higher");
            PaintContext.ApplyDelayedActions();
            Moon.Settle();
            float up = Moon.GroundAt(before) - ground, by = rock.transform.position.y - before.y;
            Check(up > 1 && Mathf.Abs(up - by) < 0.03f, $"a rock rises with a brush ({up:0.00} m, {by:0.00} m)");
            int others = Edits.Changes.Count;
            Moon.Save();
            Check(Edits.Changes.Count == others, "nothing else counts as moved after a brush");
        }

        /// <summary>Loads a copy of the real changes and lowers the ground where it buries what is built.</summary>
        public static void GroundBack()
        {
            Moon.Folder = Environment.GetEnvironmentVariable("LOCKEDMOON_MAP");
            Moon.Load();
            Debug.Log($"SELFTEST {Moon.BuriedBuildings()} places before");
            Moon.Uncover();
            Debug.Log("SELFTEST " + Moon.Save());
            Check(Moon.BuriedBuildings() == 0, "nothing is buried");
            Debug.Log(_bad == 0 ? "SELFTEST PASSED" : "SELFTEST FAILED");
            EditorApplication.Exit(_bad);
        }

        static double gone_West, gone_North;
        static bool Same(byte[] a, byte[] b) { if (a.Length != b.Length) return false; for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false; return true; }

        static void Take(string folder)
        {
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.farClipPlane = 6000; camera.backgroundColor = new Color(0.1f, 0.12f, 0.2f); camera.clearFlags = CameraClearFlags.SolidColor; camera.fieldOfView = 65;
            var target = new RenderTexture(1100, 620, 24);
            camera.targetTexture = target;
            void Shot(string name, double west, double north, float up, float pitch, float turn)
            {
                double x = Ground.CentreX + north, z = Ground.CentreZ + west;
                camera.transform.SetPositionAndRotation(new Vector3((float)x, (float)Edits.Height(x, z) + up, (float)z), Quaternion.Euler(pitch, turn, 0));
                camera.Render();
                RenderTexture.active = target;
                var picture = new Texture2D(1100, 620, TextureFormat.RGB24, false);
                picture.ReadPixels(new Rect(0, 0, 1100, 620), 0, 0); picture.Apply();
                File.WriteAllBytes(Path.Combine(folder, name + ".png"), picture.EncodeToPNG());
            }
            Shot("editor-halfway", 40, -240, 14, 20, 215); Shot("editor-day", 420, 215, 12, 15, 330); Shot("editor-valley", -170, -340, 25, 12, 160); Shot("editor-high", 0, -300, 700, 50, 90);
        }
    }
}
