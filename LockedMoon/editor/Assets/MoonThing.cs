using UnityEngine;

/// <summary>Something on the moon that can be moved, copied or deleted. Its child "Look" is only for display.</summary>
[SelectionBase, DisallowMultipleComponent]
public class MoonThing : MonoBehaviour
{
    [HideInInspector] public string Kind;
    /// <summary>The calculated place of a thing that isn't new, by which it is known.</summary>
    [HideInInspector] public double West, North;
    [HideInInspector] public bool New;
    [HideInInspector] public int Id;
    /// <summary>Which rock or building, whose lamp, what is in the chest, or who wrote the note.</summary>
    [HideInInspector] public string What = "";
    [HideInInspector] public string Text = "";
    /// <summary>How it stood when it was loaded.</summary>
    [HideInInspector] public Vector3 Start, StartTurn, StartSize;
    [HideInInspector] public float StartAbove;
    /// <summary>Where it was last seen, and the height of the ground there.</summary>
    [HideInInspector] public Vector3 Known;
    [HideInInspector] public float Under;
}
