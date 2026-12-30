using SpaceCraft;
using UnityEngine;

namespace LockedMoon;

/// <summary>The moon as it looks from space: Selenea's ball, burnt on one side and frozen on the other. It doesn't spin.</summary>
static class SpaceLook
{
    public static GameObject Make(GameObject model)
    {
        var store = new GameObject("LockedMoon from space");
        store.SetActive(false); // what is in it only serves as a model
        Object.DontDestroyOnLoad(store);
        store.hideFlags = HideFlags.HideAndDontSave;
        var ball = Object.Instantiate(model, store.transform);
        ball.name = "PlanetView" + Moon.Id;
        var changer = ball.GetComponentInChildren<PlanetChanger>(true);
        if (changer == null || changer.planet == null) throw new System.InvalidOperationException("no planet in the view");
        var material = new Material(changer.planet.sharedMaterial) { hideFlags = HideFlags.HideAndDontSave };
        var picture = Pictures.Copy(material.GetTexture("_ColorTexture"), "LockedMoon from space", 1024, 512, (c, u, v) =>
        {
            float light = 0.35f + 0.9f * (c.r * 0.3f + c.g * 0.59f + c.b * 0.11f) + 0.25f * ((float)Ground.Mottle(u * 2, v) - 0.5f);
            float west = Mathf.Sin(u * 2 * Mathf.PI) + 0.12f * (float)Ground.Noise(u * 40, v * 20, 61); // one half of the way around is west
            var colour = Color.Lerp(new Color(0.62f, 0.8f, 1f), new Color(1f, 0.62f, 0.36f), Mathf.SmoothStep(0, 1, west * 1.6f + 0.5f));
            float twilight = Mathf.Clamp01(1 - Mathf.Abs(west) / 0.22f);
            colour = Color.Lerp(colour, new Color(0.5f, 0.5f, 0.52f), twilight * 0.7f) * light;
            colour.a = c.a;
            return colour;
        });
        material.SetTexture("_ColorTexture", picture);
        changer.planet.sharedMaterial = material;
        changer.associatedPlanetData = Moon.Data;
        changer.stageBlueSky = Moon.Stage(Stages.Eye);
        changer.stageClouds = Moon.Stage(Stages.Rain);
        changer.stageWater = Moon.Stage(Stages.Loosened);
        changer.stageMoss = Moon.Stage(Stages.Breathable);
        changer.stageTrees = Moon.Stage(Stages.Life);
        foreach (var turn in ball.GetComponentsInChildren<Turn_Move>(true)) turn.TurnX = turn.TurnY = turn.TurnZ = 0;
        return ball;
    }
}
