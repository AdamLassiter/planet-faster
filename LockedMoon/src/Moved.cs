using UnityEngine;

namespace LockedMoon;

/// <summary>Puts a calculated thing where the map editor has moved it.</summary>
class Moved
{
    public bool Gone;
    Vector3 _from, _to, _size;
    Quaternion _turn;

    public static Vector3 Foot(Edits.Pose p)
    {
        double x = Ground.CentreX + p.North, z = Ground.CentreZ + p.West;
        return new Vector3((float)x, (float)(Edits.Height(x, z) + p.Above), (float)z);
    }

    public static Quaternion Turn(Edits.Pose p) => Quaternion.Euler((float)p.TiltX, (float)p.Turn, (float)p.TiltZ);
    public static Vector3 Size(Edits.Pose p) => new Vector3((float)p.SizeX, (float)p.SizeY, (float)p.SizeZ);

    /// <summary>What was done to a thing, or null if it is where it was calculated.</summary>
    public static Moved Of(string kind, double west, double north)
    {
        var change = Edits.Find(kind, west, north);
        if (change == null) return null;
        if (change.Gone) return new Moved { Gone = true };
        double x = Ground.CentreX + north, z = Ground.CentreZ + west;
        return new Moved { _from = new Vector3((float)x, (float)Edits.Height(x, z), (float)z), _to = Foot(change.Pose), _turn = Turn(change.Pose), _size = Size(change.Pose) };
    }

    public Vector3 At(Vector3 place) => _to + _turn * Vector3.Scale(place - _from, _size);
    public Quaternion Turned(Quaternion turn) => _turn * turn;

    public void Apply(Transform part)
    {
        part.SetPositionAndRotation(At(part.position), _turn * part.rotation);
        // Things are only made larger or smaller as a whole, except for slabs, which don't turn on the way.
        part.localScale = Vector3.Scale(part.localScale, _size);
    }

    /// <summary>Moves what has been added to a parent since it had so many children.</summary>
    public void Since(Transform parent, int before) { for (int i = before; i < parent.childCount; i++) Apply(parent.GetChild(i)); }
}
