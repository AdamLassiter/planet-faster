using System;
using System.Collections.Generic;
using UnityEngine;

namespace LockedMoon.Editor
{
    /// <summary>The things that the mod calculates, and how they look here.</summary>
    static class Calculate
    {
        public class One { public string Kind, Name, What, Text; public double West, North; public Action<Transform> Show; }

        static readonly Color[] Crews = { Color.white, new Color(1f, 0.93f, 0.8f), new Color(1f, 0.55f, 0.15f), new Color(0.3f, 0.65f, 1f), new Color(0.72f, 0.36f, 1f) };
        static readonly Color Metal = new Color(0.3f, 0.3f, 0.32f), Dark = new Color(0.09f, 0.1f, 0.12f), Concrete = new Color(0.35f, 0.34f, 0.33f);

        /// <summary>One entry for each kind and place.</summary>
        public static List<One> All()
        {
            var all = new List<One>(); var known = new HashSet<string>();
            void Add(One one) { if (known.Add(Edits.Key(one.Kind, one.West, one.North))) all.Add(one); }

            foreach (var rock in Waymarks.Rocks())
            {
                bool boulder = rock.Look == Waymarks.Look.Warm && rock.Wide > 1.1 && Models.Boulders.Count > 0;
                var shape = boulder ? Models.Boulders[rock.Kind % Models.Boulders.Count] : Models.Claws.Count > 0 ? Models.Claws[rock.Kind % Models.Claws.Count] : null;
                string what = rock.Look + "|" + (shape != null ? shape.Name : "");
                double up = rock.Y - Edits.Height(rock.X, rock.Z);
                Add(new One { Kind = "rock", What = what, Name = rock.Look == Waymarks.Look.Cold ? "Ice" : rock.Look == Waymarks.Look.Glass ? "Glass" : "Rock", West = rock.Z - Ground.CentreZ, North = rock.X - Ground.CentreX, Show = look =>
                {
                    float high = (float)rock.High, wide = boulder ? high : high * (float)rock.Wide;
                    var inner = Child(look, new Vector3(0, (float)up, 0), Quaternion.Euler((float)rock.Tilt, (float)rock.Turn, 0), new Vector3(wide, high, wide));
                    Rock(inner, what);
                } });
            }
            foreach (var lamp in Waymarks.Lamps)
                Add(new One { Kind = "lamp", What = lamp.Crew.ToString(), Name = lamp.Lit ? "Lamp" : "Broken lamp", West = lamp.West, North = lamp.North, Show = look => { look.localRotation = Quaternion.Euler(lamp.Lit ? 0 : 13, (float)(lamp.West * 7 % 360), 0); Lamp(look, lamp.Crew, lamp.Lit); } });
            foreach (var beacon in Waymarks.Beacons)
                Add(new One { Kind = "beacon", Name = "Beacon of " + beacon.Place, West = beacon.West, North = beacon.North, Show = look =>
                {
                    for (int leg = 0; leg < 3; leg++) { var out_ = Quaternion.Euler(0, leg * 120, 0) * Vector3.forward; Bar(look, out_ * 2.6f + Vector3.down * 2, out_ * 0.25f + Vector3.up * 24, 0.22f, Metal); }
                    Bulb(look, Vector3.up * 25, 1.4f, beacon.Crew);
                } });
            foreach (var sign in Waymarks.Signs)
            {
                string text = string.Join("\n", Array.ConvertAll(sign.Boards, b => b.Text));
                Add(new One { Kind = "sign", Name = "Sign", Text = text, West = sign.West, North = sign.North, Show = look =>
                {
                    float high = 1.9f + sign.Boards.Length * 0.5f;
                    Box(look, Vector3.up * (high / 2 - 0.3f), new Vector3(0.14f, high + 0.6f, 0.14f), Quaternion.identity, Metal);
                    for (int i = 0; i < sign.Boards.Length; i++)
                    {
                        var towards = new Vector3((float)(sign.Boards[i].TowardsNorth - sign.North), 0, (float)(sign.Boards[i].TowardsWest - sign.West)).normalized;
                        Box(look, Vector3.up * (high - 0.25f - i * 0.5f) + towards * 0.75f, new Vector3(3, 0.42f, 0.07f), Quaternion.LookRotation(Vector3.Cross(towards, Vector3.up)), Dark);
                    }
                } });
            }
            foreach (var site in Ruins.Sites)
            {
                foreach (var piece in site.Pieces)
                {
                    string kind = piece.Model ?? "slab";
                    Add(new One { Kind = kind, What = kind, Name = kind + " (" + site.Name + ")", West = site.West + piece.West, North = site.North + piece.North, Show = look =>
                    {
                        if (piece.Model == null)
                        {
                            var turn = Quaternion.Euler((float)piece.Tilt, (float)piece.Turn + (piece.High < 1 ? 90 : 0), 0);
                            var middle = Vector3.up * (float)(piece.High / 2 - piece.Sink);
                            Slab(Child(look, middle - turn * Vector3.up * (float)piece.High / 2, turn, new Vector3((float)piece.Wide, (float)piece.High, (float)piece.Deep)));
                        }
                        else Building(Child(look, Vector3.down * (float)piece.Sink, Quaternion.Euler((float)piece.Tilt, (float)piece.Turn, (float)piece.Lean), Vector3.one * (float)piece.Scale), piece.Model);
                    } });
                }
                foreach (var chest in site.Chests)
                    Add(new One { Kind = "chest", What = chest.Gold ? "gold" : chest.Safe ? "safe" : "", Name = (chest.Gold ? "Golden box" : chest.Safe ? "Safe" : "Blue box") + " (" + site.Name + ")", West = site.West + chest.West, North = site.North + chest.North,
                        Show = look => { look.localRotation = Quaternion.Euler(0, chest.Id * 47 % 360, 0); Chest(look, chest.Gold ? "gold" : chest.Safe ? "safe" : "chest"); } });
                foreach (var log in site.Logs)
                    Add(new One { Kind = "note", What = log.Sender, Text = log.Text, Name = "Note: " + log.Sender, West = site.West + log.West, North = site.North + log.North, Show = look => { look.localRotation = Quaternion.Euler(0, log.Id.Length * 67 % 360, 0); Note(look); } });
            }
            return all;
        }

        public static string NameOf(string kind, string what) =>
            "New " + (kind == "rock" ? what.StartsWith("Cold") ? "ice" : what.StartsWith("Glass") ? "glass" : "rock" : kind == "building" ? what : kind == "chest" ? "blue box" : kind == "gold" ? "golden box" : kind == "note" ? "note: " + what : kind == "board" ? "sign" : kind);

        /// <summary>A new thing. Its own transform has its whole turn and size.</summary>
        public static void ShowNew(Transform look, string kind, string what, string text)
        {
            var inner = kind == "rock" || kind == "building" || kind == "slab" ? Child(look, Vector3.zero, Quaternion.identity, Vector3.one) : look;
            if (kind == "rock") Rock(inner, what);
            else if (kind == "building") Building(inner, what);
            else if (kind == "slab") Slab(inner);
            else if (kind == "lamp") Lamp(look, int.TryParse(what, out int crew) ? crew : 1, true);
            else if (kind == "note") Note(look);
            else if (kind == "board")
            {
                var lines = (text ?? "").Split('\n');
                float high = 1.9f + lines.Length * 0.5f;
                Box(look, Vector3.up * (high / 2 - 0.3f), new Vector3(0.14f, high + 0.6f, 0.14f), Quaternion.identity, Metal);
                for (int i = 0; i < lines.Length; i++)
                {
                    var middle = Vector3.up * (high - 0.25f - i * 0.5f);
                    Box(look, middle, new Vector3(3, 0.42f, 0.2f), Quaternion.identity, Dark);
                }
            }
            else Chest(look, kind);
        }

        static Transform Child(Transform parent, Vector3 place, Quaternion turn, Vector3 size)
        {
            var child = new GameObject("Shape").transform;
            child.SetParent(parent, false);
            child.localPosition = place; child.localRotation = turn; child.localScale = size;
            return child;
        }

        public static Transform Draw(Transform parent, string name, Mesh mesh, params Material[] looks)
        {
            var part = new GameObject(name).transform;
            part.SetParent(parent, false);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterials = looks;
            return part;
        }

        static void Box(Transform parent, Vector3 place, Vector3 size, Quaternion turn, Color colour)
        {
            var box = Draw(parent, "Box", Models.Cube, Models.Paint(colour));
            box.localPosition = place; box.localRotation = turn; box.localScale = size;
        }

        static void Bar(Transform parent, Vector3 a, Vector3 b, float thick, Color colour) => Box(parent, (a + b) / 2, new Vector3(thick, thick, (b - a).magnitude), Quaternion.LookRotation(b - a), colour);

        static void Bulb(Transform parent, Vector3 place, float size, int crew)
        {
            var bulb = Draw(parent, "Bulb", Models.Ball, Models.Glow(Crews[Mathf.Clamp(crew, 0, 4)]));
            bulb.localPosition = place; bulb.localScale = Vector3.one * size;
        }

        static void Lamp(Transform look, int crew, bool lit)
        {
            Box(look, Vector3.up * 1.4f, new Vector3(0.13f, 4, 0.13f), Quaternion.identity, Metal);
            Box(look, Vector3.up * 3.79f, new Vector3(0.5f, 0.07f, 0.5f), Quaternion.identity, Metal);
            if (lit) Bulb(look, Vector3.up * 3.55f, 0.36f, crew); else Box(look, Vector3.up * 3.55f, new Vector3(0.24f, 0.3f, 0.24f), Quaternion.identity, Dark);
        }

        static void Note(Transform look)
        {
            Box(look, Vector3.up * 0.45f, new Vector3(0.12f, 1.3f, 0.12f), Quaternion.identity, Concrete);
            var screen = Models.Find("BaseScreenSmall");
            if (screen != null) Building(Child(look, new Vector3(0, 0.95f, 0.1f), Quaternion.identity, Vector3.one * 0.8f), "BaseScreenSmall");
            else Box(look, Vector3.up * 1.17f, new Vector3(0.62f, 0.05f, 0.42f), Quaternion.Euler(28, 0, 0), new Color(0.1f, 0.6f, 0.7f));
        }

        static void Slab(Transform look) => Box(look, Vector3.up * 0.5f, Vector3.one, Quaternion.identity, Concrete);

        static void Chest(Transform look, string kind)
        {
            var model = Models.Find(kind == "gold" ? "GoldenContainer" : kind == "safe" ? "WreckSafe" : "ProceduralWreckContainer1");
            if (model != null) Draw(look, "Box", model.Mesh, model.Looks);
            else Box(look, Vector3.up * 0.5f, new Vector3(1.4f, 1, 1.8f), Quaternion.identity, kind == "gold" ? new Color(0.9f, 0.7f, 0.2f) : new Color(0.2f, 0.4f, 0.8f));
        }

        /// <summary>A rock one metre high, with the middle of its foot at zero.</summary>
        static void Rock(Transform look, string what)
        {
            int cut = what.IndexOf('|');
            string kind = what.Substring(0, cut), name = what.Substring(cut + 1);
            var shape = Models.Claws.Find(s => s.Name == name) ?? Models.Boulders.Find(s => s.Name == name);
            if (shape == null) { Box(look, Vector3.up * 0.5f, new Vector3(0.6f, 1, 0.6f), Quaternion.identity, Concrete); return; }
            var bounds = shape.Model.Mesh.bounds;
            var part = Draw(look, "Rock", shape.Model.Mesh, Models.Surface(kind, shape));
            part.localScale = Vector3.one / bounds.size.y;
            part.localPosition = -new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) / bounds.size.y;
        }

        /// <summary>A building with the middle of its foot at zero.</summary>
        static void Building(Transform look, string id)
        {
            var model = Models.Find(id);
            if (model == null) { Box(look, Vector3.up, new Vector3(2, 2, 2), Quaternion.identity, new Color(0.8f, 0.3f, 0.6f)); return; }
            var bounds = model.Mesh.bounds;
            Draw(look, id, model.Mesh, model.Looks).localPosition = -new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            // The walls of a pod are filled in by the game later.
            if (id == "pod") for (int side = 0; side < 4; side++) Box(look, Quaternion.Euler(0, side * 90, 0) * new Vector3(0, 0, 3.6f) + Vector3.up * 2.6f, new Vector3(6.4f, 3.8f, 0.1f), Quaternion.Euler(0, side * 90, 0), new Color(0.75f, 0.76f, 0.78f));
        }
    }
}
