using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace LockedMoon.Editor
{
    /// <summary>Takes pictures without a window: -executeMethod LockedMoon.Editor.Pictures.Run. LOCKEDMOON_SHOTS names a file with a line for each:
    /// name, metres west and north, height (with a plus: above the ground), pitch, turn, and "dark" for no sun. LOCKEDMOON_PICTURES is the folder for them.</summary>
    static class Pictures
    {
        public static void Run()
        {
            int bad = 0;
            try { All(); } catch (Exception e) { bad = 1; Debug.LogException(e); }
            Debug.Log("SELFTEST pictures done");
            EditorApplication.Exit(bad);
        }

        /// <summary>A picture of every model in the folder that LOCKEDMOON_MODELS names, from outside: -executeMethod LockedMoon.Editor.Pictures.Gallery.</summary>
        public static void Gallery()
        {
            try
            {
                var camera = new GameObject("Camera").AddComponent<Camera>();
                camera.farClipPlane = 3000; camera.backgroundColor = new Color(0.25f, 0.3f, 0.4f); camera.clearFlags = CameraClearFlags.SolidColor; camera.fieldOfView = 45;
                var target = new RenderTexture(660, 480, 24); camera.targetTexture = target;
                var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.transform.rotation = Quaternion.Euler(40, 160, 0); sun.shadows = LightShadows.Soft;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.5f);
                foreach (string path in Directory.GetFiles(Environment.GetEnvironmentVariable("LOCKEDMOON_MODELS"), "*.model"))
                {
                    string name = Path.GetFileNameWithoutExtension(path);
                    var model = Models.Find(name);
                    var one = new GameObject(name); one.AddComponent<MeshFilter>().sharedMesh = model.Mesh; one.AddComponent<MeshRenderer>().sharedMaterials = model.Looks;
                    var b = model.Mesh.bounds;
                    foreach (int side in new[] { 0, 1, 2 })
                    {
                        camera.transform.rotation = Quaternion.Euler(side == 0 ? 22 : side == 1 ? 12 : -25, side == 0 ? 35 : side == 1 ? 215 : 120, 0);
                        camera.transform.position = b.center - camera.transform.forward * b.extents.magnitude * 2.3f;
                        camera.Render();
                        RenderTexture.active = target;
                        var picture = new Texture2D(660, 480, TextureFormat.RGB24, false); picture.ReadPixels(new Rect(0, 0, 660, 480), 0, 0); picture.Apply();
                        File.WriteAllBytes(Path.Combine(Environment.GetEnvironmentVariable("LOCKEDMOON_PICTURES"), "g_" + name + "_" + side + ".png"), picture.EncodeToPNG());
                    }
                    UnityEngine.Object.DestroyImmediate(one);
                }
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); return; }
            EditorApplication.Exit(0);
        }

        static void All()
        {
            Moon.Load();
            Sights.Find("The mine").gameObject.SetActive(true);
            Sights.Find("Built on in Chill-1").gameObject.SetActive(false);
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.farClipPlane = 3000; camera.nearClipPlane = 0.1f; camera.backgroundColor = new Color(0.07f, 0.08f, 0.14f); camera.clearFlags = CameraClearFlags.SolidColor; camera.fieldOfView = 70;
            var target = new RenderTexture(1000, 560, 24); camera.targetTexture = target;
            QualitySettings.pixelLightCount = 12;
            var sun = Array.Find(UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None), l => l.type == LightType.Directional);
            var lamps = new List<Vector3>(); var colours = new List<int>();
            foreach (var place in Later.All) foreach (var l in place.Lamps) { lamps.Add(new Vector3((float)(Ground.CentreX + l.North), (float)l.Up, (float)(Ground.CentreZ + l.West))); colours.Add(l.Crew); }
            var lights = new Light[8];
            for (int i = 0; i < 8; i++) { lights[i] = new GameObject("Lamp").AddComponent<Light>(); lights[i].type = LightType.Point; lights[i].range = 20; lights[i].renderMode = LightRenderMode.ForcePixel; }
            var heart = new GameObject("Heart light").AddComponent<Light>(); heart.type = LightType.Point; heart.range = 60; heart.intensity = 1.6f; heart.color = new Color(1f, 0.35f, 0.3f); heart.renderMode = LightRenderMode.ForcePixel;
            heart.transform.position = new Vector3((float)(Ground.CentreX + Mine.HeartNorth), (float)Mine.HeartUp - 7, (float)(Ground.CentreZ + Mine.HeartWest));
            foreach (string line in File.ReadAllLines(Environment.GetEnvironmentVariable("LOCKEDMOON_SHOTS")))
            {
                var p = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (p.Length < 6) continue;
                double D(int i) => double.Parse(p[i], CultureInfo.InvariantCulture);
                double x = Ground.CentreX + D(2), z = Ground.CentreZ + D(1), y = p[3][0] == '+' ? Edits.Height(x, z) + D(3) : D(3);
                bool dark = p.Length > 6;
                var eye = new Vector3((float)x, (float)y, (float)z);
                sun.enabled = !dark; RenderSettings.ambientLight = dark ? new Color(0.045f, 0.045f, 0.055f) : new Color(0.36f, 0.38f, 0.44f);
                var order = new List<int>(); for (int i = 0; i < lamps.Count; i++) order.Add(i);
                order.Sort((a, b) => (lamps[a] - eye).sqrMagnitude.CompareTo((lamps[b] - eye).sqrMagnitude));
                for (int i = 0; i < 8; i++) { lights[i].transform.position = lamps[order[i]]; lights[i].color = new[] { Color.white, new Color(1f, 0.93f, 0.8f), new Color(1f, 0.55f, 0.15f), new Color(0.3f, 0.65f, 1f), new Color(0.72f, 0.36f, 1f) }[colours[order[i]]]; lights[i].intensity = dark ? 1.3f : 0.6f; }
                camera.transform.SetPositionAndRotation(eye, Quaternion.Euler((float)D(4), (float)D(5), 0));
                var cover = Sights.Cover(eye);
                camera.Render();
                UnityEngine.Object.DestroyImmediate(cover.gameObject);
                RenderTexture.active = target;
                var picture = new Texture2D(1000, 560, TextureFormat.RGB24, false);
                picture.ReadPixels(new Rect(0, 0, 1000, 560), 0, 0); picture.Apply();
                File.WriteAllBytes(Path.Combine(Environment.GetEnvironmentVariable("LOCKEDMOON_PICTURES"), p[0] + ".png"), picture.EncodeToPNG());
            }
        }
    }
}
