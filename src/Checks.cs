using System.Collections.Generic;

namespace PlanetFaster;

/// <summary>Counts check-mode comparisons and logs differences.</summary>
internal static class Checks
{
    static readonly Dictionary<string, int[]> _counts = new Dictionary<string, int[]>();

    public static void Report(string what, bool same, string detail = null)
    {
        if (!_counts.TryGetValue(what, out var c)) _counts[what] = c = new int[2];
        c[0]++;
        if (same) return;
        if (++c[1] <= 20) Settings.Log?.LogError($"[check] {what}: fast result differs from vanilla. {detail}");
    }

    /// <summary>True if both lists hold the very same objects in the same order.</summary>
    public static bool Same<T>(List<T> expected, List<T> actual) where T : class
    {
        if (expected.Count != actual.Count) return false;
        for (int i = 0; i < expected.Count; i++)
            if (!ReferenceEquals(expected[i], actual[i])) return false;
        return true;
    }

    public static string Summary()
    {
        var parts = new List<string>();
        foreach (var kv in _counts) parts.Add($"{kv.Key}: {kv.Value[0]} compared, {kv.Value[1]} different");
        return string.Join("; ", parts);
    }
}
