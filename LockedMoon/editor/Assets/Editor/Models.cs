using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace LockedMoon.Editor
{
    /// <summary>Reads what tools/export-models.py copied from the installed game.</summary>
    static class Models
    {
        public class Model { public Mesh Mesh; public Material[] Looks; }
        public class Shape { public string Name; public bool Boulder; public Model Model; }

        static readonly Dictionary<string, Model> Known = new Dictionary<string, Model>();
        static readonly Dictionary<string, Texture2D> Pictures = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Material> Painted = new Dictionary<string, Material>();
        static List<Shape> _claws, _boulders;
        static Material _cold, _glass;
        static Mesh _cube, _ball;

        static string Folder => Environment.GetEnvironmentVariable("LOCKEDMOON_MODELS") ?? Path.Combine(Application.dataPath, "Game~");
        public static bool Any => File.Exists(Path.Combine(Folder, "rocks.txt"));

        public static Mesh Cube => _cube != null ? _cube : _cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        public static Mesh Ball => _ball != null ? _ball : _ball = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");

        public static Texture2D Picture(string file)
        {
            if (string.IsNullOrEmpty(file)) return null;
            if (Pictures.TryGetValue(file, out var picture) && picture != null) return picture;
            string path = Path.Combine(Folder, file);
            if (!File.Exists(path)) return null;
            picture = new Texture2D(2, 2, TextureFormat.RGBA32, true) { name = file, wrapMode = TextureWrapMode.Repeat, anisoLevel = 4 };
            picture.LoadImage(File.ReadAllBytes(path));
            return Pictures[file] = picture;
        }

        public static Material Paint(Color colour, string picture = "", float smooth = 0.1f)
        {
            string key = colour + picture + smooth;
            if (Painted.TryGetValue(key, out var material) && material != null) return material;
            material = new Material(Shader.Find("Standard")) { name = "Paint", color = colour, mainTexture = Picture(picture), enableInstancing = true };
            material.SetFloat("_Glossiness", smooth);
            if (colour.a < 1)
            {
                material.SetFloat("_Mode", 3);
                material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                material.SetInt("_ZWrite", 0);
                material.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                material.renderQueue = 3000;
            }
            return Painted[key] = material;
        }

        /// <summary>Bright without any light on it.</summary>
        public static Material Glow(Color colour)
        {
            string key = "glow" + colour;
            if (Painted.TryGetValue(key, out var material) && material != null) return material;
            return Painted[key] = new Material(Shader.Find("Unlit/Color")) { name = "Glow", color = colour, enableInstancing = true };
        }

        /// <summary>Leaves are cut out of their picture.</summary>
        static Material Leafy(Material from)
        {
            string key = "leafy" + from.color + (from.mainTexture != null ? from.mainTexture.name : "");
            if (Painted.TryGetValue(key, out var material) && material != null) return material;
            material = new Material(from) { renderQueue = 2450 };
            material.SetFloat("_Mode", 1); material.SetFloat("_Cutoff", 0.4f); material.EnableKeyword("_ALPHATEST_ON"); material.SetOverrideTag("RenderType", "TransparentCutout");
            return Painted[key] = material;
        }

        /// <summary>A model as one mesh, or null if it wasn't copied.</summary>
        public static Model Find(string file)
        {
            if (Known.TryGetValue(file, out var model) && model != null && model.Mesh != null) return model;
            string path = Path.Combine(Folder, file + ".model");
            if (!File.Exists(path)) return null;
            var points = new List<Vector3>(); var normals = new List<Vector3>(); var uvs = new List<Vector2>();
            var faces = new Dictionary<Material, List<int>>();
            using (var r = new BinaryReader(File.OpenRead(path)))
                for (int parts = r.ReadInt32(); parts > 0; parts--)
                {
                    int count = r.ReadInt32(), subs = r.ReadInt32(), first = points.Count;
                    for (int i = 0; i < count; i++) points.Add(new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()));
                    for (int i = 0; i < count; i++) normals.Add(new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()));
                    for (int i = 0; i < count; i++) uvs.Add(new Vector2(r.ReadSingle(), r.ReadSingle()));
                    for (; subs > 0; subs--)
                    {
                        int length = r.ReadInt32();
                        var colour = new Color(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                        var look = Paint(colour, System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32())), 0.25f);
                        if (Nature.Has(file)) look = Leafy(look);
                        if (!faces.TryGetValue(look, out var list)) faces[look] = list = new List<int>();
                        for (int i = 0; i < length; i++) list.Add(first + r.ReadInt32());
                    }
                }
            // Like in the game, what comes from its other places has two sides.
            if (Stock.Has(file))
            {
                int count = points.Count;
                for (int i = 0; i < count; i++) { points.Add(points[i]); normals.Add(-normals[i]); uvs.Add(uvs[i]); }
                foreach (var list in faces.Values) for (int i = 0, l = list.Count; i < l; i += 3) { list.Add(count + list[i]); list.Add(count + list[i + 2]); list.Add(count + list[i + 1]); }
            }
            var mesh = new Mesh { name = file, indexFormat = points.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetUVs(0, uvs);
            mesh.subMeshCount = faces.Count;
            var looks = new Material[faces.Count];
            int n = 0;
            foreach (var pair in faces) { mesh.SetTriangles(pair.Value, n); looks[n++] = pair.Key; }
            mesh.RecalculateBounds();
            return Known[file] = new Model { Mesh = mesh, Looks = looks };
        }

        static void Rocks()
        {
            if (_claws != null && _claws.TrueForAll(s => s.Model.Mesh != null) && _cold != null && _glass != null) return;
            _claws = new List<Shape>(); _boulders = new List<Shape>();
            _cold = Paint(new Color(0.75f, 0.88f, 1f)); _glass = Paint(new Color(0.035f, 0.045f, 0.05f), "", 0.95f);
            if (!Any) return;
            foreach (string line in File.ReadAllLines(Path.Combine(Folder, "rocks.txt")))
            {
                var parts = line.Split('\t');
                if (parts.Length < 2) continue;
                if (parts[0] == "cold") { _cold = Paint(Color.white, parts[1], 0.6f); continue; }
                var model = Find(Path.GetFileNameWithoutExtension(parts[2]));
                if (model != null) (parts[0] == "claw" ? _claws : _boulders).Add(new Shape { Name = parts[1] + "|" + model.Mesh.vertexCount, Boulder = parts[0] != "claw", Model = model });
            }
        }

        public static List<Shape> Claws { get { Rocks(); return _claws; } }
        public static List<Shape> Boulders { get { Rocks(); return _boulders; } }

        /// <summary>The surface of a rock: Warm, Cold or Glass.</summary>
        public static Material[] Surface(string look, Shape shape) { Rocks(); return look == "Glass" ? new[] { _glass } : look == "Cold" ? new[] { _cold } : shape.Model.Looks; }

        public static TerrainLayer[] Ground()
        {
            var layers = new TerrainLayer[3];
            string path = Path.Combine(Folder, "ground.txt");
            var lines = File.Exists(path) ? File.ReadAllLines(path) : new string[0];
            for (int i = 0; i < 3; i++)
            {
                var parts = i < lines.Length ? lines[i].Split('\t') : new[] { "", "8" };
                float size = Mathf.Max(4, float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture));
                var picture = Picture(parts[0]);
                if (picture == null) { picture = new Texture2D(1, 1); picture.SetPixel(0, 0, i == 0 ? new Color(0.45f, 0.38f, 0.33f) : i == 1 ? new Color(0.62f, 0.6f, 0.57f) : new Color(0.55f, 0.55f, 0.56f)); picture.Apply(); }
                layers[i] = new TerrainLayer { name = "Ground " + i, diffuseTexture = picture, tileSize = new Vector2(size, size) };
            }
            return layers;
        }

        /// <summary>The names of the buildings that can be placed.</summary>
        public static string[] Buildings()
        {
            if (!Directory.Exists(Folder)) return new string[0];
            var all = new List<string>();
            foreach (string file in Directory.GetFiles(Folder, "*.model")) { string name = Path.GetFileNameWithoutExtension(file); if (!name.StartsWith("rock-") && name != "ProceduralWreckContainer1" && name != "GoldenContainer" && name != "WreckSafe") all.Add(name); }
            all.Sort(StringComparer.OrdinalIgnoreCase);
            return all.ToArray();
        }
    }
}
