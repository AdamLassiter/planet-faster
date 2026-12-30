using UnityEngine;

namespace LockedMoon;

/// <summary>A tinted sheet over the moon that only shows while the map is open: warm in the west, dark in the east.
/// The game has one light for the whole world, so without this the map can't show two sides.</summary>
static class MapShade
{
    const int Steps = 48;
    const float Reach = 8000, Height = 700; // above all ground, below the map's markers
    static Material _material;
    static GameObject _sheet;

    public static bool Shown => _sheet != null && _sheet.activeSelf;
    public static void Show(bool show) { if (_sheet != null) _sheet.SetActive(show && Climate.Turned == 0); }

    public static void AddTo(Transform world)
    {
        if (_material == null)
        {
            var shader = Shader.Find("Sprites/Default"); // see-through, and coloured by the corners
            if (shader == null) shader = Shader.Find("UI/Default");
            if (shader == null) throw new System.InvalidOperationException("no see-through shader");
            _material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }
        _sheet = new GameObject("LockedMoon map shade");
        _sheet.SetActive(false);
        _sheet.transform.SetParent(world, false);
        _sheet.AddComponent<MeshFilter>();
        var renderer = _sheet.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = _material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Refresh();
    }

    /// <summary>Draws it again for the present size of the strip.</summary>
    public static void Refresh()
    {
        if (_sheet == null) return;
        var corners = new Vector3[(Steps + 1) * 2];
        var colours = new Color[corners.Length];
        var triangles = new int[Steps * 6];
        for (int i = 0; i <= Steps; i++)
        {
            // Fine steps where it changes, and one far step at each end.
            float west = i == 0 ? -Reach : i == Steps ? Reach : Mathf.Lerp(-(float)Climate.Deepest, (float)Climate.Deepest, (i - 1f) / (Steps - 2));
            float night = (float)Climate.Night(west), heat = Mathf.Clamp01((west - (float)Climate.Safe * 0.5f) / (float)Climate.Safe);
            for (int side = 0; side < 2; side++)
            {
                corners[i * 2 + side] = new Vector3(Ground.CentreX + (side == 0 ? -Reach : Reach), Height, Ground.CentreZ + west);
                colours[i * 2 + side] = heat > 0 ? new Color(1f, 0.55f, 0.2f, 0.16f * heat) : new Color(0.02f, 0.04f, 0.1f, 0.72f * night);
            }
            if (i == Steps) break;
            int t = i * 6, c = i * 2;
            triangles[t] = c; triangles[t + 1] = c + 2; triangles[t + 2] = c + 3;
            triangles[t + 3] = c; triangles[t + 4] = c + 3; triangles[t + 5] = c + 1;
        }
        var mesh = new Mesh { vertices = corners, colors = colours, uv = new Vector2[corners.Length], triangles = triangles };
        mesh.RecalculateBounds();
        var filter = _sheet.GetComponent<MeshFilter>();
        if (filter.sharedMesh != null) Object.Destroy(filter.sharedMesh);
        filter.sharedMesh = mesh;
    }
}
