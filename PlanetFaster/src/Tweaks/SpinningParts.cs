using System.Runtime.CompilerServices;
using HarmonyLib;
using SpaceCraft;
using UnityEngine;

namespace PlanetFaster.Tweaks;

/// <summary>
/// Fans, rotors and other spinning parts stand still while they are outside the picture. They keep turning when close, as
/// their shadows can still be seen. Parts that carry lights or particles, that also move, or that another camera shows are left alone.
/// </summary>
[HarmonyPatch]
internal static class SpinningParts
{
    sealed class Part { public float Radius = -1f; public int NextCheck; public bool Turns = true; }

    static readonly ConditionalWeakTable<Turn_Move, Part> _parts = new ConditionalWeakTable<Turn_Move, Part>();
    static readonly Vector4[] _planes = new Vector4[6];
    static int _frame = -1;
    static bool _camera;
    static int _layers;
    static Vector3 _eye;

    [HarmonyPrefix, HarmonyPatch(typeof(Turn_Move), nameof(Turn_Move.Update))]
    static bool Turn(Turn_Move __instance)
    {
        var part = _parts.GetOrCreateValue(__instance);
        int frame = Time.frameCount;
        if (frame < part.NextCheck) return part.Turns;
        if (_frame != frame) Look(frame);
        if (part.Radius < 0f) part.Radius = RadiusOf(__instance);
        // Often while hidden, so that nobody sees it start.
        part.Turns = !_camera || part.Radius == 0f || (_layers & (1 << __instance.gameObject.layer)) == 0 || Visible(__instance.transform.position, part.Radius);
        part.NextCheck = frame + (part.Turns ? 10 : 2);
        return part.Turns;
    }

    static void Look(int frame)
    {
        _frame = frame;
        var camera = Camera.main;
        _camera = camera != null;
        if (!_camera) return;
        Planes(camera.projectionMatrix * camera.worldToCameraMatrix);
        _eye = camera.transform.position;
        _layers = camera.cullingMask;
    }

    /// <summary>The six sides of the picture, facing inwards. (The engine's own function can't be called from this mod's framework version.)</summary>
    internal static void Planes(Matrix4x4 m)
    {
        for (int i = 0; i < 6; i++)
        {
            float sign = i % 2 == 0 ? 1f : -1f;
            var p = m.GetRow(3) + sign * m.GetRow(i / 2);
            var normal = new Vector3(p.x, p.y, p.z);
            float length = normal.magnitude;
            _planes[i] = new Vector4(p.x, p.y, p.z, p.w) / length;
        }
    }

    internal static bool Outside(Vector3 center, float reach)
    {
        for (int i = 0; i < 6; i++)
            if (_planes[i].x * center.x + _planes[i].y * center.y + _planes[i].z * center.z + _planes[i].w < -reach) return true;
        return false;
    }

    static bool Visible(Vector3 center, float radius)
    {
        float distance = Vector3.Distance(center, _eye);
        if (distance < 20f + 4f * radius) return true;
        return !Outside(center, radius + 2f + 0.15f * distance); // the camera may turn before the next check
    }

    /// <summary>Size of the sphere the part turns in, or 0 if it must always turn.</summary>
    static float RadiusOf(Turn_Move part)
    {
        if (part.MoveX != 0f || part.MoveY != 0f || part.MoveZ != 0f) return 0f;
        if (part.GetComponentInChildren<Light>(true) != null || part.GetComponentInChildren<ParticleSystem>(true) != null) return 0f;
        float radius = 0f;
        var center = part.transform.position;
        foreach (var r in part.GetComponentsInChildren<Renderer>(true))
        {
            var b = r.bounds;
            radius = Mathf.Max(radius, Vector3.Distance(b.center, center) + b.extents.magnitude);
        }
        return radius;
    }
}
