using UnityEngine;

namespace LockedMoon;

/// <summary>Continues the ground beyond the terrain in mottled grey and white. Only the map and views over the wall show it;
/// without it the map shows the brown floor far below.</summary>
static class Plain
{
    public const string Name = "LockedMoon plain";
    const float Reach = 6000, TileMetres = 1600;
    const int TexturePixels = 512;
    static Texture2D _texture;
    static Material _material;

    public static void AddTo(Transform world, Material model)
    {
        if (_material == null)
        {
            _texture = new Texture2D(TexturePixels, TexturePixels, TextureFormat.RGBA32, true) { name = Name, wrapMode = TextureWrapMode.Repeat, hideFlags = HideFlags.HideAndDontSave };
            var pixels = new Color32[TexturePixels * TexturePixels];
            for (int y = 0; y < TexturePixels; y++)
                for (int x = 0; x < TexturePixels; x++)
                {
                    byte shade = (byte)(255 * Ground.Mottle(x / (double)TexturePixels, y / (double)TexturePixels));
                    pixels[y * TexturePixels + x] = new Color32(shade, shade, shade, 255);
                }
            _texture.SetPixels32(pixels);
            _texture.Apply(true);
            _material = new Material(model) { name = Name, hideFlags = HideFlags.HideAndDontSave };
            _material.SetTexture("_BaseMap", _texture);
            _material.SetTextureScale("_BaseMap", Vector2.one);
            _material.SetColor("_BaseColor", Color.white);
            _material.SetTexture("_BumpMap", null);
            _material.DisableKeyword("_NORMALMAP");
            _material.SetFloat("_Smoothness", 0);
        }
        var plain = new GameObject(Name).transform;
        plain.SetParent(world, false);
        const float left = Ground.MinX, right = Ground.MinX + Ground.Size, near = Ground.MinZ, far = Ground.MinZ + Ground.Size;
        Add(plain, left - Reach, left, near - Reach, far + Reach);
        Add(plain, right, right + Reach, near - Reach, far + Reach);
        Add(plain, left, right, near - Reach, near);
        Add(plain, left, right, far, far + Reach);
    }

    static void Add(Transform parent, float x0, float x1, float z0, float z1)
    {
        var part = new GameObject(Name);
        part.transform.SetParent(parent, false);
        var corners = new[] { new Vector3(x0, Ground.Outside, z0), new Vector3(x0, Ground.Outside, z1), new Vector3(x1, Ground.Outside, z1), new Vector3(x1, Ground.Outside, z0) };
        var mesh = new Mesh
        {
            vertices = corners,
            uv = System.Array.ConvertAll(corners, c => new Vector2(c.x, c.z) / TileMetres), // one pattern across all four
            normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up },
            triangles = new[] { 0, 1, 2, 0, 2, 3 },
        };
        mesh.RecalculateBounds();
        part.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = part.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = _material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
}
