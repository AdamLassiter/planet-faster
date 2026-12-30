using System;
using UnityEngine;

namespace LockedMoon;

/// <summary>Builds what was added in the map editor.</summary>
static class AddedScene
{
    public static void AddTo(Transform world, WaymarkScene marks, WaymarkScene.Quarry quarry)
    {
        if (Edits.New.Count == 0) return;
        var parent = new GameObject("LockedMoon additions").transform;
        parent.SetParent(world, false);
        int built = 0;
        foreach (var added in Edits.New)
        {
            Vector3 foot = Moved.Foot(added.Pose), size = Moved.Size(added.Pose);
            var turn = Moved.Turn(added.Pose);
            try
            {
                switch (added.Kind)
                {
                    case "rock": marks.AddRock(parent, quarry, added.What, foot, turn, size); break;
                    case "lamp": marks.AddLamp(foot, turn, int.Parse(added.What), true); break;
                    case "board": marks.AddBoard(foot, turn, added.Text); break;
                    case "building": RuinScene.AddModel(parent, added.What, foot, turn, size); break;
                    case "slab": RuinScene.AddSlab(parent, foot, turn, size); break;
                    case "note": RuinScene.AddNote(parent, Edits.Note(added).Id, foot, turn); break;
                    default: if (Edits.IsChest(added.Kind)) RuinScene.AddPrize(parent, foot, Edits.Chest(added), turn); else throw new InvalidOperationException($"no such thing as {added.Kind}"); break;
                }
                built++;
            }
            catch (Exception e) { Plugin.Log.LogWarning($"Number {added.Id}, a {added.Kind}, is missing. {e.Message}"); }
        }
        Plugin.Log.LogInfo($"Added {built} things from the map editor.");
    }
}
