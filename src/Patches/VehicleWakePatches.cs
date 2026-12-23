using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using EVP;
using HarmonyLib;
using SpaceCraft;
using UnityEngine;

namespace PlanetFaster.Patches;

[HarmonyPatch]
internal static class VehicleWakePatches
{
    /// <summary>True once any GroundMaterialManager was created, including as part of a scene or prefab.</summary>
    internal static bool Created;

    [HarmonyPostfix, HarmonyPatch(typeof(GroundMaterialManager), MethodType.Constructor)]
    static void ManagerCreated() => Created = true;

    static GroundMaterialManager Find()
    {
        if (Settings.VehicleWake && !Created && !Settings.Check) return null;
        var found = Object.FindFirstObjectByType<GroundMaterialManager>();
        if (Settings.Check && !Created) Checks.Report("vehicle search", found is null);
        return found;
    }

    [HarmonyTranspiler, HarmonyPatch(typeof(VehicleController), "OnEnable")]
    static IEnumerable<CodeInstruction> SkipSearch(IEnumerable<CodeInstruction> code)
    {
        int replaced = 0;
        foreach (var c in code)
        {
            if (c.operand is MethodInfo m && m.Name == nameof(Object.FindFirstObjectByType))
            {
                c.opcode = OpCodes.Call;
                c.operand = AccessTools.Method(typeof(VehicleWakePatches), nameof(Find));
                replaced++;
            }
            yield return c;
        }
        if (replaced != 1) throw new System.InvalidOperationException($"expected one search, found {replaced}");
    }
}
