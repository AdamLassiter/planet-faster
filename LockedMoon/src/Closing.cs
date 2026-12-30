using System.Collections;
using SpaceCraft;
using UnityEngine;
using UnityEngine.UI;

namespace LockedMoon;

/// <summary>The last words of an ending, over a darkened view of the first sunrise. Players can go on moving.</summary>
static class Closing
{
    public static IEnumerator Show(Outcome outcome)
    {
        var screen = BlackScreen.Instance;
        var lines = System.Array.Find(Ending.Closing, c => c.outcome == outcome).lines;
        if (screen == null || lines == null) yield break;
        screen.AppearWithFade(0, 0); // there, but clear
        var image = screen.GetComponentInChildren<Image>();
        yield return Dim(image, 0, 0.6f);
        foreach (string line in lines)
        {
            if (screen == null) yield break;
            screen.DisplayEndingText(true, line);
            yield return new WaitForSeconds(4 + line.Length * 0.055f);
            if (screen == null) yield break;
            screen.DisplayEndingText(false);
            yield return new WaitForSeconds(0.8f);
        }
        yield return Dim(image, 0.6f, 0);
        if (screen != null) screen.gameObject.SetActive(false);
    }

    static IEnumerator Dim(Image image, float from, float to)
    {
        for (float t = 0; t < 1; t += Time.deltaTime / 2)
        {
            if (image == null) yield break;
            var colour = image.color;
            colour.a = Mathf.Lerp(from, to, t);
            image.color = colour;
            yield return null;
        }
    }
}
