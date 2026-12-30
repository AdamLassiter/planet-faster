using System.Collections.Generic;

namespace PlanetFaster;

/// <summary>How many of each thing were made and used in the last five minutes, in steps of ten seconds.</summary>
internal sealed class ItemRates<T>
{
    const int Steps = 30;
    const float StepSeconds = 10f;

    sealed class Counts { public readonly int[] Made = new int[Steps], Used = new int[Steps]; }

    readonly Dictionary<T, Counts> _items = new Dictionary<T, Counts>();
    float _started = -1f;
    long _step;

    public void Clear() { _items.Clear(); _started = -1f; }

    void MoveTo(float now)
    {
        if (_started < 0f || now < _started) { _items.Clear(); _started = now; _step = 0; return; }
        long step = (long)((now - _started) / StepSeconds);
        if (step == _step) return;
        long from = step - _step >= Steps ? step - Steps + 1 : _step + 1;
        foreach (var c in _items.Values)
            for (long s = from; s <= step; s++) { c.Made[s % Steps] = 0; c.Used[s % Steps] = 0; }
        _step = step;
    }

    public void Add(T item, bool made, float now)
    {
        MoveTo(now);
        if (!_items.TryGetValue(item, out var c)) _items[item] = c = new Counts();
        (made ? c.Made : c.Used)[_step % Steps]++;
    }

    /// <summary>Minutes the numbers cover: five, or less right after loading.</summary>
    public float Minutes(float now)
    {
        MoveTo(now);
        float first = _step < Steps ? 0f : (_step - Steps + 1) * StepSeconds;
        return (now - _started - first) / 60f;
    }

    /// <summary>Items per minute.</summary>
    public IEnumerable<(T item, float made, float used)> PerMinute(float now)
    {
        float minutes = Minutes(now);
        if (minutes <= 0f) yield break;
        foreach (var kv in _items)
        {
            int made = 0, used = 0;
            for (int i = 0; i < Steps; i++) { made += kv.Value.Made[i]; used += kv.Value.Used[i]; }
            if (made + used > 0) yield return (kv.Key, made / minutes, used / minutes);
        }
    }

    /// <summary>Minutes until the stock runs out at this pace, or infinity.</summary>
    public static float Left(int stock, float made, float used) => used > made * 1.02f ? stock / (used - made) : float.PositiveInfinity;
}
