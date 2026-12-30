using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using HarmonyLib;
using SpaceCraft;
using TKoU.UniversalPlatformSystem;
using TKoU.UniversalSaveSystem;
using TKoU.UniversalSaveSystem.Standalone;
using TKoU.UniversalSaveSystem.Utils;
using UnityEngine;

namespace PlanetFaster.Patches;

/// <summary>
/// Autosaves copy the world on the main thread, and turn it into text and write the file on another one. The file is the same.
/// Saves you start yourself, by sleeping, or by travelling stay vanilla, because the game expects them to be finished right away.
/// </summary>
[HarmonyPatch]
internal static class AutosavePatches
{
    internal sealed class Job
    {
        public string Name, Path;
        public Action<TextWriter>[] Parts;
        public double MainMs, ThreadMs;
        public Exception Error;
        public Thread Thread;
        public SavedDataHandler Handler;
        public string[] VanillaParts; // check mode
        public bool Same = true;
        public string Difference;
    }

    static readonly SaveWriter _writer = new SaveWriter();
    static Job _job;
    static bool _autosaving;

    [HarmonyPrefix, HarmonyPatch(typeof(SessionController), nameof(SessionController.AutoSave), MethodType.Enumerator)]
    static void AutosaveTurn() => _autosaving = true;

    [HarmonyFinalizer, HarmonyPatch(typeof(SessionController), nameof(SessionController.AutoSave), MethodType.Enumerator)]
    static void AutosaveTurnDone() => _autosaving = false;

    [HarmonyPrefix, HarmonyPatch(typeof(SavedDataHandler), nameof(SavedDataHandler.SaveWorldData))]
    static bool Save(SavedDataHandler __instance, string forceSaveFileName)
    {
        Finish(); // two saves must never be written at once, nor in the wrong order
        if (!_autosaving || !Settings.Autosave || !__instance.IsSavePossible() || InventoriesHandler.Instance == null) return true;
        var planets = Managers.GetManager<PlanetLoader>();
        if (planets == null || planets.GetCurrentPlanetData() == null) return true;
        try
        {
            var path = PathOf(forceSaveFileName ?? __instance.saveFileName);
            if (path == null) return true; // not the plain folder of files we know
            Start(__instance, forceSaveFileName, path);
            return false;
        }
        catch (Exception e)
        {
            Settings.Log?.LogWarning($"Autosave: saving the vanilla way. {e}");
            _writer.Clear();
            return true;
        }
    }

    static string PathOf(string name)
    {
        if (!(PlatformManager.GetService<ISaveSystemService>() is CustomStandaloneSaveSystemService service) || !(service.worker is WorkerStandalone worker)) return null;
        return RelativePathExtension.GetRelativePath(JSONExport.GetFileNameWithJsonExtension(name)).AbsolutePath(worker);
    }

    static void Start(SavedDataHandler h, string name, string path)
    {
        var time = Stopwatch.StartNew();
        // The same steps, in the same order, as SaveWorldDataWhenPossible and SaveToJson.
        string world = JsonUtility.ToJson(h.SetAndGetWorldStateValues());
        string planets = JSONExport.GetListForExport(h.SetAndGetPlanetStateValues());
        string players = JSONExport.GetListForExport(h.SetAndGetPlayerStateValues());
        string stats = JsonUtility.ToJson(h.SetAndGetPlayerStatsValues());
        var settings = h.GetGameSettingsValues();
        _writer.Copy(WorldObjectsHandler.Instance.GetAllWorldObjects(), InventoriesHandler.Instance.GetAllInventories());
        string messages = JSONExport.GetListForExport(h.SetAndGetMessages());
        string story = JSONExport.GetListForExport(h.SetAndGetStoryEvents());
        string instances = JSONExport.GetListForExport(h.SetAndGetProceduralInstances());
        settings.hasPlayedIntro = true;
        settings.modded = ModHelper.GetIsModded();
        settings.version = Application.version;
        string game = JsonUtility.ToJson(settings);

        Action<TextWriter> Small(string part) => w => w.Write(SaveWriter.Clean(part));
        var job = new Job
        {
            Name = name, Path = path, Handler = h, MainMs = time.Elapsed.TotalMilliseconds,
            Parts = new[] { Small(world), Small(planets), Small(players), _writer.WriteObjects, _writer.WriteInventories, Small(stats), Small(messages), Small(story), Small(game), Small(instances) },
        };
        if (Settings.Check) job.VanillaParts = new[] { JSONExport.GetListForExport(h.SetAndGetWorldObjects()), JSONExport.GetListForExport(h.SetAndGetInventories()) };
        job.Thread = new Thread(() => Run(job)) { Name = "PlanetFaster autosave", Priority = System.Threading.ThreadPriority.BelowNormal };
        _job = job;
        job.Thread.Start();
    }

    internal static void Run(Job job)
    {
        var time = Stopwatch.StartNew();
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(job.Path));
            string unfinished = job.Path + ".unfinished";
            using (var w = new StreamWriter(unfinished, false, Encoding.UTF8, 1 << 16))
                foreach (var part in job.Parts) SaveWriter.Part(w, part);
            if (job.VanillaParts != null)
            {
                Compare(job);
                if (!job.Same) throw new InvalidDataException("the text differs from vanilla"); // so vanilla saves instead
            }
            // Only a complete file takes the place of the last save.
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    if (File.Exists(job.Path)) File.Replace(unfinished, job.Path, null);
                    else File.Move(unfinished, job.Path);
                    break;
                }
                catch (IOException) when (attempt < 5) { Thread.Sleep(200); } // held for a moment by a backup or virus scanner
            }
        }
        catch (Exception e) { job.Error = e; }
        job.ThreadMs = time.Elapsed.TotalMilliseconds;
    }

    static void Compare(Job job)
    {
        for (int i = 0; i < 2 && job.Same; i++)
        {
            var w = new StringWriter();
            job.Parts[3 + i](w);
            string fast = w.ToString(), vanilla = SaveWriter.Clean(job.VanillaParts[i]);
            if (fast == vanilla) continue;
            int at = 0;
            while (at < fast.Length && at < vanilla.Length && fast[at] == vanilla[at]) at++;
            string Near(string s) => s.Substring(Math.Max(0, at - 80), Math.Min(160, s.Length - Math.Max(0, at - 80)));
            job.Same = false;
            job.Difference = $"part {i}, position {at}: '{Near(fast)}', vanilla '{Near(vanilla)}'";
        }
    }

    /// <summary>Once per frame: finishes a save whose thread is done.</summary>
    public static void Update()
    {
        if (_job != null && !_job.Thread.IsAlive) Finish();
    }

    /// <summary>Waits for a running autosave. Called before anything reads, deletes or writes a save, and when the game closes.</summary>
    public static void Finish()
    {
        var job = _job;
        if (job == null) return;
        job.Thread.Join();
        _job = null;
        _writer.Clear();
        if (job.VanillaParts != null && (job.Error == null || !job.Same)) Checks.Report("autosave", job.Same, job.Difference);
        if (job.Error == null)
        {
            Settings.Log?.LogInfo($"Autosave: the game paused for {job.MainMs:F0} ms, the other {job.ThreadMs:F0} ms ran in the background.");
            if (job.Handler != null) ((Action)_onSaved.GetValue(job.Handler))?.Invoke(); // the save icon
            return;
        }
        Settings.Log?.LogError($"Autosave failed, the last save was kept. {job.Error}");
        if (job.Handler == null) return;
        // With a full or locked disk, vanilla would empty the last save before failing too. The next autosave tries again.
        if (job.Error is IOException || job.Error is UnauthorizedAccessException) { Ui.Say("Autosave failed. The previous save was kept.", 8f); return; }
        bool autosaving = _autosaving;
        _autosaving = false; // the vanilla way this time
        try { job.Handler.SaveWorldData(job.Name); }
        finally { _autosaving = autosaving; }
    }

    static readonly System.Reflection.FieldInfo _onSaved = AccessTools.Field(typeof(SavedDataHandler), "OnSaved");

    [HarmonyPrefix]
    [HarmonyPatch(typeof(JSONExport), nameof(JSONExport.LoadFromJson))]
    [HarmonyPatch(typeof(JSONExport), nameof(JSONExport.DeleteSaveFile))]
    [HarmonyPatch(typeof(JSONExport), nameof(JSONExport.SaveStringsInFile))]
    static void BeforeFileAccess() => Finish();
}
