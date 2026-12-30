using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LockedMoon.Editor
{
    /// <summary>What can be seen but not changed: caves, limbs, wrecks, floating ground, water, ore, and where somebody has built.</summary>
    static class Sights
    {
        public static readonly string[] Groups = { "Caves, arches and wrecks", "What closes caves", "Great limbs", "Small limbs", "Floating ground", "Water when full", "Ore", "Built on in Chill-1", "Lowgate and the regions", "The mine" };
        static readonly bool[] Shown = { true, false, false, true, true, false, false, true, true, false };

        static readonly Color Rock = new Color(0.5f, 0.47f, 0.45f), Soil = new Color(0.4f, 0.41f, 0.43f), Flesh = new Color(0.36f, 0.2f, 0.4f), Metal = new Color(0.45f, 0.47f, 0.5f);

        public static Transform Find(string group) { var root = Moon.Root; return root != null ? root.transform.Find(Moon.SightsName + "/" + group) : null; }

        public static Mesh ToMesh(Shapes.Shape shape, string name)
        {
            var points = new Vector3[shape.Points.Length / 3];
            for (int i = 0; i < points.Length; i++) points[i] = new Vector3(shape.Points[i * 3], shape.Points[i * 3 + 1], shape.Points[i * 3 + 2]);
            var mesh = new Mesh { name = name, indexFormat = points.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16, vertices = points, triangles = shape.Triangles };
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        public static void AddTo(Transform root)
        {
            var sights = new GameObject(Moon.SightsName).transform;
            sights.SetParent(root, false);
            var groups = Array.ConvertAll(Groups, name => { var g = new GameObject(name).transform; g.SetParent(sights, false); return g; });
            Transform Show(int group, string name, Shapes.Shape shape, Color colour) => Calculate.Draw(groups[group], name, ToMesh(shape, name), Models.Paint(colour));

            foreach (var h in Hollows.All)
            {
                if (h.Cave) { Show(0, "Roof", Shapes.Roof(h, true), Soil); Show(0, "Ceiling", Shapes.Roof(h, false), Rock); }
                if (h.Closed == Hollows.Plug.None) continue;
                var at = h.Points[h.PlugAt];
                Show(1, h.Closed + ", opens at " + h.Opens.ToString("0.#e0"), Shapes.Plug(h), h.Closed == Hollows.Plug.Flesh ? Flesh : h.Closed == Hollows.Plug.Ice ? new Color(0.7f, 0.85f, 1f) : Rock).position =
                    new Vector3((float)(Ground.CentreX + at.north), (float)h.Floor[h.PlugAt], (float)(Ground.CentreZ + at.west));
            }
            foreach (var f in Formations.All) if (f.Kind == Formations.Kind.Arch) Show(0, "Arch", Formations.Arch(f), Rock);
            foreach (var chasm in Chasms.All) Show(2, "Limb over the " + chasm.Name, Shapes.Limb(chasm), Flesh);
            for (int i = 0; i < Tendrils.Land.Count; i++) Show(3, "Small limb", Tendrils.Shape(Tendrils.Land[i], i), Flesh);
            foreach (var shape in Tendrils.AroundEye()) Show(3, "Limb by the eye", shape, Flesh);
            foreach (var chunk in Chunks.All) Show(4, "Floating ground", Shapes.Chunk(chunk), Rock).position = new Vector3((float)chunk.X, (float)chunk.Top, (float)chunk.Z);
            foreach (var shape in Tendrils.Ways()) Show(4, "Way", shape, Flesh);
            foreach (var water in Waters.All)
            {
                var sheet = Calculate.Draw(groups[5], water.Name, Models.Cube, Models.Paint(new Color(0.2f, 0.5f, 0.75f, 0.45f), "", 0.8f));
                sheet.position = new Vector3((float)(Ground.CentreX + water.North), (float)water.Full - 0.05f, (float)(Ground.CentreZ + water.West));
                sheet.localScale = new Vector3((float)water.HalfNorth * 2, 0.1f, (float)water.HalfWest * 2);
            }
            AddOre(groups[6]);
            AddBuilt(groups[7]);
            AddLater(groups[8]);
            AddMine(groups[9]);
            for (int i = 0; i < Groups.Length; i++) groups[i].gameObject.SetActive(Shown[i]);
            SceneVisibilityManager.instance.DisablePicking(sights.gameObject, true);
        }

        static Material Skin(Later.Skin skin) => skin switch
        {
            Later.Skin.Rust => Models.Paint(new Color(0.47f, 0.27f, 0.17f)), Later.Skin.Teal => Models.Paint(new Color(0.24f, 0.4f, 0.41f)), Later.Skin.White => Models.Paint(new Color(0.66f, 0.65f, 0.6f)),
            Later.Skin.Concrete => Models.Paint(new Color(0.38f, 0.37f, 0.36f)), Later.Skin.Glass => Models.Paint(new Color(0.03f, 0.045f, 0.05f), "", 0.95f), Later.Skin.Bone => Models.Paint(new Color(0.72f, 0.68f, 0.58f), "", 0.25f),
            Later.Skin.Sea => Models.Paint(new Color(0.5f, 0.7f, 0.84f), "", 0.82f), Later.Skin.Ice => Models.Paint(new Color(0.55f, 0.74f, 0.86f, 0.72f), "", 0.85f), Later.Skin.Stone => Models.Paint(new Color(0.2f, 0.2f, 0.22f)), Later.Skin.Flesh => Models.Paint(Flesh, "", 0.5f), Later.Skin.Dark => Models.Paint(new Color(0.1f, 0.1f, 0.11f)),
            Later.Skin.Sinter => Models.Paint(new Color(0.62f, 0.58f, 0.51f), "", 0.4f), Later.Skin.Pool => Models.Paint(new Color(0.05f, 0.4f, 0.46f), "", 0.95f), Later.Skin.WarmPool => Models.Paint(new Color(0.55f, 0.28f, 0.07f), "", 0.95f), Later.Skin.Glow => Models.Glow(new Color(0.35f, 0.85f, 0.75f)),
            _ => Models.Paint(new Color(0.33f, 0.33f, 0.35f), "", 0.35f),
        };

        /// <summary>How far the moon has come in what is shown: things that come later or have gone by then are left out.</summary>
        public static readonly double Index = double.TryParse(Environment.GetEnvironmentVariable("LOCKEDMOON_INDEX"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double index) ? index : Stages.Life;
        static bool There(double from, double until) => Index >= from && (until <= 0 || Index < until);

        /// <summary>What lies and grows on the ground around a place.</summary>
        public static Transform Cover(Vector3 at)
        {
            var root = new GameObject("Ground cover").transform;
            int west = (int)Math.Floor((at.z - Ground.CentreZ) / LockedMoon.Cover.Tile), north = (int)Math.Floor((at.x - Ground.CentreX) / LockedMoon.Cover.Tile);
            for (int i = -4; i <= 4; i++) for (int j = -4; j <= 4; j++)
            {
                if (i * i + j * j > 18) continue;
                var items = LockedMoon.Cover.Of(west + i, north + j);
                foreach (var pair in LockedMoon.Cover.Merge(items, Index))
                    Calculate.Draw(root, pair.Key.ToString(), ToMesh(pair.Value, "Cover"), pair.Key switch { LockedMoon.Cover.Look.Dark => Models.Paint(new Color(0.05f, 0.045f, 0.05f), "", 0.8f), LockedMoon.Cover.Look.Sulfur => Models.Paint(new Color(0.56f, 0.48f, 0.2f)), LockedMoon.Cover.Look.Frost => Models.Paint(new Color(0.82f, 0.9f, 0.98f), "", 0.6f), LockedMoon.Cover.Look.Dry => Models.Paint(new Color(0.36f, 0.3f, 0.24f)), LockedMoon.Cover.Look.Glow => Models.Glow(new Color(0.25f, 0.7f, 0.65f)), LockedMoon.Cover.Look.Water => Models.Paint(new Color(0.05f, 0.075f, 0.09f), "", 0.95f), _ => Models.Paint(new Color(0.36f, 0.34f, 0.33f)) });
                if (i * i + j * j > 7) continue;
                foreach (var item in items)
                {
                    if (item.Kind < LockedMoon.Cover.FirstPlant || !item.There(Index)) continue;
                    var one = new GameObject(item.Kind.ToString()).transform; one.SetParent(root, false);
                    one.SetPositionAndRotation(new Vector3((float)item.X, (float)item.Y - 0.04f, (float)item.Z), Quaternion.Euler(0, (float)item.Turn, 0));
                    one.localScale = Vector3.one * (float)(item.Size * Math.Max(0.15, Plants.Grown(item.From, Index)));
                    Calculate.ShowNew(one, "building", LockedMoon.Cover.Model(item.Kind), "");
                }
            }
            for (int i = 0; i < 3; i++)
            {
                var tuft = ToMesh(LockedMoon.Cover.Tuft(i), "Hairs");
                foreach (var hair in Hairs ??= LockedMoon.Cover.Hairs())
                {
                    if (hair.Seed % 3 != i || !hair.There(Index) || Math.Abs(hair.X - at.x) + Math.Abs(hair.Z - at.z) > 70) continue;
                    var one = Calculate.Draw(root, "Hairs", tuft, Models.Paint(new Color(0.13f, 0.1f, 0.11f), "", 0.5f));
                    one.SetPositionAndRotation(new Vector3((float)hair.X, (float)hair.Y, (float)hair.Z), Quaternion.Euler(0, (float)hair.Turn, 0)); one.localScale = Vector3.one * (float)hair.Size;
                }
            }
            return root;
        }
        static List<LockedMoon.Cover.Item> Hairs;

        static void AddLater(Transform parent)
        {
            foreach (var place in Later.All)
            {
                var group = new GameObject(place.Name ?? "Under Lowgate").transform;
                group.SetParent(parent, false);
                foreach (var part in place.Parts) if (There(part.From, part.Until)) Calculate.Draw(group, part.Name, ToMesh(part.Shape, part.Name), Skin(part.Skin));
                var meshes = place.Shapes.ConvertAll(s => ToMesh(s.shape, "Shape"));
                foreach (var c in place.Copies)
                {
                    if (!There(c.From, c.Until)) continue;
                    var one = Calculate.Draw(group, "Copy", meshes[c.Shape], Skin(place.Shapes[c.Shape].skin));
                    one.SetPositionAndRotation(new Vector3((float)c.X, (float)c.Y, (float)c.Z), Quaternion.Euler(0, (float)c.Turn, 0) * Quaternion.Euler((float)c.Tilt, 0, 0));
                    one.localScale = Vector3.one * (float)c.Size;
                }
                Transform At(string name, double west, double north, double up) { var one = new GameObject(name).transform; one.SetParent(group, false); one.position = new Vector3((float)(Ground.CentreX + north), (float)up, (float)(Ground.CentreZ + west)); return one; }
                foreach (var prop in place.Props) if (There(prop.From, prop.Until)) { var one = At(prop.Model, prop.West, prop.North, prop.Up); one.rotation = Quaternion.Euler(0, (float)prop.Turn, 0) * Quaternion.Euler((float)prop.Tilt, 0, 0); one.localScale = Vector3.one * (float)(prop.Size * (prop.From > 0 ? Math.Max(0.12, Plants.Grown(prop.From, Index)) : 1)); Calculate.ShowNew(one, "building", prop.Model, ""); }
                foreach (var note in place.Notes) Calculate.ShowNew(At("Note: " + note.Log.Sender, note.Log.West, note.Log.North, note.Up), "note", "", "");
                foreach (var chest in place.Chests) Calculate.ShowNew(At("Box", chest.Box.West, chest.Box.North, chest.Up), chest.Box.Gold ? "gold" : "chest", "", "");
                foreach (var board in place.Boards) { var one = At("Sign", board.West, board.North, board.Up); one.rotation = Quaternion.Euler(0, (float)board.Turn, 0); Calculate.ShowNew(one, "board", "", board.Text); }
                foreach (var lamp in place.Lamps) { var bulb = Calculate.Draw(group, "Lamp", Models.Ball, Models.Glow(new[] { Color.white, new Color(1f, 0.93f, 0.8f), new Color(1f, 0.55f, 0.15f), new Color(0.3f, 0.65f, 1f), new Color(0.72f, 0.36f, 1f) }[lamp.Crew])); bulb.position = new Vector3((float)(Ground.CentreX + lamp.North), (float)lamp.Up, (float)(Ground.CentreZ + lamp.West)); bulb.localScale = Vector3.one * 0.28f; }
            }
        }

        static void AddMine(Transform parent)
        {
            Material rock = Models.Paint(new Color(0.34f, 0.31f, 0.29f)), flesh = Skin(Later.Skin.Flesh);
            foreach (var piece in Mine.Walls())
            {
                var normals = new Vector3[piece.Normals.Length / 3];
                for (int i = 0; i < normals.Length; i++) normals[i] = new Vector3(piece.Normals[i * 3], piece.Normals[i * 3 + 1], piece.Normals[i * 3 + 2]);
                foreach (bool soft in new[] { false, true })
                {
                    if ((soft ? piece.Flesh : piece.Rock).Length == 0) continue;
                    var mesh = ToMesh(new Shapes.Shape { Points = soft ? piece.Skin : piece.Points, Triangles = soft ? piece.Flesh : piece.Rock }, "Tunnel");
                    mesh.normals = normals;
                    Calculate.Draw(parent, "Tunnel", mesh, soft ? flesh : rock);
                }
            }
            foreach (var gate in Mine.Gates)
            {
                if (gate.Steel && Models.Find(Stock.Gate) != null)
                {
                    var door = new GameObject("Closed until " + gate.Opens.ToString("0.#e0")).transform; door.SetParent(parent, false);
                    door.SetPositionAndRotation(new Vector3((float)(Ground.CentreX + gate.North), (float)gate.Up - 0.4f, (float)(Ground.CentreZ + gate.West)), Quaternion.LookRotation(new Vector3((float)gate.DirNorth, 0, (float)gate.DirWest)) * Quaternion.Euler(0, 90, 0));
                    door.localScale = Vector3.one * (float)Mine.GateSize; Calculate.ShowNew(door, "building", Stock.Gate, "");
                    continue;
                }
                var one = Calculate.Draw(parent, "Closed until " + gate.Opens.ToString("0.#e0"), ToMesh(gate.Steel ? Beams.Door(gate.Half, gate.High) : Mine.Folds(gate.Half, gate.High, 0), "Gate"), gate.Steel ? Skin(Later.Skin.Rust) : flesh);
                one.SetPositionAndRotation(new Vector3((float)(Ground.CentreX + gate.North), (float)gate.Up, (float)(Ground.CentreZ + gate.West)), Quaternion.LookRotation(new Vector3((float)gate.DirNorth, 0, (float)gate.DirWest)));
            }
            Calculate.Draw(parent, "Heart", ToMesh(Mine.Heart(), "Heart"), flesh).position = new Vector3((float)(Ground.CentreX + Mine.HeartNorth), (float)Mine.HeartUp, (float)(Ground.CentreZ + Mine.HeartWest));
            foreach (var strand in Mine.Strands()) Calculate.Draw(parent, "Strand", ToMesh(strand, "Strand"), flesh);
        }

        /// <summary>Small double pyramids in one mesh for each ore.</summary>
        static void AddOre(Transform parent)
        {
            var kinds = new Dictionary<string, List<Vector3>>();
            foreach (var ore in Deposits.AtStart()) { if (!kinds.TryGetValue(ore.Group, out var list)) kinds[ore.Group] = list = new List<Vector3>(); list.Add(new Vector3(ore.X, (float)(ore.Y + Edits.Lift(ore.X, ore.Z)) + 0.5f, ore.Z)); }
            int n = 0;
            foreach (var pair in kinds)
            {
                var points = new List<Vector3>(); var faces = new List<int>();
                var corners = new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
                foreach (var at in pair.Value)
                {
                    int f = points.Count;
                    foreach (var c in corners) points.Add(at + c * 0.55f);
                    foreach (int i in new[] { 0, 4, 3, 0, 2, 4, 0, 5, 2, 0, 3, 5, 1, 3, 4, 1, 4, 2, 1, 2, 5, 1, 5, 3 }) faces.Add(f + i);
                }
                var mesh = new Mesh { name = pair.Key, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = points.ToArray(), triangles = faces.ToArray() };
                mesh.RecalculateNormals(); mesh.RecalculateBounds();
                Calculate.Draw(parent, pair.Key, mesh, Models.Glow(Color.HSVToRGB(n++ / (float)kinds.Count, 0.75f, 1)));
            }
        }

        /// <summary>Yellow plates where something is built. The ground may not rise above them.</summary>
        static void AddBuilt(Transform parent)
        {
            string file = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "..", "tests", "built.txt"));
            if (!System.IO.File.Exists(file)) return;
            foreach (string line in System.IO.File.ReadAllLines(file))
            {
                if (line.Length == 0 || line[0] == '#') continue;
                var parts = Array.ConvertAll(line.Split(' '), s => double.Parse(s, System.Globalization.CultureInfo.InvariantCulture));
                var plate = Calculate.Draw(parent, "Built here", Models.Cube, Models.Paint(new Color(1f, 0.8f, 0.1f, 0.5f)));
                plate.position = new Vector3((float)(Ground.CentreX + parts[1]), (float)parts[2] + 0.15f, (float)(Ground.CentreZ + parts[0]));
                plate.localScale = new Vector3(4, 0.3f, 4);
            }
        }
    }
}
