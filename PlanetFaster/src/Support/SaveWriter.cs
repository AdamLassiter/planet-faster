using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using SpaceCraft;
using UnityEngine;

namespace PlanetFaster;

/// <summary>
/// The two big parts of a save file, objects and inventories: copied out of the game on the main thread, and turned into
/// the text JSONExport.SaveToJson would write on any thread.
/// </summary>
internal sealed class SaveWriter
{
    /// <summary>Everything JsonablesHelper.WorldObjectToJsonable reads.</summary>
    internal struct Obj
    {
        public int Id, LinkedInventory, Planet, LinkedPlanet, Growth, Setting, TraitType, TraitValue, LinkedObject;
        public string Group, Text;
        public int[] SecondaryInventories, Panels;
        public Group[] LinkedGroups;
        public Vector3 Position;
        public Quaternion Rotation;
        public Color Color;
        public float Hunger;
        public Vector2Int Count;
    }

    /// <summary>Everything JsonablesHelper.InventoryToJsonable reads. Its items are a slice of the shared list.</summary>
    internal struct Inv
    {
        public int Id, Size, Priority, FirstItem, ItemCount;
        public Group[] Demand, Supply;
    }

    public readonly List<Obj> Objects = new List<Obj>();
    public readonly List<Inv> Inventories = new List<Inv>();
    public readonly List<int> Items = new List<int>();

    public void Clear() { Objects.Clear(); Inventories.Clear(); Items.Clear(); }

    // ---- main thread

    public void Copy(Dictionary<int, WorldObject> objects, Dictionary<int, Inventory> inventories)
    {
        Clear();
        if (Objects.Capacity < objects.Count) Objects.Capacity = objects.Count + objects.Count / 8;
        foreach (var kv in objects)
            if (!kv.Value.GetDontSaveMe()) Add(kv.Value);
        foreach (var kv in inventories)
            if (kv.Value != null && kv.Value.GetId() >= 0) Add(kv.Value);
    }

    void Add(WorldObject wo) => Objects.Add(new Obj
    {
        Id = wo.GetId(), Group = wo.GetGroup().id, LinkedInventory = wo.GetLinkedInventoryId(),
        SecondaryInventories = Copied(wo.GetSecondaryInventoriesId()), LinkedGroups = Copied(wo.GetLinkedGroups()),
        Position = wo.GetPosition(), Rotation = wo.GetRotation(), Planet = wo.GetPlanetHash(), LinkedPlanet = wo.GetPlanetLinkedHash(),
        Color = wo.GetColor(), Text = wo.GetText(), Panels = Copied(wo.GetPanelsId()), Growth = Mathf.RoundToInt(wo.GetGrowth()),
        Setting = wo.GetSetting(), TraitType = (int)wo.GetGeneticTraitType(), TraitValue = wo.GetGeneticTraitValue(),
        Hunger = wo.GetHunger(), Count = wo.GetCount(), LinkedObject = wo.GetLinkedWorldObject(),
    });

    void Add(Inventory inventory)
    {
        var items = inventory.GetInsideWorldObjects();
        int first = Items.Count, count = items.Count;
        for (int i = 0; i < count; i++) Items.Add(items[i].GetId());
        var logistics = inventory.GetLogisticEntity();
        Inventories.Add(new Inv
        {
            Id = inventory.GetId(), Size = inventory.GetSize(), Priority = logistics.GetPriority(), FirstItem = first, ItemCount = count,
            Demand = Copied(logistics.GetDemandGroups()), Supply = Copied(logistics.GetSupplyGroups()),
        });
    }

    static T[] Copied<T>(ICollection<T> list)
    {
        if (list == null || list.Count == 0) return null;
        var copy = new T[list.Count];
        list.CopyTo(copy, 0);
        return copy;
    }

    // ---- any thread

    /// <summary>One part of the file the way JSONExport.SaveStringsInFile writes it.</summary>
    public static void Part(TextWriter w, Action<TextWriter> content)
    {
        w.Write('\r');
        content(w);
        w.Write("\r@");
    }

    public void WriteObjects(TextWriter w)
    {
        for (int i = 0; i < Objects.Count; i++)
        {
            if (i > 0) w.Write("|\n");
            Write(w, Objects[i]);
        }
    }

    public void WriteInventories(TextWriter w)
    {
        for (int i = 0; i < Inventories.Count; i++)
        {
            if (i > 0) w.Write("|\n");
            Write(w, Inventories[i]);
        }
    }

    /// <summary>Fields in the order of JsonableWorldObject, without the ones JSONExport removes for having their default value.</summary>
    internal static void Write(TextWriter w, in Obj o)
    {
        if (o.Hunger != 0f || !Plain(o.Text)) { w.Write(ByUnity(o)); return; }
        w.Write("{\"id\":"); w.Write(o.Id);
        w.Write(",\"gId\":\""); w.Write(o.Group); w.Write('"');
        Number(w, "liId", o.LinkedInventory);
        Text(w, "siIds", Joined(o.SecondaryInventories));
        Text(w, "liGrps", Joined(o.LinkedGroups));
        Text(w, "pos", Exactly(o.Position) ? "" : Unless("0,0,0", DataTreatments.Vector3ToString(o.Position)));
        Text(w, "rot", Exactly(o.Rotation) ? "" : Unless("0,0,0,0", DataTreatments.QuaternionToString(o.Rotation)));
        Number(w, "planet", o.Planet);
        Number(w, "liPlanet", o.LinkedPlanet);
        Text(w, "pnls", Joined(o.Panels));
        Text(w, "color", o.Color.r == 0f && o.Color.g == 0f && o.Color.b == 0f && o.Color.a == 0f ? "" : DataTreatments.ColorToString(o.Color));
        Text(w, "text", o.Text);
        Number(w, "grwth", o.Growth);
        Number(w, "set", o.Setting);
        Number(w, "trtInd", o.TraitType);
        Number(w, "trtVal", o.TraitValue);
        if (o.Count.x != 0 || o.Count.y != 0) Text(w, "count", DataTreatments.Vector2IntToString(o.Count));
        Number(w, "linkedWo", o.LinkedObject);
        w.Write('}');
    }

    void Write(TextWriter w, in Inv v)
    {
        w.Write("{\"id\":"); w.Write(v.Id);
        w.Write(",\"woIds\":\"");
        for (int i = 0; i < v.ItemCount; i++)
        {
            if (i > 0) w.Write(',');
            w.Write(Items[v.FirstItem + i]);
        }
        w.Write("\",\"size\":"); w.Write(v.Size);
        if (v.Demand != null || v.Supply != null || v.Priority != 0) // vanilla only leaves out all three together
        {
            w.Write(",\"demandGrps\":\""); w.Write(Joined(v.Demand));
            w.Write("\",\"supplyGrps\":\""); w.Write(Joined(v.Supply));
            w.Write("\",\"priority\":"); w.Write(v.Priority);
        }
        w.Write('}');
    }

    static void Number(TextWriter w, string name, int value)
    {
        if (value == 0) return;
        w.Write(",\""); w.Write(name); w.Write("\":"); w.Write(value);
    }

    static void Text(TextWriter w, string name, string value)
    {
        if (string.IsNullOrEmpty(value)) return;
        w.Write(",\""); w.Write(name); w.Write("\":\""); w.Write(value); w.Write('"');
    }

    static bool Exactly(Vector3 v) => v.x == 0f && v.y == 0f && v.z == 0f;
    static bool Exactly(Quaternion q) => q.x == 0f && q.y == 0f && q.z == 0f && q.w == 0f;
    static string Unless(string removed, string value) => value == removed ? "" : value;
    static string Joined(int[] ids) => ids == null ? "" : string.Join(",", ids);
    static string Joined(Group[] groups) => groups == null ? "" : GroupsHandler.GetGroupsStringIds(groups);

    /// <summary>True if JSON writes the text unchanged.</summary>
    static bool Plain(string text)
    {
        if (text == null) return true;
        foreach (char c in text)
            if (c < ' ' || c > '~' || c == '"' || c == '\\' || c == '/' || c == '|' || c == '<' || c == '>' || c == '&' || c == '\'') return false;
        return true;
    }

    /// <summary>The rare object with a typed text or a decimal number goes the vanilla way. JsonUtility may be used on any thread.</summary>
    static string ByUnity(in Obj o) => Clean(JsonUtility.ToJson(new JsonableWorldObject(o.Id, o.Group, o.LinkedInventory, Joined(o.SecondaryInventories),
        Joined(o.LinkedGroups), DataTreatments.Vector3ToString(o.Position), DataTreatments.QuaternionToString(o.Rotation), o.Planet, o.LinkedPlanet,
        DataTreatments.ColorToString(o.Color), o.Text, Joined(o.Panels), o.Growth, o.Setting, o.TraitType, o.TraitValue, o.Hunger,
        DataTreatments.Vector2IntToString(o.Count), o.LinkedObject)));

    static readonly string[] _defaults =
    {
        ",\"demandGrps\":\"\",\"supplyGrps\":\"\",\"priority\":0", ",\"set\":0", ",\"grwth\":0", ",\"hunger\":0.0", ",\"trtVal\":0", ",\"trtInd\":0",
        ",\"siIds\":\"\"", ",\"pnls\":\"\"", ",\"color\":\"\"", ",\"text\":\"\"", ",\"liGrps\":\"\"", ",\"liId\":0", ",\"pos\":\"0,0,0\"",
        ",\"rot\":\"0,0,0,0\"", ",\"planet\":0", ",\"liPlanet\":0", ",\"count\":\"0,0\"", ",\"linkedWo\":0",
    };

    /// <summary>What JSONExport.SaveStringsInFile does to the text, for one part.</summary>
    public static string Clean(string part)
    {
        var text = new StringBuilder(part).Replace("|", "|\n");
        foreach (var d in _defaults) text.Replace(d, "");
        return JsonableGameState.CleanSaveStringOfVariables(text.ToString());
    }
}
