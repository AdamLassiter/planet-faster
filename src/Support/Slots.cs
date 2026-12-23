using System;
using System.Collections.Generic;
using System.Reflection;

namespace PlanetFaster;

/// <summary>The slot an id has in a dictionary, or -1. A dictionary enumerates in slot order.</summary>
internal static class Slots<T>
{
    public static readonly Func<Dictionary<int, T>, int, int> Find =
        (Func<Dictionary<int, T>, int, int>)Delegate.CreateDelegate(typeof(Func<Dictionary<int, T>, int, int>),
            typeof(Dictionary<int, T>).GetMethod("FindEntry", BindingFlags.Instance | BindingFlags.NonPublic));
}
