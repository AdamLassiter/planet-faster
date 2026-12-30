using System;
using System.Collections.Generic;
using SpaceCraft;
using UnityEngine;

namespace LockedMoon;

/// <summary>Puts the ruins into the scene. The buildings are only the look of the game's own, without anything that works,
/// so they mean nothing to the network or the save. The chests are the game's own, like those in its wrecks.</summary>
static class RuinScene
{
    static Material _slab, _tablet;

    public static void AddTo(Transform world, Material model)
    {
        if (_slab == null)
        {
            _slab = Sleeper.Plainly(model, new Color(0.8f, 0.8f, 0.85f), 0.35f);
            if (HollowScene.Hull != null) { _slab.SetTexture("_BaseMap", HollowScene.Hull.GetTexture("_BaseMap")); _slab.SetTextureScale("_BaseMap", Vector2.one); }
            _tablet = Sleeper.Plainly(model, new Color(0.1f, 0.35f, 0.4f), 0.8f);
        }
        var ruins = new GameObject("LockedMoon ruins").transform;
        ruins.SetParent(world, false);
        Moon.WriteNotes();
        var failed = new HashSet<string>();
        int pieces = 0;
        foreach (var site in Ruins.Sites)
        {
            var parent = new GameObject(site.Name).transform;
            parent.SetParent(ruins, false);
            foreach (var piece in site.Pieces) if (Try(piece.Model ?? "slab", () => AddPiece(parent, site, piece))) pieces++;
            foreach (var log in site.Logs) Try("log", () => AddLog(parent, site, log));
            foreach (var (number, west, north) in site.Slots) Try("container for an ending", () => AddSlot(parent, site, number, west, north));
            foreach (var (starts, west, north) in site.Buttons) Try("button", () => AddButton(parent, site, starts, west, north));
            foreach (var chest in site.Chests)
            {
                var moved = Moved.Of("chest", site.West + chest.West, site.North + chest.North);
                if (moved == null) Try("chest", () => AddChest(parent, site, chest));
                else if (!moved.Gone) Try("chest", () => AddChest(parent, moved.At(At(site, chest.West, chest.North)), chest, 0, moved.Turned(Quaternion.Euler(0, chest.Id * 47 % 360, 0))));
            }
        }
        Plugin.Log.LogInfo($"Built the ruins from {pieces} pieces.");

        bool Try(string what, Action action)
        {
            try { action(); return true; }
            catch (Exception e) { if (failed.Add(what)) Plugin.Log.LogWarning($"A {what} is missing from the ruins. {e}"); return false; }
        }
    }

    static Vector3 At(Ruins.Site site, double west, double north) =>
        new Vector3((float)(Ground.CentreX + site.North + north), (float)Edits.Height(Ground.CentreX + site.North + north, Ground.CentreZ + site.West + west), (float)(Ground.CentreZ + site.West + west));

    static void AddPiece(Transform parent, Ruins.Site site, Ruins.Piece piece)
    {
        var place = At(site, piece.West, piece.North);
        var moved = Moved.Of(piece.Model ?? "slab", site.West + piece.West, site.North + piece.North);
        if (moved != null && moved.Gone) return;
        if (piece.Model == null)
        {
            var slab = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            slab.SetParent(parent, false);
            slab.localScale = new Vector3((float)piece.Wide, (float)piece.High, (float)piece.Deep);
            // Wide from north to south, or across the bridge when it lies flat.
            slab.rotation = Quaternion.Euler((float)piece.Tilt, (float)piece.Turn + (piece.High < 1 ? 90 : 0), 0);
            slab.position = place + Vector3.up * (float)(piece.High / 2 - piece.Sink);
            Plate(slab);
            moved?.Apply(slab);
            return;
        }
        var look = AddModel(parent, piece.Model, place + Vector3.down * (float)piece.Sink, Quaternion.Euler((float)piece.Tilt, (float)piece.Turn, (float)piece.Lean), Vector3.one * (float)piece.Scale, model => Doorway(model, site, piece));
        moved?.Apply(look);
    }

    public static void AddSlab(Transform parent, Vector3 foot, Quaternion turn, Vector3 size)
    {
        var slab = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
        slab.SetParent(parent, false);
        slab.localScale = size;
        slab.SetPositionAndRotation(foot + turn * Vector3.up * (size.y / 2), turn);
        Plate(slab);
    }

    /// <summary>Gives a cube the plates of the wrecks, in the size that they have there.</summary>
    static void Plate(Transform cube)
    {
        cube.GetComponent<MeshRenderer>().sharedMaterial = _slab;
        var mesh = cube.GetComponent<MeshFilter>().mesh; // its own
        Vector3[] points = mesh.vertices, normals = mesh.normals;
        var uv = new Vector2[points.Length];
        for (int i = 0; i < uv.Length; i++)
        {
            var p = Vector3.Scale(points[i], cube.localScale);
            uv[i] = (Mathf.Abs(normals[i].y) > 0.5f ? new Vector2(p.x, p.z) : Mathf.Abs(normals[i].x) > 0.5f ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y)) / 4;
        }
        mesh.uv = uv;
        mesh.RecalculateTangents();
    }

    /// <summary>The look of one of the game's buildings, with the middle of its foot at a place.</summary>
    public static Transform AddModel(Transform parent, string id, Vector3 place, Quaternion turn, Vector3 size, Func<Transform, Panel> doorway = null)
    {
        if (Nature.Has(id))
        {
            var plant = NatureScene.Take(id, parent) ?? throw new InvalidOperationException($"no {id}");
            plant.SetPositionAndRotation(place, turn);
            plant.localScale = size;
            return plant;
        }
        bool borrowed = Borrowed.Has(id);
        var group = borrowed ? null : GroupsHandler.GetGroupViaId(id) ?? throw new InvalidOperationException($"no {id}");
        var look = borrowed ? Borrowed.Take(id) : new GameObject(id).transform;
        try
        {
            var model = borrowed ? null : group.GetAssociatedGameObject().transform;
            if (!borrowed) Copy(model, look, Vector3.zero, Quaternion.identity, 0, id == "pod" ? doorway != null ? doorway(model) : Doorway(model, null, new Ruins.Piece { Turn = turn.eulerAngles.y }) : null);
            var renderers = look.GetComponentsInChildren<MeshRenderer>();
            if (renderers.Length == 0) throw new InvalidOperationException($"nothing to see in {id}");
            var bounds = SupplyLook.Around(look, renderers);
            // Turned and tilted around the middle of its foot.
            var foot = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            foreach (Transform part in look) part.localPosition -= foot;
            if (borrowed) Solidify(look, id, bounds.size);
            look.SetParent(parent, false);
            look.localScale = size;
            look.SetPositionAndRotation(place, turn);
            if (id == "pod")
            {
                // Somebody left a light on.
                var lamp = new GameObject("Lamp").AddComponent<Light>();
                lamp.transform.SetParent(look, false);
                lamp.transform.localPosition = Vector3.up * (bounds.size.y * 0.7f);
                lamp.color = new Color(1f, 0.82f, 0.6f);
                lamp.range = 9;
                lamp.intensity = 3;
            }
            var levels = look.gameObject.AddComponent<LODGroup>(); // hides it far away
            if (renderers.Length < 20) levels.SetLODs(new[] { new LOD(0.012f, renderers) });
            else // what is small in a large building can't be seen from far away
            {
                var large = Array.FindAll(renderers, r => { var s = r.bounds.size; return Mathf.Max(s.x, s.y, s.z) > 2.2f; });
                levels.SetLODs(large.Length == 0 ? new[] { new LOD(0.012f, renderers) } : new[] { new LOD(0.22f, renderers), new LOD(0.015f, large) });
            }
            levels.RecalculateBounds();
            return look;
        }
        catch { UnityEngine.Object.Destroy(look.gameObject); throw; }
    }

    /// <summary>Some of what the game only shows from afar can't be touched there, or only its top. Here somebody walks up to it.</summary>
    static void Solidify(Transform look, string id, Vector3 size)
    {
        if (id == "Reactor_05_Front")
        {
            var body = new GameObject("Solid").AddComponent<CapsuleCollider>();
            body.transform.SetParent(look, false);
            body.transform.localPosition = Vector3.up * size.y / 2;
            body.height = size.y; body.radius = Mathf.Min(size.x, size.z) * 0.46f;
        }
        else if (id == "P_Reactor_02")
        {
            var box = new GameObject("Solid").AddComponent<BoxCollider>();
            box.transform.SetParent(look, false);
            box.center = Vector3.up * size.y / 2; box.size = size;
        }
        else if (id == "P_Circular_Plateform_02")
            for (int i = 0; i < 6; i++) // together they have twelve sides
            {
                var side = new GameObject("Solid").AddComponent<BoxCollider>();
                side.transform.SetParent(look, false);
                side.transform.localPosition = Vector3.up * size.y / 2;
                side.transform.localRotation = Quaternion.Euler(0, i * 30, 0);
                side.size = new Vector3(size.x * 0.966f, size.y, size.x * 0.259f);
            }
    }

    /// <summary>The wall of a pod that gets the door: the one with the most room in front of it.</summary>
    static Panel Doorway(Transform model, Ruins.Site site, Ruins.Piece piece)
    {
        Panel best = null;
        float most = -1;
        var turn = Quaternion.Euler(0, (float)piece.Turn, 0);
        foreach (var panel in model.GetComponentsInChildren<Panel>(true))
        {
            if (!panel.subPanelType.ToString().StartsWith("Wall")) continue;
            var out_ = turn * (panel.transform.position - model.position);
            out_.y = 0;
            // North is x, west is z.
            var front = new Vector3((float)piece.North, 0, (float)piece.West) + out_.normalized * 7;
            float room = 100;
            if (site != null) foreach (var other in site.Pieces) if (!other.Equals(piece)) room = Mathf.Min(room, Vector3.Distance(front, new Vector3((float)other.North, 0, (float)other.West)));
            if (room > most) { most = room; best = panel; }
        }
        return best;
    }

    /// <summary>Copies what can be seen and touched of a building, and none of its scripts. "Scenery" is its name if it comes from another scene.</summary>
    public static void Copy(Transform model, Transform to, Vector3 offset, Quaternion turn, int depth, Panel doorway = null, string scenery = null)
    {
        var coarse = new HashSet<Renderer>();
        foreach (var levels in model.GetComponentsInChildren<LODGroup>(true))
        {
            var lods = levels.GetLODs();
            for (int i = 1; i < lods.Length; i++) foreach (var r in lods[i].renderers) if (r != null && Array.IndexOf(lods[0].renderers, r) < 0) coarse.Add(r);
        }
        var origin = model.position;
        foreach (var part in model.GetComponentsInChildren<Transform>(true))
        {
            if (Hidden(part, model, scenery)) continue;
            var position = offset + turn * (part.position - origin);
            var door = depth > 0 ? part.GetComponentInParent<Door>(true) : null;
            if (door != null && door.transform.parent != null) // it stands open
            {
                var axis = door.tranfsormIndex == 0 ? Vector3.right : door.tranfsormIndex == 1 ? Vector3.up : Vector3.forward;
                position += turn * door.transform.parent.TransformVector(axis * door.translateValue * 0.94f);
            }
            var rotation = turn * part.rotation;
            if (depth == 0 && part.TryGetComponent<Panel>(out var panel)) // walls and floors are filled in by the game later
            {
                var wall = Managers.GetManager<PanelsResources>().GetPanelGameObject(panel == doorway ? DataConfig.BuildPanelSubType.WallDoor : panel.subPanelType);
                if (wall != null) Copy(wall.transform, to, position, rotation * Quaternion.Inverse(wall.transform.rotation), 1);
            }
            var filter = part.GetComponent<MeshFilter>();
            var renderer = part.GetComponent<MeshRenderer>();
            bool seen = filter != null && filter.sharedMesh != null && renderer != null && renderer.enabled && !coarse.Contains(renderer);
            bool solid = false;
            foreach (var c in part.GetComponents<Collider>()) solid |= !c.isTrigger;
            if (!seen && !solid) continue;
            var copy = new GameObject(part.name);
            copy.transform.SetParent(to, false);
            copy.transform.localPosition = position;
            copy.transform.localRotation = rotation;
            copy.transform.localScale = part.lossyScale;
            if (seen)
            {
                copy.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                var shown = copy.AddComponent<MeshRenderer>();
                shown.sharedMaterials = renderer.sharedMaterials;
                shown.shadowCastingMode = renderer.shadowCastingMode;
            }
            foreach (var c in part.GetComponents<Collider>())
            {
                if (c.isTrigger) continue;
                if (c is BoxCollider box) { var b = copy.AddComponent<BoxCollider>(); b.center = box.center; b.size = box.size; }
                else if (c is CapsuleCollider capsule) { var b = copy.AddComponent<CapsuleCollider>(); b.center = capsule.center; b.radius = capsule.radius; b.height = capsule.height; b.direction = capsule.direction; }
                else if (c is SphereCollider sphere) { var b = copy.AddComponent<SphereCollider>(); b.center = sphere.center; b.radius = sphere.radius; }
                else if (c is MeshCollider mesh && mesh.sharedMesh != null) { var b = copy.AddComponent<MeshCollider>(); b.sharedMesh = mesh.sharedMesh; }
            }
        }
    }

    /// <summary>Parts that a building only has while it is placed, or that belong to how it works.</summary>
    static bool Hidden(Transform part, Transform root, string scenery)
    {
        for (var t = part; t != null; t = t.parent)
        {
            if (t.GetComponent<DestroyIfNotInGhost>() != null || t.name.StartsWith("Trigger") || t.name.StartsWith("Deconstruct") || t.name.StartsWith("Snap") || t.name == "Volumes" || t.name.StartsWith("Canvas")) return true;
            // What can be used or taken belongs to the place that it comes from.
            if (scenery != null && t != root && (Stock.Leaf(t.name, scenery) || scenery != Stock.Gate && t.GetComponent<WorldObjectFromScene>() != null)) return true;
            if (t == root) return !t.gameObject.activeSelf && part != root;
            if (!t.gameObject.activeSelf && !(scenery != null && Stock.Hull(t.name))) return true;
        }
        return false;
    }

    static void AddLog(Transform parent, Ruins.Site site, Ruins.Log log)
    {
        var moved = Moved.Of("note", site.West + log.West, site.North + log.North);
        if (moved != null && moved.Gone) return;
        int before = parent.childCount;
        AddNote(parent, log.Id, At(site, log.West, log.North), Quaternion.Euler(0, (log.Id.Length * 67) % 360, 0));
        moved?.Since(parent, before);
    }

    const string Screen = "BaseScreenSmall";

    /// <summary>A post with one of the game's own message screens. Without that there is a plain tablet.</summary>
    public static void AddNote(Transform parent, string id, Vector3 foot, Quaternion turn)
    {
        var post = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
        post.name = "Log post";
        post.SetParent(parent, false);
        post.localScale = new Vector3(0.12f, 1.3f, 0.12f);
        post.SetPositionAndRotation(foot + turn * Vector3.up * 0.45f, turn);
        Plate(post);
        var tablet = GameObject.CreatePrimitive(PrimitiveType.Cube);
        tablet.SetActive(false);
        tablet.name = id;
        tablet.transform.SetParent(parent, false);
        tablet.transform.localScale = new Vector3(0.62f, 0.05f, 0.42f);
        tablet.transform.SetPositionAndRotation(post.position + turn * Vector3.up * 0.72f, turn * Quaternion.Euler(28, 0, 0));
        tablet.GetComponent<MeshRenderer>().sharedMaterial = _tablet;
        var read = tablet.AddComponent<ActionReadble>();
        read.messageData = Messages.Find(id);
        read.modelToHover = tablet;
        if (Borrowed.Has(Screen))
            try
            {
                var screen = AddModel(parent, Screen, post.position + turn * new Vector3(0, 0.5f, 0.1f), turn, Vector3.one * 0.8f);
                foreach (var c in screen.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(c);
                tablet.GetComponent<MeshRenderer>().enabled = false;
                tablet.transform.localScale = new Vector3(1, 0.75f, 0.3f);
                tablet.transform.SetPositionAndRotation(post.position + turn * Vector3.up * 0.88f, turn);
                read.modelToHover = screen.gameObject;
            }
            catch (Exception e) { Plugin.Log.LogWarning($"No screen for a note. {e.Message}"); }
        var glow = new GameObject("Glow").AddComponent<Light>();
        glow.transform.SetParent(parent, false);
        glow.transform.position = tablet.transform.position + Vector3.up * 0.5f;
        glow.type = LightType.Point;
        glow.color = new Color(0.4f, 0.9f, 1f);
        glow.range = 7;
        glow.intensity = 2;
        tablet.SetActive(true);
    }

    static void AddButton(Transform parent, Ruins.Site site, Outcome starts, double west, double north)
    {
        var button = GameObject.CreatePrimitive(starts == Outcome.None ? PrimitiveType.Cylinder : PrimitiveType.Cube);
        button.SetActive(false);
        button.name = "Button " + starts;
        button.transform.SetParent(parent, false);
        button.transform.localScale = starts == Outcome.None ? new Vector3(0.35f, 0.8f, 0.35f) : new Vector3(0.8f, 1.2f, 0.5f);
        button.transform.position = At(site, west, north) + Vector3.up * 0.5f;
        button.GetComponent<MeshRenderer>().sharedMaterial = _tablet;
        var press = button.AddComponent<Press>();
        press.Starts = starts;
        press.modelToHover = button;
        button.SetActive(true);
    }

    static void AddSlot(Transform parent, Ruins.Site site, int number, double west, double north)
    {
        var slot = Ending.Find(number);
        int items = 0;
        foreach (var (_, count) in slot.Needs) items += count;
        var box = AddChest(parent, site, new Ruins.Chest { Id = Ending.ContainerId(number), West = west, North = north, Loot = new string[0] }, items);
        var accepts = box.AddComponent<InventoryAuthorizedGroups>();
        accepts._authorizedGroups = Choice.Accepted(slot);
        accepts._unauthorizedGroups = new HashSet<Group>();
        foreach (var part in box.GetComponentsInChildren<ActionDeconstructible>(true)) UnityEngine.Object.DestroyImmediate(part.gameObject); // it can't be taken away
        box.transform.parent.gameObject.SetActive(true);
        AddLog(parent, site, new Ruins.Log { Id = Messages.SlotText(number), West = west + 1.6, North = north + 1.2 });
    }

    static GameObject AddChest(Transform parent, Ruins.Site site, Ruins.Chest chest, int size = 0) => AddChest(parent, At(site, chest.West, chest.North) + Vector3.up * 0.02f, chest, size);

    /// <summary>A chest that isn't on the ground.</summary>
    public static void AddPrize(Transform parent, Vector3 place, Ruins.Chest chest, Quaternion? turn = null) { try { AddChest(parent, place, chest, 0, turn); } catch (Exception e) { Plugin.Log.LogWarning($"No chest at {place}. {e}"); } }

    static GameObject AddChest(Transform parent, Vector3 place, Ruins.Chest chest, int size, Quaternion? turn = null)
    {
        string id = chest.Gold ? "GoldenContainer" : chest.Safe ? "WreckSafe" : "ProceduralWreckContainer1";
        var model = GroupsHandler.GetGroupViaId(id)?.GetAssociatedGameObject();
        if (model == null) throw new InvalidOperationException($"no {id}");
        var holder = new GameObject("Chest " + chest.Id);
        holder.SetActive(false); // nothing in it starts before it is filled
        holder.transform.SetParent(parent, false);
        var box = UnityEngine.Object.Instantiate(model, place, turn ?? Quaternion.Euler(0, chest.Id * 47 % 360, 0), holder.transform);
        box.GetComponent<WorldUniqueId>().ChangeWorldObjectIdLive(chest.Id);
        var origin = box.GetComponent<WorldObjectFromScene>();
        origin.randomAppearance = false;
        origin.SetDoNotRandomize();
        var contents = box.GetComponent<InventoryFromScene>();
        contents.size = size > 0 ? size : Math.Max(12, chest.Loot.Length);
        contents.everyTimeGroups = new List<GroupData>();
        foreach (string item in chest.Loot)
        {
            var group = GroupsHandler.GetGroupViaId(item);
            if (group != null) contents.everyTimeGroups.Add(group.GetGroupData());
            else Plugin.Log.LogWarning($"There is no {item} for a chest.");
        }
        contents.someTimesGroups = new List<GroupData>();
        contents.additiveLootTable = null;
        contents.additiveLootNumber = contents.terraStageLootAdded = 0;
        contents.hasWorldInstanceLoot = false;
        if (box.TryGetComponent<InventoryLootDependingOnGameSettings>(out var extra)) UnityEngine.Object.DestroyImmediate(extra);
        if (size == 0) holder.SetActive(true);
        return box;
    }
}
