using System;

namespace LockedMoon;

/// <summary>Lava at the bottom of the West Chasm, and liquid nitrogen in the Frost Mere and in the East Chasm. They hurt, and they go as the moon evens out. Only maths.</summary>
public static class Pools
{
    public class Pool
    {
        public string Name;
        public bool Hot;
        /// <summary>The middle and half the size, in metres.</summary>
        public double West, North, HalfWest, HalfNorth;
        /// <summary>Height of its surface at first, and how far it sinks.</summary>
        public double Level, Sinks;
        /// <summary>It sinks, or gets a crust, between these terraformation indices.</summary>
        public double From, To;
    }

    /// <summary>Hollows in the floors of chasms: which one, from where to where along it, how deep, and how long the slope at its far end is.</summary>
    static readonly (int chasm, double from, double to, double deep, double soft)[] Pits = { (1, -56, 56, 8, 14), (2, 42, 120, 4, 55) };

    public static readonly Pool Lava = new Pool { Name = "Lava", Hot = true, West = 950, North = -350, HalfWest = 60, HalfNorth = 62, From = Stages.Rain, To = Stages.Loosened, Level = Shore(0) };
    public static readonly Pool[] All =
    {
        Lava,
        new Pool { Name = "The mere", West = -1037, North = 18, HalfWest = 123, HalfNorth = 123, From = Stages.Thaw, To = Stages.Eye, Level = 120, Sinks = 15 },
        new Pool { Name = "The deep end", West = -1134, North = 604, HalfWest = 62, HalfNorth = 41, From = Stages.Eye * 2, To = Stages.Breathable, Level = Shore(1), Sinks = 8 },
    };

    /// <summary>Just below the lowest place of its shore.</summary>
    static double Shore(int pit)
    {
        var (chasm, from, to, _, _) = Pits[pit];
        var c = Chasms.All[chasm];
        double low = 1e9;
        foreach (double along in new[] { from, to })
            for (double across = -c.HalfWidth + 24; across <= c.HalfWidth - 24; across += 2)
            {
                Chasms.Place(c, along, across, out double x, out double z);
                low = Math.Min(low, Chasms.Carve(x, z, Ground.Surface(x, z))); // not Ground.Open: the wrecks in it need this class first
            }
        return low - 0.5;
    }

    /// <summary>How deep the hollow is at a place in a chasm.</summary>
    public static double Dig(int chasm, double along)
    {
        double deep = 0;
        foreach (var p in Pits) if (p.chasm == chasm) deep = Math.Max(deep, p.deep * Ground.Smooth((along - p.from - 3) / 14) * Ground.Smooth((p.to - 3 - along) / p.soft));
        if (chasm == 2) deep -= 3.4 * Ground.Smooth(1 - Math.Abs(along - 42) / 9); // the floor falls towards the eye, so something has to hold it
        return deep;
    }

    /// <summary>A place along a chasm that isn't in a hollow, as near as can be.</summary>
    public static double Beside(int chasm, double along)
    {
        foreach (var p in Pits) if (p.chasm == chasm && along > p.from - 4 && along < p.to + 4) return along - p.from < p.to - along || p.chasm == 2 ? p.from - 4 : p.to + 4;
        return along;
    }

    static bool _fitted;

    /// <summary>Where the ground was changed by hand a pool may run out of its hollow. Then it is as high as its new shore, and as wide. Not in the constructor: the ground needs this class first.</summary>
    public static void Fit()
    {
        if (_fitted) return;
        _fitted = true;
        if (Edits.AnyGround) foreach (var pool in All) Fit(pool);
    }

    static void Fit(Pool pool)
    {
        const double step = 2, more = 70;
        int a = (int)((pool.HalfWest + more) / step), b = (int)((pool.HalfNorth + more) / step), wide = 2 * b + 1, count = (2 * a + 1) * wide;
        var ground = new double[count];
        int lowest = -1; bool out_ = false;
        for (int k = 0; k < count; k++)
        {
            double w = (k / wide - a) * step, n = (k % wide - b) * step;
            ground[k] = Edits.Height(Ground.CentreX + pool.North + n, Ground.CentreZ + pool.West + w);
            if (Math.Abs(w) > pool.HalfWest || Math.Abs(n) > pool.HalfNorth) continue;
            if (lowest < 0 || ground[k] < ground[lowest]) lowest = k;
            if (ground[k] < pool.Level && (Math.Abs(w) > pool.HalfWest - step * 2 || Math.Abs(n) > pool.HalfNorth - step * 2)) out_ = true;
        }
        if (!out_) return;
        var open = new int[count];
        for (double level = pool.Level; level > ground[lowest] + 0.5; level -= 0.25)
        {
            var seen = new bool[count];
            int first = 0, last = 0, west0 = a, west1 = -a, north0 = b, north1 = -b;
            bool held = true;
            seen[lowest] = true; open[last++] = lowest;
            while (first < last && held)
            {
                int k = open[first++], w = k / wide - a, n = k % wide - b;
                west0 = Math.Min(west0, w); west1 = Math.Max(west1, w); north0 = Math.Min(north0, n); north1 = Math.Max(north1, n);
                if (Math.Abs(w) >= a || Math.Abs(n) >= b) { held = false; break; }
                foreach (int next in new[] { k - 1, k + 1, k - wide, k + wide }) if (!seen[next] && ground[next] < level) { seen[next] = true; open[last++] = next; }
            }
            if (!held) continue;
            pool.Level = level - 0.1;
            pool.West += (west0 + west1) * step / 2; pool.North += (north0 + north1) * step / 2;
            pool.HalfWest = (west1 - west0) * step / 2 + 4; pool.HalfNorth = (north1 - north0) * step / 2 + 4;
            return;
        }
    }

    /// <summary>From 0, as at first, to 1: no longer a danger.</summary>
    public static double Gone(Pool pool, double index) => index <= pool.From ? 0 : Math.Min(1, Math.Log(index / pool.From) / Math.Log(pool.To / pool.From));

    /// <summary>The height of the surface. Lava stays and hardens; nitrogen boils away.</summary>
    public static double Surface(Pool pool, double index) => pool.Level - pool.Sinks * Gone(pool, index);

    /// <summary>Whether somebody whose feet are here is hurt.</summary>
    public static bool Hurts(Pool pool, double x, double y, double z, double index) =>
        Gone(pool, index) < 1 && Math.Abs(z - Ground.CentreZ - pool.West) < pool.HalfWest && Math.Abs(x - Ground.CentreX - pool.North) < pool.HalfNorth && y < Surface(pool, index) + 0.25;
}
