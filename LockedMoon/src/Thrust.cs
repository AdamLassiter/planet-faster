using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LockedMoon;

/// <summary>What comes out of the six engines while they turn the moon.</summary>
static class Thrust
{
    public static IEnumerator Burn(Transform parent, float seconds)
    {
        var clouds = new List<(ParticleSystem cloud, float rate)>(); var lights = new List<Light>();
        for (int i = 0; i < Ending.Engines; i++)
        {
            var site = Ruins.Sites.Find(s => s.Name == $"Engine {i + 1}");
            if (site == null) continue;
            var (west, north, up, toWest, toNorth, toUp) = Ruins.Nozzle(i);
            var foot = LaterScene.At(site.West, site.North, Ruins.Height(site.West, site.North));
            var mouth = foot + new Vector3((float)north, (float)up, (float)west);
            var turn = Quaternion.FromToRotation(Vector3.up, new Vector3((float)toNorth, (float)toUp, (float)toWest));
            void Add(string name, float wide, Color colour, float speed, float life, float grain, float rate, int most)
            {
                var cloud = WonderScene.Cloud(parent, name, mouth, new Vector3(wide, wide, 0.5f), colour, speed, life, grain, 0, most);
                cloud.transform.rotation = turn;
                clouds.Add((cloud, rate));
            }
            Add("Flame", 7, new Color(0.55f, 0.8f, 1f, 0.75f), 75, 1.1f, 9, 70, 100);
            Add("Exhaust", 10, new Color(0.9f, 0.92f, 1f, 0.3f), 48, 4.5f, 34, 26, 150);
            var light = new GameObject("Engine light").AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.position = mouth + turn * Vector3.up * 12;
            light.type = LightType.Point; light.color = new Color(0.6f, 0.8f, 1f); light.range = 260; light.intensity = 0;
            lights.Add(light);
        }
        // They light one after the other, and go out together.
        for (float t = 0; t < seconds; t += Time.deltaTime)
        {
            float end = Mathf.Clamp01((seconds - t) / 3);
            for (int i = 0; i < lights.Count; i++)
            {
                float on = Mathf.Clamp01((t - i * 1.2f) / 2) * end;
                lights[i].intensity = on * (9 + 2 * Mathf.PerlinNoise(t * 9, i * 7));
                for (int k = 0; k < 2; k++) { var emission = clouds[i * 2 + k].cloud.emission; emission.rateOverTime = clouds[i * 2 + k].rate * on; }
            }
            yield return null;
        }
        foreach (var light in lights) Object.Destroy(light.gameObject);
        foreach (var (cloud, _) in clouds) { var emission = cloud.emission; emission.rateOverTime = 0; Object.Destroy(cloud.gameObject, 8); }
    }
}
