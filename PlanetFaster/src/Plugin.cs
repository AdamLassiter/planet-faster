using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using PlanetFaster.Patches;
using UnityEngine;

namespace PlanetFaster;

[BepInPlugin("planetfaster", "PlanetFaster", "0.7.0")]
public sealed class Plugin : BaseUnityPlugin
{
    float _nextPoll, _nextSummary;
    DateTime _configTime;
    readonly List<Feature> _everyFrame = new List<Feature>();

    void Awake()
    {
        Settings.Log = Logger;
        Settings.Bind(Config);
        foreach (var f in Features.All)
            if (f.Enabled == null || f.Enabled()) FeatureLoader.Apply(f, Logger.LogInfo, Logger.LogWarning);
        foreach (var f in Features.All)
            if (f.Applied && (f.Update != null || f.LateUpdate != null)) _everyFrame.Add(f);
        _configTime = File.GetLastWriteTimeUtc(Config.ConfigFilePath);
    }

    void OnApplicationQuit() => AutosavePatches.Finish();

    void LateUpdate()
    {
        foreach (var f in _everyFrame) f.LateUpdate?.Invoke();
    }

    void Update()
    {
        foreach (var f in _everyFrame) f.Update?.Invoke();
        BuildStarter.Update();
        LogisticCopy.Update();
        Ui.Update();
        float now = Time.realtimeSinceStartup;
        if (now < _nextPoll) return;
        _nextPoll = now + 2f;
        var t = File.GetLastWriteTimeUtc(Config.ConfigFilePath);
        if (t != _configTime) { _configTime = t; Config.Reload(); Logger.LogInfo("Settings reloaded."); }
        if (Settings.Check && now > _nextSummary) { _nextSummary = now + 30f; Logger.LogInfo("[check] " + Checks.Summary()); }
    }
}
