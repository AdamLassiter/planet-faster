using System.Collections.Generic;
using HarmonyLib;
using SpaceCraft;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

namespace PlanetFaster.Patches;

[HarmonyPatch]
internal static class ObjectHidingPatches
{
    static readonly List<MeshOccluder> _batch = new List<MeshOccluder>();
    static readonly List<Vector3> _positions = new List<Vector3>();
    static readonly List<int> _rayOf = new List<int>(); // -1: too far away, hidden without a ray

    /// <summary>
    /// Same walk as vanilla, but all rays are cast together before any building is shown or hidden.
    /// Showing a mesh doesn't affect colliders, so the order makes no difference.
    /// </summary>
    [HarmonyPrefix, HarmonyPatch(typeof(MeshOccluderHandler), nameof(MeshOccluderHandler.ProcessSomeRenderers))]
    static bool Process(MeshOccluderHandler __instance, int objectsThisFrame, Vector3 position)
    {
        var h = __instance;
        if (!Settings.ObjectHiding || !h.isWorking) return true;
        var all = h._meshOccluders;
        if (h._currentIndexOfOccluders >= all.Count) h.AllRenderersProcessed();
        if (all.Count == 0) return false;
        if (h._currentIndexOfOccluders == 0)
        {
            h._lastCheckedPosition = h._playerObject.transform.position;
            h._activeRenderersCount = 0;
        }

        _batch.Clear(); _positions.Clear(); _rayOf.Clear();
        int mask = MeshOccluderHandler._occlusionMask, rays = 0;
        float cull = h.distanceCull;
        bool finished = false;
        for (int i = 0; i < objectsThisFrame; i++)
        {
            var o = all[h._currentIndexOfOccluders];
            if (o != null)
            {
                var p = o.transform.position;
                bool far = math.distancesq(p, position) > cull * cull;
                _batch.Add(o); _positions.Add(p); _rayOf.Add(far ? -1 : rays);
                if (!far) rays++;
                h._currentIndexOfOccluders++;
            }
            else all.RemoveAt(h._currentIndexOfOccluders);
            if (h._currentIndexOfOccluders >= all.Count) { finished = true; break; }
        }

        var commands = new NativeArray<RaycastCommand>(rays, Allocator.TempJob);
        var hits = new NativeArray<RaycastHit>(rays, Allocator.TempJob);
        try
        {
            if (rays > 0)
            {
                if (Physics.autoSyncTransforms) Physics.SyncTransforms(); // a single ray does this by itself
                var query = new QueryParameters(mask, false, QueryTriggerInteraction.UseGlobal, Physics.queriesHitBackfaces);
                for (int i = 0; i < _batch.Count; i++)
                {
                    if (_rayOf[i] < 0) continue;
                    Vector3 d = _positions[i] - position;
                    float length = d.magnitude;
                    commands[_rayOf[i]] = new RaycastCommand(position, length > 0f ? d / length : Vector3.forward, query, length);
                }
                RaycastCommand.ScheduleBatch(commands, hits, 16, 1).Complete();
            }
            for (int i = 0; i < _batch.Count; i++)
            {
                bool hidden = _rayOf[i] < 0 || hits[_rayOf[i]].colliderEntityId != default;
                if (Settings.Check)
                {
                    bool expected = _rayOf[i] < 0 || Physics.Linecast(position, _positions[i], out _, mask);
                    Checks.Report("object hiding", expected == hidden, $"at {_positions[i]} from {position}: hidden {hidden}, vanilla {expected}");
                    hidden = expected;
                }
                _batch[i].SetRenderersStatus(!hidden);
                if (!hidden) h._activeRenderersCount += _batch[i].GetRenderersCount();
            }
        }
        finally { commands.Dispose(); hits.Dispose(); }
        if (finished) h.AllRenderersProcessed();
        return false;
    }
}
