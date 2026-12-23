using System;
using System.Reflection;
using HarmonyLib;
using PlanetFaster.Patches;
using SpaceCraft;

namespace PlanetFaster;

/// <summary>One optimisation or tweak: its patches, and the game methods whose behaviour it relies on.</summary>
internal sealed class Feature
{
    public string Name;
    public Type[] Patches;
    public Func<bool> Enabled; // null: always patched, and switched off inside the patch
    public Action Update, LateUpdate; // every frame, if applied
    public bool Applied;
    public (Type type, string method, string hash)[] ReliesOn;
}

internal static class FeatureLoader
{
    /// <summary>Finds a method by name, or by "Name(FirstParameterType)" if it is overloaded. Coroutines give their MoveNext.</summary>
    public static MethodBase Resolve(Type type, string method)
    {
        const BindingFlags all = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        int paren = method.IndexOf('(');
        string name = paren < 0 ? method : method.Substring(0, paren), first = paren < 0 ? null : method.Substring(paren + 1).TrimEnd(')');
        if (type == typeof(MachineOptimizer) && name == "ChangeMultiplierDependingOnFuses callback") return OptimizerSearchPatches.Callback();
        if (name == ".ctor") return type.GetConstructors(all)[0];
        foreach (var m in type.GetMethods(all))
            if (m.Name == name && (first == null || (m.GetParameters().Length > 0 && m.GetParameters()[0].ParameterType.Name.StartsWith(first))))
                return typeof(System.Collections.IEnumerator).IsAssignableFrom(m.ReturnType) ? AccessTools.EnumeratorMoveNext(m) : m;
        return null;
    }

    /// <summary>Applies all of the feature's patches, or none if the game code it relies on changed.</summary>
    public static void Apply(Feature f, Action<object> info, Action<object> warn)
    {
        var harmony = new Harmony("planetfaster." + f.Name);
        try
        {
            foreach (var (type, method, hash) in f.ReliesOn)
            {
                var m = Resolve(type, method);
                string actual = m == null ? "missing" : Fingerprint.Of(m);
                if (actual != hash)
                {
                    warn($"{f.Name}: off, using vanilla code. The game changed {type.Name}.{method} ({actual}).");
                    return;
                }
            }
            foreach (var patches in f.Patches) harmony.PatchAll(patches);
            f.Applied = true;
            info($"{f.Name}: ready.");
        }
        catch (Exception e)
        {
            harmony.UnpatchSelf();
            warn($"{f.Name}: off, using vanilla code. {e}");
        }
    }
}
