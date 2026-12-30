using System;
using System.Collections.Generic;
using SpaceCraft;
using UnityEngine;

namespace LockedMoon;

/// <summary>Coolers and burners are the game's small container, which already works in multiplayer. Each player's game puts one of the game's heaters beside it, in other colours.</summary>
static class SupplyLook
{
    const string Name = "LockedMoon look", GlowName = "Glow";
    static readonly Dictionary<(Material, Danger), Material> Materials = new Dictionary<(Material, Danger), Material>();
    static readonly Dictionary<(Texture, Danger), Texture> Textures = new Dictionary<(Texture, Danger), Texture>();

    /// <summary>What glows orange in the game is ice blue on a cooler and sulfur yellow on a burner. Greys hardly change.</summary>
    public static Color Recolour(Color c, Danger against)
    {
        float grey = Mathf.Min(c.r, Mathf.Min(c.g, c.b)), warm = Mathf.Max(0, c.r - c.b);
        return against == Danger.Heat
            ? new Color((c.r - warm * 0.85f) * 0.88f, Mathf.Max(c.g, grey + warm * 0.62f) * 0.97f, (c.b + warm) * 1.08f, c.a)
            : new Color(c.r * 1.04f, Mathf.Max(c.g, grey + warm * 0.8f), c.b * 0.72f, c.a);
    }

    public static void Apply(GameObject building, Supplies.Building kind, bool ghost)
    {
        if (building.transform.Find(Name) != null) return;
        var look = new GameObject(Name).transform; // first, so that a failure isn't tried again and again
        look.SetParent(building.transform, false);
        try
        {
            var model = GroupsHandler.GetGroupViaId(kind.LooksLike)?.GetAssociatedGameObject();
            if (model == null) throw new InvalidOperationException($"no {kind.LooksLike}");
            var machine = new GameObject("Machine").transform;
            Bounds own, box;
            try
            {
                RuinScene.Copy(model.transform, machine, Vector3.zero, Quaternion.identity, 0);
                foreach (var part in machine.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(part);
                own = Around(machine, machine.GetComponentsInChildren<MeshRenderer>());
                box = Around(building.transform, Array.FindAll(building.GetComponentsInChildren<MeshRenderer>(true), r => r.name.StartsWith("Crate")));
                foreach (var renderer in machine.GetComponentsInChildren<MeshRenderer>()) renderer.sharedMaterials = Array.ConvertAll(renderer.sharedMaterials, m => Own(m, kind.Against));
                if (!ghost) try { AddGlow(model.transform, machine, kind.Against); } catch (Exception e) { Plugin.Log.LogWarning($"{kind.Id} doesn't glow. {e}"); }
            }
            catch { UnityEngine.Object.Destroy(machine.gameObject); throw; }
            // Behind the container, on the same ground.
            var move = new Vector3(box.min.x - 0.12f - own.max.x, box.min.y - own.min.y, box.center.z - own.center.z);
            machine.SetParent(look, false);
            machine.localPosition = move;
            own.center += move;
            if (!ghost)
            {
                var solid = look.gameObject.AddComponent<BoxCollider>();
                solid.center = own.center;
                solid.size = own.size;
            }
            // The room that has to be free to place it.
            var room = building.transform.Find("TriggerCollider");
            if (room != null && room.TryGetComponent<BoxCollider>(out var trigger))
            {
                var needs = new Bounds(trigger.center, trigger.size);
                needs.Encapsulate(own.center - own.extents * 0.9f + Vector3.up * 0.3f);
                needs.Encapsulate(own.center + own.extents * 0.9f);
                trigger.center = needs.center;
                trigger.size = needs.size;
            }
        }
        catch (Exception e) { Plugin.Log.LogWarning($"{kind.Id} keeps the look of a container. {e}"); }
    }

    /// <summary>Lights and sparks, only while it has supplies.</summary>
    public static void Glow(Transform building, bool on)
    {
        var glow = building.Find(Name + "/Machine/" + GlowName);
        if (glow != null && glow.gameObject.activeSelf != on) glow.gameObject.SetActive(on);
    }

    static void AddGlow(Transform model, Transform machine, Danger against)
    {
        var glow = new GameObject(GlowName).transform;
        glow.SetParent(machine, false);
        glow.gameObject.SetActive(false);
        foreach (var light in model.GetComponentsInChildren<Light>(true))
        {
            var copy = new GameObject("Light").AddComponent<Light>();
            copy.transform.SetParent(glow, false);
            copy.transform.localPosition = light.transform.position - model.position;
            copy.transform.localRotation = light.transform.rotation;
            copy.type = light.type;
            copy.range = light.range;
            copy.intensity = light.intensity;
            copy.color = Recolour(light.color, against);
            copy.shadows = LightShadows.None;
        }
        foreach (var sparks in model.GetComponentsInChildren<ParticleSystem>(true))
        {
            var copy = UnityEngine.Object.Instantiate(sparks.gameObject, glow);
            copy.transform.localPosition = sparks.transform.position - model.position;
            copy.transform.localRotation = sparks.transform.rotation;
            copy.transform.localScale = sparks.transform.lossyScale;
            foreach (var part in copy.GetComponentsInChildren<MonoBehaviour>(true)) UnityEngine.Object.DestroyImmediate(part);
            foreach (var system in copy.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = system.main;
                main.startColor = Change(main.startColor, against);
                var later = system.colorOverLifetime;
                if (later.enabled) later.color = Change(later.color, against);
                if (system.TryGetComponent<ParticleSystemRenderer>(out var renderer)) renderer.sharedMaterials = Array.ConvertAll(renderer.sharedMaterials, m => Own(m, against));
            }
        }
    }

    static ParticleSystem.MinMaxGradient Change(ParticleSystem.MinMaxGradient colours, Danger against)
    {
        colours.color = Recolour(colours.color, against);
        colours.colorMin = Recolour(colours.colorMin, against);
        colours.colorMax = Recolour(colours.colorMax, against);
        if (colours.gradient != null) colours.gradient = Change(colours.gradient, against);
        if (colours.gradientMin != null) colours.gradientMin = Change(colours.gradientMin, against);
        if (colours.gradientMax != null) colours.gradientMax = Change(colours.gradientMax, against);
        return colours;
    }

    static Gradient Change(Gradient gradient, Danger against)
    {
        return new Gradient
        {
            mode = gradient.mode, alphaKeys = gradient.alphaKeys,
            colorKeys = Array.ConvertAll(gradient.colorKeys, k => new GradientColorKey(Recolour(k.color, against), k.time)),
        };
    }

    static Material Own(Material model, Danger against)
    {
        if (model == null) return null;
        if (Materials.TryGetValue((model, against), out var own) && own != null) return own;
        own = new Material(model) { name = model.name + " " + against, hideFlags = HideFlags.HideAndDontSave };
        var shader = own.shader;
        for (int i = 0; i < shader.GetPropertyCount(); i++)
        {
            string name = shader.GetPropertyName(i);
            var type = shader.GetPropertyType(i);
            if (type == UnityEngine.Rendering.ShaderPropertyType.Color) own.SetColor(name, Recolour(own.GetColor(name), against));
            else if (type == UnityEngine.Rendering.ShaderPropertyType.Texture && (name.IndexOf("Base", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Main", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Emis", StringComparison.OrdinalIgnoreCase) >= 0)
                && own.GetTexture(name) is Texture2D picture) own.SetTexture(name, Own(picture, against));
        }
        return Materials[(model, against)] = own;
    }

    static Texture Own(Texture2D picture, Danger against)
    {
        if (!picture.isDataSRGB) return picture; // not colours
        if (Textures.TryGetValue((picture, against), out var own) && own != null) return own;
        return Textures[(picture, against)] = Pictures.Copy(picture, picture.name + " " + against, Mathf.Min(512, picture.width), Mathf.Min(512, picture.height), (c, u, v) => Recolour(c, against));
    }

    /// <summary>The room that some parts take up, as seen from the whole.</summary>
    public static Bounds Around(Transform whole, MeshRenderer[] parts)
    {
        var bounds = new Bounds();
        bool any = false;
        foreach (var part in parts)
        {
            if (!part.TryGetComponent<MeshFilter>(out var filter) || filter.sharedMesh == null) continue;
            var mesh = filter.sharedMesh.bounds;
            for (int corner = 0; corner < 8; corner++)
            {
                var p = whole.InverseTransformPoint(part.transform.TransformPoint(mesh.center + Vector3.Scale(mesh.extents, new Vector3((corner & 1) * 2 - 1, (corner & 2) - 1, (corner & 4) / 2 - 1))));
                if (any) bounds.Encapsulate(p); else bounds = new Bounds(p, Vector3.zero);
                any = true;
            }
        }
        return any ? bounds : throw new InvalidOperationException("nothing to see");
    }
}
