using SpaceCraft;
using UnityEngine;

namespace PlanetFaster;

/// <summary>The physics search of MachineGetInRange.GetGroupsInRange, for the planet you are on.</summary>
internal static class NearbyObjects
{
    static int _mask;

    /// <summary>Colliders in range in the engine's order. The array is reused by the next call.</summary>
    public static int Overlap(Vector3 center, float range, ref Collider[] colliders)
    {
        if (_mask == 0) _mask = ~LayerMask.GetMask(GameConfig.commonIgnoredAndWater);
        int n;
        while ((n = Physics.OverlapSphereNonAlloc(center, range, colliders, _mask)) >= colliders.Length)
            colliders = new Collider[colliders.Length * 2];
        return n;
    }
}
