using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using SpaceCraft;
using UnityEngine;

namespace PlanetFaster;

/// <summary>Compares by reference. Unity's own comparison is slower, and calls into the engine for destroyed objects.</summary>
internal sealed class ByReference : IEqualityComparer<object>
{
    public static readonly ByReference Instance = new ByReference();
    bool IEqualityComparer<object>.Equals(object a, object b) => ReferenceEquals(a, b);
    int IEqualityComparer<object>.GetHashCode(object o) => RuntimeHelpers.GetHashCode(o);
}

/// <summary>
/// Which object each collider belongs to and which components it has, kept for one frame. Optimizers standing close together
/// all update in the same frame while a world loads, and nothing they do changes the answers.
/// </summary>
internal static class FrameCache
{
    sealed class Owner { public GroupNetworkBase Object; public int Search; }

    static readonly Dictionary<object, Owner> _byCollider = new Dictionary<object, Owner>(ByReference.Instance);
    static readonly Dictionary<object, Owner> _byObject = new Dictionary<object, Owner>(ByReference.Instance);
    static readonly Dictionary<Type, Dictionary<object, bool>> _has = new Dictionary<Type, Dictionary<object, bool>>();
    static Collider[] _colliders = new Collider[4096];
    static int _frame = -1, _search;

    static void Use()
    {
        if (_frame == Time.frameCount) return;
        Clear();
        _frame = Time.frameCount;
    }

    /// <summary>Also called at the end of the frame, so nothing demolished is kept alive.</summary>
    public static void Clear()
    {
        if (_frame == -1) return;
        _byCollider.Clear(); _byObject.Clear();
        foreach (var d in _has.Values) d.Clear();
        _frame = -1;
    }

    /// <summary>Same objects in the same order as the physics branch of GetGroupsInRange.</summary>
    public static void Search(Vector3 center, float range, List<KeyValuePair<GameObject, Group>> hits)
    {
        Use();
        _search++;
        int n = NearbyObjects.Overlap(center, range, ref _colliders);
        for (int i = 0; i < n; i++)
        {
            var collider = _colliders[i];
            if (collider is null) continue;
            if (!_byCollider.TryGetValue(collider, out var owner)) _byCollider[collider] = owner = OwnerOf(collider);
            if (owner == null || owner.Search == _search) continue;
            owner.Search = _search;
            var o = owner.Object;
            if (!o.IsSpawned || o.GetGroupHash() == 0) continue;
            var group = o.GetGroup();
            if (group != null) hits.Add(new KeyValuePair<GameObject, Group>(o.gameObject, group));
        }
    }

    static Owner OwnerOf(Collider collider)
    {
        var o = collider == null ? null : collider.GetComponentInParent<GroupNetworkBase>();
        if (o == null) return null;
        if (!_byObject.TryGetValue(o, out var owner)) _byObject[o] = owner = new Owner { Object = o };
        return owner;
    }

    public static bool Has<T>(GameObject go)
    {
        Use();
        if (!_has.TryGetValue(typeof(T), out var known)) _has[typeof(T)] = known = new Dictionary<object, bool>(ByReference.Instance);
        if (!known.TryGetValue(go, out bool has)) known[go] = has = go.GetComponent<T>() != null;
        return has;
    }
}
