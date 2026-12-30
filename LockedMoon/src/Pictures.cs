using System;
using UnityEngine;

namespace LockedMoon;

/// <summary>Reads the game's pictures, which can't be read directly: it draws one and reads that.</summary>
static class Pictures
{
    /// <summary>A changed copy. The change gets a colour and its place from 0 to 1.</summary>
    public static Texture2D Copy(Texture source, string name, int width, int height, Func<Color, float, float, Color> change)
    {
        bool colours = source.isDataSRGB;
        var before = RenderTexture.active;
        var drawn = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, colours ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear);
        try
        {
            Graphics.Blit(source, drawn);
            RenderTexture.active = drawn;
            var copy = new Texture2D(width, height, TextureFormat.RGBA32, true, !colours) { name = name, wrapMode = source.wrapMode, hideFlags = HideFlags.HideAndDontSave };
            copy.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            var pixels = copy.GetPixels();
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++) pixels[y * width + x] = change(pixels[y * width + x], (x + 0.5f) / width, (y + 0.5f) / height);
            copy.SetPixels(pixels);
            copy.Apply(true);
            return copy;
        }
        finally
        {
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(drawn);
        }
    }
}
