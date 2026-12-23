using System.Collections.Generic;
using SpaceCraft;

namespace PlanetFaster;

/// <summary>
/// The first objects that complete a recipe, taken in the order they are offered. Vanilla collects everything in range
/// first and then walks it in that same order, so both pick the same objects.
/// </summary>
internal sealed class RecipePicker
{
    readonly List<Group> _missing = new List<Group>();
    HashSet<WorldObject> _picked;

    public bool Done => _missing.Count == 0;

    public void Start(List<Group> recipe, HashSet<WorldObject> picked)
    {
        _missing.Clear();
        _missing.AddRange(recipe);
        _picked = picked;
    }

    /// <summary>Index of a group in the missing ingredients, or -1. Groups have no equality of their own.</summary>
    public int Find(Group group)
    {
        for (int i = 0; i < _missing.Count; i++) if (ReferenceEquals(_missing[i], group)) return i;
        return -1;
    }

    public void Take(WorldObject wo, int missing)
    {
        if (_picked.Add(wo)) _missing.RemoveAt(missing); // an inventory can be reached twice
    }

    /// <summary>What vanilla's CraftIfPossible picks from everything in range.</summary>
    public static List<WorldObject> PickVanilla(IEnumerable<WorldObject> inRange, List<Group> recipe)
    {
        var missing = new List<Group>(recipe);
        var picked = new List<WorldObject>();
        foreach (var wo in inRange)
        {
            if (!missing.Contains(wo.GetGroup())) continue;
            missing.Remove(wo.GetGroup());
            picked.Add(wo);
            if (missing.Count == 0) break;
        }
        return picked;
    }
}
