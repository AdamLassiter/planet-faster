using System;
using System.Collections.Generic;
using static LockedMoon.Later;

namespace LockedMoon;

/// <summary>Six more regions, small scenes on the heights between them, and what lies beside the roads. Only facts and maths.
/// Much of it changes with the terraformation index: things have a From and an Until.</summary>
public static class Wilds
{
    // Written into saves when a chest has been opened. Never change them.
    const int InWilds = 172000700, InScenes = 172000740;

    static double X(double north) => Ground.CentreX + north;
    static double Z(double west) => Ground.CentreZ + west;

    /// <summary>Collects flat faces.</summary>
    class Block
    {
        readonly List<float> _points = new List<float>();
        readonly List<int> _triangles = new List<int>();
        int Point(double w, double u, double n) { _points.Add((float)X(n)); _points.Add((float)u); _points.Add((float)Z(w)); return _points.Count / 3 - 1; }
        /// <summary>An upright column with a flat top. Its top can lean, in metres for each metre west and north.</summary>
        public void Column(double w, double n, double low, double high, double radius, int sides, double turn, double leanW = 0, double leanN = 0, double top = 1)
        {
            var ring = new (double w, double n)[sides];
            for (int k = 0; k < sides; k++) { double a = turn + 2 * Math.PI * k / sides; ring[k] = (Math.Cos(a) * radius, Math.Sin(a) * radius); }
            for (int k = 0; k < sides; k++)
            {
                var a = ring[k]; var b = ring[(k + 1) % sides];
                int p = Point(w + a.w, low, n + a.n), q = Point(w + b.w, low, n + b.n), r = Point(w + b.w * top + leanW, high, n + b.n * top + leanN), s = Point(w + a.w * top + leanW, high, n + a.n * top + leanN);
                _triangles.AddRange(new[] { p, q, r, p, r, s });
            }
            int middle = Point(w + leanW, high + 0.02, n + leanN), first = _points.Count / 3;
            for (int k = 0; k < sides; k++) Point(w + ring[k].w * top + leanW, high, n + ring[k].n * top + leanN);
            for (int k = 0; k < sides; k++) _triangles.AddRange(new[] { middle, first + k, first + (k + 1) % sides });
        }
        public bool Any => _triangles.Count > 0;
        public Shapes.Shape Done() => new Shapes.Shape { Points = _points.ToArray(), Triangles = _triangles.ToArray() };
    }

    static Shapes.Shape Join(List<Shapes.Shape> all)
    {
        var points = new List<float>(); var triangles = new List<int>();
        foreach (var s in all) { int first = points.Count / 3; points.AddRange(s.Points); foreach (int i in s.Triangles) triangles.Add(first + i); }
        return new Shapes.Shape { Points = points.ToArray(), Triangles = triangles.ToArray() };
    }

    /// <summary>A line between two points that hangs through, or bends upwards with less than nothing.</summary>
    static Shapes.Shape Cable((double w, double n, double u) a, (double w, double n, double u) b, double sag, double thick, int steps = 9)
    {
        var line = new double[steps + 1][]; var wide = new double[steps + 1];
        for (int i = 0; i <= steps; i++) { double t = (double)i / steps; line[i] = new[] { X(a.n + (b.n - a.n) * t), a.u + (b.u - a.u) * t - 4 * sag * t * (1 - t), Z(a.w + (b.w - a.w) * t) }; wide[i] = thick; }
        return Shapes.Tube(line, wide, 5, 1, 0, 1, Math.Abs(b.w - a.w) + Math.Abs(b.n - a.n) < Math.Abs(b.u - a.u)); // or an upright one has no width
    }

    internal static List<Place> Make() => new List<Place> { Organ(), Terraces(), Nursery(), Lanterns(), Listeners(), Moorings(), Scenes(), Wayside() };

    // ---- The Organ: columns of dark rock, stairs in front and pipes behind.
    public const double OrganWest = 562, OrganNorth = 588;

    /// <summary>How high its columns stand over the middle of the ground there. In front, to the south, they are stairs.</summary>
    static double Steps(double dw, double dn)
    {
        double back = 13 - dn; // metres in front of the pipes
        if (back < 0) return -1;
        double side = Math.Max(0, Math.Abs(dw) - 9 - 0.25 * back);
        return 9.6 - 0.235 * back - 0.5 * side;
    }

    static Place Organ()
    {
        var p = new Place { Name = "The Organ", West = OrganWest, North = OrganNorth, Reach = 80, Mood = new Mood { R = 0.4, G = 0.36, B = 0.36, Light = 0.95, From = 15, To = 330 } };
        const double wide = 1.08, across = wide * 1.7320508, along = wide * 1.5;
        double ground = Up(OrganWest, OrganNorth);
        var blocks = new Dictionary<(int, int), Block>();
        for (int i = -26; i <= 26; i++)
            for (int j = -34; j <= 20; j++)
            {
                double dw = (i + (j & 1) * 0.5) * across, dn = j * along, w = OrganWest + dw, n = OrganNorth + dn, R1 = Ground.Random(i + 60, j + 60, 1001), R2 = Ground.Random(i + 60, j + 60, 1002);
                double low = Up(w, n), high = ground + Steps(dw, dn) + 0.16 * (R1 - 0.5);
                double behind = dn - 13;
                if (behind > 0)
                {
                    // The pipes: the highest in the middle, with a way in between them.
                    double row = Math.Abs(dw) / 24 + behind / 9;
                    // Where the way goes, the floor is as high as the uppermost step.
                    if (Math.Abs(dw + 7.5) < 1.7 && behind < 6.5 || Math.Abs(dw + 4) < 4.4 && behind > 3 && behind < 6.5) high = ground + 9.4 + 0.1 * (R1 - 0.5);
                    else if (row > 1 || R1 < 0.12) { if (row > 1.15 || R1 < 0.6) continue; high = low + 0.5 + 2.4 * R2; }
                    else high = ground + 12 + 25 * (1 - row) * (0.45 + 0.75 * R2) + 5 * Math.Max(0, Ground.Noise(dw / 4, 3, 1003));
                }
                else if (high < low + 0.25)
                {
                    // Single ones stand around it.
                    if (high < low - 9 || R1 > 0.09) continue;
                    high = low + 0.3 + 1.6 * R2 * R2;
                }
                var key = ((i + 26) / 14, (j + 34) / 14);
                if (!blocks.TryGetValue(key, out var block)) blocks[key] = block = new Block();
                block.Column(w, n, Math.Min(low, high) - 2.5, high, wide * 0.985, 6, Math.PI / 6);
                // Later the tops turn green.
                if (R2 > 0.72 && high > low + 0.3 && high < ground + 14)
                    p.Grow(R1 < 0.5 ? "Nature_Grass" : R1 < 0.75 ? "Nature_LowFern" : "Nature_Bloom", w, n, high, 360 * R1, 0.3 + 0.3 * R1, Stages.Rain * Math.Pow(300, R1));
            }
        foreach (var pair in blocks) p.Add("Columns", pair.Value.Done(), Skin.Stone, 3.2, true).Floor = true;
        for (double a = 0; a < 6.2; a += 0.52) for (double r = 0; r <= 1; r += 0.25) p.Room.Add((OrganWest + 34 * r * Math.Cos(a), OrganNorth - 13 + (Math.Sin(a) > 0 ? 40 : 34) * r * Math.Sin(a), 9));
        double top = ground + 9.45;
        p.Gold(InWilds + 1, OrganWest - 2.2, OrganNorth + 17.6, top);
        p.Box(InWilds, OrganWest + 15.5, OrganNorth - 32, Up(OrganWest + 15.5, OrganNorth - 32), 3, "Sulfur");
        p.Say("Organ1", OrganWest + 3, OrganNorth - 40, Up(OrganWest + 3, OrganNorth - 40));
        p.Say("Organ2", OrganWest + 4.5, OrganNorth + 8.5, ground + 9.6 - 0.235 * 4.5);
        return p;
    }

    // ---- The Terraces: basins of white stone down a slope. First dry, then full.
    public const double TerraceWest = 1133, TerraceNorth = 272;

    static Place Terraces()
    {
        var p = new Place { Name = "The Terraces", West = TerraceWest, North = TerraceNorth, Reach = 85, Mood = new Mood { R = 0.66, G = 0.55, B = 0.4, Light = 1, From = 15, To = 330 } };
        // Down the slope from the highest place near the middle.
        double w = TerraceWest, n = TerraceNorth;
        (double w, double n) Down(double a, double b) { const double e = 7; double gw = Up(a + e, b) - Up(a - e, b), gn = Up(a, b + e) - Up(a, b - e), l = Math.Sqrt(gw * gw + gn * gn) + 1e-6; return (-gw / l, -gn / l); }
        for (int i = 0; i < 34; i++) { var (a, b) = Down(w, n); if (Math.Abs(w - a - TerraceWest) > 38 || Math.Abs(n - b - TerraceNorth) > 38) break; w -= a; n -= b; }
        var (fw, fn) = Down(w, n);
        int number = 0;
        for (int row = 0; row < 8; row++)
        {
            int many = row < 2 ? 2 : row < 6 ? 3 : 2;
            for (int k = 0; k < many; k++)
            {
                double R(int q) => Ground.Random(row * 5 + k, q, 1010);
                double off = (k - (many - 1) / 2.0) * 11.2 + 3 * (R(1) - 0.5) + (row % 2) * 2.5, bw = w - fn * off, bn = n + fw * off, radius = 5 + 1.5 * R(2), high = -1e9;
                double Edge(double a) => radius * (1 + 0.16 * Ground.Noise(Math.Cos(a) * 1.4 + number * 7, Math.Sin(a) * 1.4, 1011));
                for (int i = 0; i < 16; i++) { double a = i * Math.PI / 8; high = Math.Max(high, Up(bw + Edge(a) * Math.Cos(a), bn + Edge(a) * Math.Sin(a))); foreach (double inner in new[] { 0.0, 0.3, 0.6, 0.8 }) high = Math.Max(high, Up(bw + inner * radius * Math.Cos(a), bn + inner * radius * Math.Sin(a)) + 0.62 - 0.5 * inner * inner); }
                double level = high + 0.18;
                const int sides = 28;
                var rings = new (double r, double u)[] { (0.02, -0.75), (0.7, -0.68), (0.84, -0.4), (0.9, -0.04), (0.95, 0.06), (1.0, 0.0), (1.05, -0.3), (1.09, -0.36), (1.16, -1.1), (1.2, -1.2), (1.32, -40) };
                var points = new float[rings.Length * sides * 3];
                for (int i = 0; i < rings.Length; i++)
                    for (int s = 0; s < sides; s++)
                    {
                        double a = 2 * Math.PI * s / sides, r = rings[i].r * Edge(a) * (i > 5 ? 1 + 0.035 * Math.Sin(a * 17) : 1), pw = bw + r * Math.Cos(a), pn = bn + r * Math.Sin(a);
                        Shapes.Put(points, i * sides + s, X(pn), Math.Max(level + rings[i].u, i > 5 ? Up(pw, pn) - 0.7 : -1e9), Z(pw));
                    }
                p.Add("Basin", new Shapes.Shape { Points = points, Triangles = Shapes.Grid(rings.Length - 1, sides, sides, true, true) }, Skin.Sinter, 5, false).Floor = true;
                var water = new float[(sides + 1) * 3]; var fan = new List<int>();
                Shapes.Put(water, sides, X(bn), level - 0.09, Z(bw));
                for (int s = 0; s < sides; s++) { double a = 2 * Math.PI * s / sides, r = 0.905 * Edge(a); Shapes.Put(water, s, X(bn + r * Math.Sin(a)), level - 0.09, Z(bw + r * Math.Cos(a))); fan.AddRange(new[] { sides, s, (s + 1) % sides }); }
                // The upper ones fill first, and the hottest are the wrong colour.
                var full = p.Add("Hot water", new Shapes.Shape { Points = water, Triangles = fan.ToArray() }, row < 2 ? Skin.WarmPool : Skin.Pool, 6, false);
                full.From = Stages.Thaw * Math.Pow(14, (row + R(3)) / 8); full.Bare = true;
                if (R(4) < 0.6) p.Steam.Add(new Vapour { West = bw, North = bn, Up = level - 0.1, Size = radius * 0.6, From = row < 3 ? 0 : full.From });
                for (int q = 0; q < 5; q++)
                {
                    double a = 6.28 * R(20 + q), r = Edge(a) * (0.78 + 0.1 * R(30 + q));
                    p.Grow(R(40 + q) < 0.5 ? "Nature_Coral" : "Nature_Tubes", bw + r * Math.Cos(a), bn + r * Math.Sin(a), level - 0.55, 360 * R(50 + q), 0.45 + 0.6 * R(60 + q), Stages.Eye * Math.Pow(60, R(70 + q)));
                }
                p.Room.Add((bw, bn, radius * 1.35));
                if (row == 4 && k == 1) p.Box(InWilds + 4, bw, bn, level - 0.72, 3, "Sulfur", "Sulfur");
                if (row == 0 && k == 0) p.Say("Terrace1", bw - fw * 8, bn - fn * 8, Up(bw - fw * 8, bn - fn * 8));
                number++;
            }
            w += fw * 8.6; n += fn * 8.6;
        }
        double tw = w + fw * 9, tn = n + fn * 9;
        p.Say("Terrace2", tw, tn, Up(tw, tn));
        return p;
    }

    // ---- The Nursery: two long glasshouses of the Meridian Project.
    public const double NurseryWest = 210, NurseryNorth = 676;

    static Place Nursery()
    {
        var p = new Place { Name = "The Nursery", West = NurseryWest, North = NurseryNorth, Reach = 70, Mood = new Mood { R = 0.34, G = 0.42, B = 0.36, Light = 1, From = 15, To = 330 } };
        const double level = NurseryUp;
        for (int house = 0; house < 2; house++)
        {
            double middle = NurseryWest + (house == 0 ? -10.5 : 10.5), from = NurseryNorth - 19;
            var frame = new List<Shapes.Shape>(); var glass = new Block();
            for (int i = 0; i <= 9; i++)
            {
                double n = from + i * 4.2, fall = house == 1 && i > 4 ? (i - 4) * 0.17 : 0; // the second gave way at one end
                var line = new double[13][]; var thick = new double[13];
                for (int k = 0; k <= 12; k++) { double a = Math.PI * k / 12, u = 5.4 * Math.Sin(a); line[k] = new[] { X(n + u * fall * 1.2), level - 0.4 + u * (1 - 0.5 * fall), Z(middle + 6.2 * Math.Cos(a)) }; thick[k] = 0.09; }
                frame.Add(Shapes.Tube(line, thick, 6, 1, 0, 1, true));
            }
            foreach (double a in new[] { 0.5, 1.05, 1.57, 2.09, 2.64 })
            {
                double u = 5.4 * Math.Sin(a); int to = house == 0 ? 9 : 4;
                frame.Add(Cable((middle + 6.2 * Math.Cos(a), from, level - 0.4 + u), (middle + 6.2 * Math.Cos(a), from + to * 4.2, level - 0.4 + u), 0, 0.05, 4));
            }
            p.Add("Glasshouse", Join(frame), Skin.White, 3, false);
            // Beds along both sides, and a way down the middle.
            for (int i = 0; i < 6; i++)
                foreach (int side in new[] { -1, 1 })
                {
                    double R(int q) => Ground.Random(house * 40 + i * 2 + (side + 1) / 2, q, 1020); double w = middle + side * 3.5, n = from + 3.6 + i * 6.1;
                    if (house == 1 && i == 5) continue;
                    bool lone = house == 0 && i == 4 && side == 1;
                    p.Put(R(1) < 0.6 ? "TreePlanter" : "FlowerPot1", w, n, level, 90 * (int)(4 * R(2)));
                    double Soil = R(1) < 0.6 ? 0.78 : 0.7;
                    // One of them never died.
                    if (lone) { p.Put("Nature_Fern", w, n, level + Soil, 40, 0, 0.7); p.Shine(w - 0.9, n + 0.9, level + 2, 0); continue; }
                    p.Grow(R(3) < 0.4 ? "Nature_Fern" : R(3) < 0.7 ? "Nature_Leaves" : "Nature_Bulb", w, n, level + Soil, 360 * R(4), 0.9 + 0.8 * R(5), Stages.Rain * Math.Pow(40, R(6)));
                    if (R(7) < 0.45) p.Grow(R(8) < 0.5 ? "Nature_Mushroom" : "Nature_RedBush", w + 0.7 * side, n + 1.6, level - 0.1, 360 * R(9), 4 + 3.6 * R(10), Stages.Loosened * Math.Pow(5, R(11)));
                    p.Grow("Nature_LowFern", w - side * 1.3, n + 2.2 * (R(12) - 0.5), level, 360 * R(13), 0.4, Stages.Eye * Math.Pow(20, R(14)));
                }
        }
        // What was in it when it got through the roof.
        p.Grow("Nature_OldTree", NurseryWest + 10.5, NurseryNorth + 9, level - 0.4, 70, 17, Stages.Breathable);
        p.Grow("Nature_RedTree", NurseryWest - 10.5, NurseryNorth - 4, level - 0.2, 10, 10, Stages.Breathable * 1.6);
        p.Put("Nature_Trunk", NurseryWest + 9.4, NurseryNorth + 14, level, 25, 0, 1.4);
        p.Put("WaterCollector1", NurseryWest - 14.5, NurseryNorth - 26.3, level, 0); p.Put("Farm1", NurseryWest, NurseryNorth + 2, level, 0); p.Put("VegetableGrower1", NurseryWest - 1.5, NurseryNorth + 13, level, 90); p.Put("VegetableGrower1", NurseryWest + 1.6, NurseryNorth + 13, level, 90);
        p.Put("pod", NurseryWest, NurseryNorth - 25, level, 0); p.Put("Desktop1", NurseryWest + 6.2, NurseryNorth - 24, level, 0); p.Put("Trashcan1", NurseryWest + 6, NurseryNorth - 26.4, level);
        p.Shine(NurseryWest, NurseryNorth - 8, level + 3.4, 1);
        for (double a = -24; a <= 24; a += 8) for (double b = -30; b <= 24; b += 8) p.Room.Add((NurseryWest + a * 0.8, NurseryNorth + b, 6));
        p.Say("Nursery1", NurseryWest + 4.6, NurseryNorth - 21, level);
        p.Say("Nursery2", NurseryWest - 8.4, NurseryNorth + 0.6, level);
        p.Box(InWilds + 8, NurseryWest - 3.6, NurseryNorth + 17, level, 2, "Seed1", "Vegetable1Seed");
        p.Box(InWilds + 9, NurseryWest + 10.4, NurseryNorth + 16.9, level, 3);
        return p;
    }
    /// <summary>Made level in Pads.</summary>
    internal const double NurseryUp = 120.4;

    // ---- The Lantern Field: stalks in the dark that light up around whoever walks there.
    public const double LanternWest = -984, LanternNorth = 1072;

    static Place Lanterns()
    {
        var p = new Place { Name = "The Lantern Field", West = LanternWest, North = LanternNorth, Reach = 110, Mood = new Mood { R = 0.05, G = 0.13, B = 0.16, Light = 0.75, From = 8, To = 240 } };
        for (int k = 0; k < 150; k++)
        {
            double R(int q) => Ground.Random(k, q, 1030);
            double a = k * 2.399963, r = 6.6 * Math.Sqrt(k + 0.8), w = LanternWest + r * Math.Cos(a), n = LanternNorth + r * Math.Sin(a);
            if (!Clear(w, n, 1)) continue;
            // A third is there from the start. The rest comes with the warmth.
            double from = R(1) < 0.4 ? 0 : Stages.FirstStir * Math.Pow(Stages.Life / Stages.FirstStir, R(2));
            var stalks = new List<Shapes.Shape>(); var bulbs = new List<Shapes.Shape>();
            int many = 3 + (int)(5 * R(3));
            for (int i = 0; i < many; i++)
            {
                double b = 6.28 * R(10 + i), d = 0.5 + 2.6 * R(20 + i), sw = w + d * Math.Cos(b), sn = n + d * Math.Sin(b), tall = (0.9 + 2.3 * R(30 + i)) * (0.7 + 0.6 * R(4)), lean = 0.35 * tall * R(40 + i), foot = Up(sw, sn), big = 0.1 + 0.075 * tall * (0.6 + 0.8 * R(50 + i));
                var line = new double[6][]; var thick = new double[6];
                for (int s = 0; s < 6; s++) { double t = s / 5.0; line[s] = new[] { X(sn + lean * t * t * Math.Sin(b)), foot - 0.2 + (tall + 0.2) * t, Z(sw + lean * t * t * Math.Cos(b)) }; thick[s] = 0.045 * (1 - 0.6 * t) + 0.01; }
                stalks.Add(Shapes.Tube(line, thick, 5, 3, 0.1, 1, true));
                var ball = new double[6][]; var round = new double[6]; var top = line[5];
                for (int s = 0; s < 6; s++) { double t = s / 5.0; ball[s] = new[] { top[0], top[1] - big + 2.3 * big * t, top[2] }; round[s] = big * Math.Sqrt(Math.Max(0.02, 1 - (2 * t - 1) * (2 * t - 1))); }
                bulbs.Add(Shapes.Tube(ball, round, 8, 5, 0.05, 1, true));
            }
            var stem = p.Add("Stalks", Join(stalks), Skin.Dark, 2, false); stem.Bare = true; stem.From = from;
            var glow = p.Add("Lanterns", Join(bulbs), Skin.Glow, 2, false); glow.Bare = true; glow.From = from;
        }
        p.Say("Lantern1", LanternWest + 34, LanternNorth - 74, Up(LanternWest + 34, LanternNorth - 74));
        p.Say("Lantern2", LanternWest + 2.4, LanternNorth + 1.6, Up(LanternWest + 2.4, LanternNorth + 1.6));
        p.Box(InWilds + 12, LanternWest + 31, LanternNorth + 38, Up(LanternWest + 31, LanternNorth + 38), 3, "Osmium");
        return p;
    }

    // ---- The Listeners: dishes that were built to hear something above, and point at something below.
    public const double ListenWest = -782, ListenNorth = 254;

    static Place Listeners()
    {
        var p = new Place { Name = "The Listeners", West = ListenWest, North = ListenNorth, Reach = 75, Mood = new Mood { R = 0.16, G = 0.18, B = 0.26, Light = 0.85, From = 15, To = 330 } };
        for (int k = 0; k < 13; k++)
        {
            double a = 2 * Math.PI * k / 13 + 0.2, r = 27 + 13 * (k % 2), w = ListenWest + r * Math.Cos(a), n = ListenNorth + r * Math.Sin(a);
            if (!Clear(w, n, 2)) continue;
            // All of them towards the same place, over in the East Chasm.
            double turn = Math.Atan2(520 - n, -1150 - w) * 180 / Math.PI + 90; // this model looks to its left
            p.Props.Add(new Prop { Model = "ComAntenna", West = w, North = n, Up = Low(w, n, 3.4) - 0.1, Turn = turn, Size = 1 + 0.35 * Ground.Random(k, 1, 1040), Watches = true });
            p.Room.Add((w, n, 5));
        }
        double u = ListenUp;
        p.Put("pod", ListenWest, ListenNorth, u, 90); p.Put("EnergyGenerator4", ListenWest - 7, ListenNorth + 5, Up(ListenWest - 7, ListenNorth + 5), 30); p.Put("Server1", ListenWest + 5.6, ListenNorth - 1, u, 0); p.Put("Server1", ListenWest + 5.6, ListenNorth + 1, u, 0);
        p.Put("Desktop1", ListenWest + 6, ListenNorth + 4.4, u, 90); p.Seat("Chair1", ListenWest + 6, ListenNorth + 6.4, u, ListenWest + 6, ListenNorth + 4.4);
        p.Shine(ListenWest + 5.8, ListenNorth + 3, u + 3, 3);
        p.Room.Add((ListenWest, ListenNorth, 11));
        p.Say("Listen1", ListenWest + 8.4, ListenNorth + 5, Up(ListenWest + 8.4, ListenNorth + 5));
        p.Say("Listen2", ListenWest - 5, ListenNorth - 8, Up(ListenWest - 5, ListenNorth - 8));
        p.Box(InWilds + 16, ListenWest + 8.6, ListenNorth - 2.4, Up(ListenWest + 8.6, ListenNorth - 2.4), 3, "CircuitBoard1");
        return p;
    }
    internal const double ListenUp = 276.6, FloorUp = 237.6;

    // ---- The Moorings: something is tied down there, until it isn't.
    public const double MooringWest = 17, MooringNorth = -1476;

    static Place Moorings()
    {
        var p = new Place { Name = "The Moorings", West = MooringWest, North = MooringNorth, Reach = 80, Mood = new Mood { R = 0.3, G = 0.27, B = 0.32, Light = 0.95, From = 15, To = 330 } };
        const int rings = 14, sides = 30;
        var points = new float[(rings + 1) * sides * 3];
        double Hump(double t) => 6.2 * Math.Pow(Math.Max(0, 1 - t * t), 0.7);
        for (int i = 0; i <= rings; i++)
            for (int k = 0; k < sides; k++)
            {
                double t = (double)i / rings, a = 2 * Math.PI * k / sides, r = 14 * t * (1 + 0.12 * Ground.Noise(Math.Cos(a) * 1.5 + 4, Math.Sin(a) * 1.5, 1050)), c = Math.Cos(a), s = Math.Sin(a);
                double u = Hump(t) * (1 + 0.1 * Ground.Noise(r * c / 3, r * s / 3, 1051)) + 0.3 * Math.Sin(r * 2.2 + 2 * Ground.Noise(c * 2, s * 2, 1052)) * t * (1 - t) * 4 - 1.6 * Math.Pow(t, 6);
                Shapes.Put(points, i * sides + k, r * s, u, r * c);
            }
        double foot = Up(MooringWest, MooringNorth);
        p.Shapes.Add((new Shapes.Shape { Points = points, Triangles = Shapes.Grid(rings, sides, sides, true, true) }, Skin.Flesh, 5));
        p.Copies.Add(new Copy { Shape = 0, X = X(MooringNorth), Y = foot - 0.7, Z = Z(MooringWest), Size = 1, Until = Stages.Loosened, Breathes = true });
        p.Room.Add((MooringWest, MooringNorth, 17));
        var blocks = new Block(); var tight = new List<Shapes.Shape>(); var loose = new List<Shapes.Shape>();
        for (int k = 0; k < 9; k++)
        {
            double R(int q) => Ground.Random(k, q, 1053); double a = 2 * Math.PI * k / 9 + 0.25 * (R(1) - 0.5), r = 31 + 8 * R(2), w = MooringWest + r * Math.Cos(a), n = MooringNorth + r * Math.Sin(a), u = Up(w, n);
            bool gone = k == 4; // this one was pulled out before anybody came
            p.Put("PlatformForLaunchPad", w, n, Low(w, n, 1.6) - (gone ? 0.9 : 1.1), a * 180 / Math.PI, gone ? 14 : 0, 0.56);
            blocks.Column(w, n, u + 1, u + 2.4, 0.34, 8, 0);
            p.Room.Add((w, n, 4));
            var eye = (w, n, u + 2.2);
            foreach (double side in new[] { -0.45, 0.45 })
            {
                double tw = MooringWest + 6 * Math.Cos(a + side), tn = MooringNorth + 6 * Math.Sin(a + side), over = foot - 0.7 + Hump(6.0 / 14) - 0.1;
                if (!gone) tight.Add(Cable(eye, (tw, tn, over), 0.25, 0.085));
                // Where they lie afterwards.
                var line = new double[14][]; var wide = new double[14];
                for (int i = 0; i < 14; i++) { double t = i / 13.0, d = r - (r - 9 - 7 * R(3)) * t, b = a + (side * 0.9 + 0.22 * Math.Sin(t * 7 + k)) * t, lw = MooringWest + d * Math.Cos(b), ln = MooringNorth + d * Math.Sin(b); line[i] = new[] { X(ln), Math.Max(Up(lw, ln) + 0.08, i == 0 ? u + 2.2 : i == 1 ? u + 1.2 : -1e9), Z(lw) }; wide[i] = 0.085; }
                loose.Add(Shapes.Tube(line, wide, 5, 1, 0));
            }
        }
        p.Add("Rings", blocks.Done(), Skin.Steel, 2, true);
        var held = p.Add("Cables", Join(tight), Skin.Steel, 2, false); held.Until = Stages.Loosened;
        var slack = p.Add("Torn cables", Join(loose), Skin.Steel, 2, false); slack.From = Stages.Loosened; slack.Bare = true;
        void Stand(string model, double w, double n, double turn, double sink = 0.1) { p.Put(model, w, n, Low(w, n, model == "CraftStation1" ? 0.5 : 2) - sink, turn); p.Room.Add((w, n, 5)); }
        Stand("P_Container_02", MooringWest + 44, MooringNorth + 16, 75, 0.25); Stand("P_Char_Barrels_01", MooringWest + 40, MooringNorth + 24, 20); Stand("EnergyGenerator4", MooringWest + 47, MooringNorth + 6, 140); Stand("CraftStation1", MooringWest + 45, MooringNorth - 2, 100);
        p.Say("Moor1", MooringWest + 41, MooringNorth + 10, Up(MooringWest + 41, MooringNorth + 10));
        p.Say("Moor2", MooringWest - 17.5, MooringNorth - 9, Up(MooringWest - 17.5, MooringNorth - 9));
        p.Box(InWilds + 20, MooringWest + 47.5, MooringNorth + 11, Up(MooringWest + 47.5, MooringNorth + 11), 2, "Alloy");
        // Grass comes back first where it lay.
        for (int k = 0; k < 40; k++) { double a = k * 2.4, r = 2 * Math.Sqrt(k), w = MooringWest + r * Math.Cos(a), n = MooringNorth + r * Math.Sin(a); p.Grow(k % 5 == 0 ? "Nature_Blossom" : k % 7 == 0 ? "Nature_Fern" : "Nature_Grass", w, n, Up(w, n) - 0.05, k * 50, 0.35 + 0.4 * Ground.Random(k, 9, 1053), Stages.Loosened * (1.05 + 0.05 * k)); }
        return p;
    }

    // ---- Small scenes on the heights, away from the roads.
    static Place Scenes()
    {
        var p = new Place { Name = "Scenes", Unnamed = true, Reach = Ground.WallStart };
        void Put(double w, double n, string model, double dw, double dn, double turn, double sink = 0.04, double tilt = 0, double size = 1) => p.Put(model, w + dw, n + dn, Up(w + dw, n + dn) - sink, turn, tilt, size);
        void Say(string id, double w, double n) => p.Say(id, w, n, Up(w, n));
        void Box(int number, double w, double n, int level) => p.Box(InScenes + number, w, n, Up(w, n), level);

        // Chairs around a hole that nobody dug.
        { const double w = -246, n = 202; for (int i = 0; i < 7; i++) { double a = i * 2 * Math.PI / 7; p.Seat(i == 3 ? "Chair2" : "Chair1", w + 3.4 * Math.Cos(a), n + 3.4 * Math.Sin(a), Up(w + 3.4 * Math.Cos(a), n + 3.4 * Math.Sin(a)) - 0.04, w + 9 * Math.Cos(a), n + 9 * Math.Sin(a)); } Put(w, n, "Fireplace", 0, 0, 0); p.Room.Add((w, n, 6)); }
        // A game, half finished.
        { const double w = -184, n = -747; Put(w, n, "Pooltable1", 0, 0, 25); Put(w, n, "JukeBox1", 3.8, 1.5, 200); Put(w, n, "EnergyGenerator2", 7.5, 6.5, 0, 0.35); Put(w, n, "TableSmall", -3, 1, 10); p.Room.Add((w, n, 7)); p.Room.Add((w + 7.5, n + 6.5, 4)); }
        // A house without walls.
        { const double w = -791, n = 448, u = FloorUp + 0.14; foreach (var (a, b) in new[] { (-3, -3), (-3, 3), (3, -3) }) p.Put("Foundation", w + a, n + b, u - 5); p.Put("Sofa", w - 4.9, n - 0.2, u, 90); p.Put("TableSmall", w - 2.4, n - 0.2, u, 0); p.Put("BedDouble", w + 4.2, n - 4.2, u, 90); p.Put("Shower1", w - 4.7, n + 4.7, u, 0); p.Put("Counter1", w - 1.2, n + 4.9, u, 0); p.Room.Add((w, n, 11)); Box(3, w + 4.5, n + 4.5, 3); }
        // Beds in the cold, and heaters that all face outwards.
        { const double w = -922, n = -272; Put(w, n, "BedSimple", 0, 0, 0); Put(w, n, "BedSimple", 0, 2.6, 0); Put(w, n, "BedSimple", 0, -2.6, 0); for (int i = 0; i < 6; i++) { double a = i * Math.PI / 3 + 0.5; Put(w, n, "Heater1", 6 * Math.Cos(a), 6 * Math.Sin(a), a * 57.3); } p.Room.Add((w, n, 8)); Say("Scene4", w + 3, n + 1.2); Box(4, w + 4.2, n - 3.9, 3); }
        // The rover that nobody drove here.
        { const double w = 966, n = -887; p.Put("P_Rover_Mark_01", w, n, 105.54, 300); Put(w, n, "P_Barrel_02", 12, 2.5, 40); Put(w, n, "canister", 13, 0.2, 10); p.Room.Add((w, n, 12)); p.Room.Add((w + 7, n - 12, 10)); p.Room.Add((w - 7, n + 12, 10)); Say("Scene5", w + 9.6, n + 5.6); Box(5, w - 9.4, n - 5.4, 3); }
        // Somebody waited here with a game for company.
        { const double w = 1160, n = -940; Put(w, n, "ArcadeMachine1", 0, 0, 0); Put(w, n, "EnergyGenerator2", 6.4, 1, 180); Put(w, n, "Chair2", 0, -4, 0); p.Room.Add((w, n, 6)); p.Room.Add((w + 6.4, n + 1, 4)); }
        // A row of lockers.
        { const double w = -439, n = 1327; for (int i = 0; i < 9; i++) if (i != 6) Put(w, n, "Locker1", -5.2 + 1.3 * i, 0, 270); p.Room.Add((w, n, 8)); Box(7, w + 7.4, n + 2, 3); }
        // The ball.
        {
            const double w = -615, n = 158; double u = Up(w, n);
            var line = new double[17][]; var wide = new double[17];
            for (int i = 0; i <= 16; i++) { double a = Math.PI * i / 16; line[i] = new[] { X(n), u + 3.3 - 3 * Math.Cos(a), Z(w) }; wide[i] = Math.Max(0.02, 3 * Math.Sin(a)); }
            p.Add("Ball", Shapes.Tube(line, wide, 32, 1, 0, 1, true), Skin.Glass, 6, false); p.Room.Add((w, n, 6));
            Say("Scene8", w + 6, n + 2.4);
        }
        // Stones, stacked. One for each time it shook.
        {
            const double w = 175, n = -650; var stones = new List<Shapes.Shape>();
            for (int i = 0; i < 23; i++)
            {
                double a = i * 2.4, r = 2.1 * Math.Sqrt(i + 0.6), cw = w + r * Math.Cos(a), cn = n + r * Math.Sin(a), u = Up(cw, cn) - 0.1; int many = 3 + (int)(4 * Ground.Random(i, 1, 1060));
                for (int k = 0; k < many; k++) { double big = 0.42 * (1 - 0.13 * k); var line = new double[5][]; var wide = new double[5]; for (int q = 0; q < 5; q++) { double t = q / 4.0; line[q] = new[] { X(cn) + 0.05 * Ground.Noise(k * 3, i, 1061), u + big * 0.62 * t, Z(cw) + 0.05 * Ground.Noise(k * 3, i + 40, 1061) }; wide[q] = big * (0.55 + 0.45 * Math.Sin(Math.PI * t)); } stones.Add(Shapes.Tube(line, wide, 7, i * 7 + k, 0.2, 1, true)); u += big * 0.58; }
            }
            p.Add("Stacked stones", Join(stones), Skin.Stone, 2, false); p.Room.Add((w, n, 12)); Say("Scene9", w + 11.5, n); Box(9, w - 11, n + 4, 2);
        }
        // Dinner for more than there were.
        { const double w = 1371, n = 650; p.Put("P_Container_03", w - 7, n, Low(w - 7, n, 3) - 0.05, 90); foreach (int i in new[] { -1, 1 }) Put(w, n, "Table1", 0, 2.02 * i, 0); foreach (int i in new[] { -1, 0, 1 }) foreach (int side in new[] { -1, 1 }) p.Seat("Chair1", w + side * 1.7, n + i * 2.6, Up(w + side * 1.7, n + i * 2.6) - 0.04, w, n + i * 2.6); p.Room.Add((w, n, 9));  Box(10, w - 4.5, n + 5.5, 3); }
        return p;
    }

    // ---- What people left beside the roads: a few things every hundred metres or so, and a line of poles.
    static Place Wayside()
    {
        var p = new Place { Name = "Beside the roads", Unnamed = true, Reach = Ground.WallStart };
        var before = new List<(double w, double n)>();
        int number = 0;
        foreach (var road in Valleys.Routes)
            for (double m = 60; m < road.Length - 30; m += 58)
            {
                number++;
                double R(int q) => Ground.Random(number, q, 1070);
                var (cw, cn) = road.At(m + 30 * R(1), out double dw, out double dn);
                for (int tries = 0; tries < 4; tries++)
                {
                    double side = (tries + number) % 2 * 2 - 1, off = side * (road.Half + 2.2 + 1.6 * (tries / 2)), w = cw - dn * off, n = cn + dw * off;
                    if (!Clear(w, n, 2.4) || before.Exists(b => (b.w - w) * (b.w - w) + (b.n - n) * (b.n - n) < 45 * 45)) continue;
                    before.Add((w, n)); p.Room.Add((w, n, 3));
                    double face = Math.Atan2(-side * dw, side * dn) * 180 / Math.PI; // towards the road
                    void Put(string model, double along, double away, double turn, double sink = 0.05, double tilt = 0, double size = 1)
                    { double pw = w + dw * along - dn * side * away, pn = n + dn * along + dw * side * away; p.Put(model, pw, pn, Up(pw, pn) - sink, face + turn, tilt, size); }
                    switch ((int)(12 * R(2)))
                    {
                        case 0: Put("P_Barrel_02", 0, 0, 20); Put("P_Barrel_02", 2.3, 0.3, 90); Put("canister", -1.6, 0.2, 0); break;
                        case 1: Put("Container1", 0, 0, 15); Put("Container1", 2.4, 0.4, 70, 0.1, 6); break;
                        case 2: Put("TrashMetalsScraps1", 0, 0.8, 0, 0.05, 0, 0.45); Put("canister", 2.6, 0, 40); break;
                        case 3: Put("P_Char_Barrels_01", 0, 0.6, 80, 0.1); break;
                        case 4: Put("Drill1", 0, 0.8, 0, 0.35, 11); break;
                        case 5: Put("EnergyGenerator2", 0, 1.8, 180, 0.35, 9); Put("canister", 4.4, 0, 0); break;
                        case 6: Put("Chair1", 0, 0, 0); Put("canister", 0.9, 0, 0); break;
                        case 7: Put("Heater1", 0, 0, 0); Put("Container1", 2.4, 0.3, 100); break;
                        case 8: Put("TrashAluminiumScraps1", 0, 0.8, 0, 0.05, 0, 0.4); Put("P_Barrel_02", 4.8, 0.5, 60, 0.2, 14); break;
                        case 9: Put("Locker1", 0, 0.4, 270, 0.12, 5); Put("Chair2", 1.8, 0, 160); break;
                        case 10: Put("TrashElectronics1", 0, 0.8, 0, 0.05, 0, 0.42); Put("Beacon", 2.9, 0.4, 0, 0.3, 12); break;
                        default: Put("BedSimple", 0, 0.6, 90); Put("Fireplace", 3.4, 0, 0); break;
                    }
                    break;
                }
            }
        // Signs at the nearest road, for those places that somebody meant to be found.
        foreach (var (text, w, n) in new[] { ("ORGAN", OrganWest, OrganNorth), ("TERRACES", TerraceWest, TerraceNorth), ("NURSERY", NurseryWest, NurseryNorth), ("SIGNALS", ListenWest, ListenNorth), ("STORES 7", MooringWest, MooringNorth) })
        {
            double least = 1e9; Board best = default;
            foreach (var road in Valleys.Routes)
                for (double m = 20; m < road.Length - 10; m += 6)
                {
                    var (cw, cn) = road.At(m, out double dw, out double dn);
                    double far = Math.Sqrt((cw - w) * (cw - w) + (cn - n) * (cn - n));
                    if (far >= least) continue;
                    double side = (w - cw) * -dn + (n - cn) * dw > 0 ? 1 : -1, off = side * (road.Half + 1.6), bw = cw - dn * off, bn = cn + dw * off;
                    if (!Clear(bw, bn, 2) || p.Room.Exists(r => (r.west - bw) * (r.west - bw) + (r.north - bn) * (r.north - bn) < 36)) continue;
                    least = far;
                    // Its north is the map's, and the compass points there.
                    string[] names = { "N", "NW", "W", "SW", "S", "SE", "E", "NE" };
                    int k = (int)Math.Round(Math.Atan2(w - bw, n - bn) / (Math.PI / 4)); 
                    best = new Board { West = bw, North = bn, Up = Up(bw, bn), Turn = Math.Atan2(dn, dw) * 180 / Math.PI, Text = text + "\n" + (int)(Math.Round(far / 10) * 10) + " m " + names[(k + 8) % 8] };
                }
            if (least < 1e9) { p.Boards.Add(best); p.Room.Add((best.West, best.North, 2)); }
        }
        // The line that once fed the lamps. It isn't whole any more.
        for (int r = 0; r < Valleys.Routes.Length; r++)
        {
            var road = Valleys.Routes[r];
            (double w, double n, double u)? last = null;
            var poles = new List<Shapes.Shape>(); var wires = new List<Shapes.Shape>();
            void Close() { if (poles.Count > 0) { p.Add("Poles", Join(poles), Skin.Rust, 2, false); if (wires.Count > 0) p.Add("Wires", Join(wires), Skin.Dark, 2, false).Bare = true; } poles = new List<Shapes.Shape>(); wires = new List<Shapes.Shape>(); }
            int k = 0;
            for (double m = 90; m < road.Length - 40; m += 34, k++)
            {
                var (cw, cn) = road.At(m, out double dw, out double dn);
                double off = road.Half + 1.1, w = cw - dn * off, n = cn + dw * off, lean = Ground.Random(r * 100 + k, 1, 1071);
                if (k % 7 == 6) Close();
                // On the other side where there is no room on this one. The wires hang high over the road.
                foreach (double other in new[] { -off, off + 1.4, -off - 1.4, off + 2.8, -off - 2.8 }) if (!Clear(w, n, 1)) { w = cw - dn * other; n = cn + dw * other; }
                if (!Clear(w, n, 1)) { last = null; continue; }
                double u = Up(w, n), tip = lean < 0.18 ? 2.6 : 0.35 * lean, a = 6.28 * Ground.Random(r * 100 + k, 2, 1071), tw = w + tip * Math.Cos(a), tn = n + tip * Math.Sin(a), high = u + (lean < 0.18 ? 5.2 : 6.1);
                poles.Add(Cable((w, n, u - 0.6), (tw, tn, high), 0, 0.11, 2));
                poles.Add(Cable((tw - dn * 0.8, tn + dw * 0.8, high - 0.35), (tw + dn * 0.8, tn - dw * 0.8, high - 0.35), 0, 0.06, 2));
                p.Room.Add((w, n, 1));
                foreach (double s in new[] { -0.75, 0.75 })
                {
                    var here = (tw - dn * s, tn + dw * s, high - 0.3);
                    if (last is (double, double, double) l) wires.Add(Cable((l.w - dn * s, l.n + dw * s, l.u - 0.3), here, 1.1 + 0.5 * lean, 0.022));
                    else if (lean > 0.5) { double gw = tw - dw * 5 - dn * s, gn = tn - dn * 5 + dw * s; wires.Add(Cable((gw, gn, Up(gw, gn) + 0.03), here, 0.8, 0.022)); }
                }
                last = lean < 0.18 || lean > 0.93 ? null : (tw, tn, high);
            }
            Close();
        }
        return p;
    }

    /// <summary>The lowest ground under something that stands on more than one foot.</summary>
    static double Low(double west, double north, double wide)
    {
        double low = Up(west, north);
        for (int i = 0; i < 8; i++) low = Math.Min(low, Up(west + wide * Math.Cos(i * Math.PI / 4), north + wide * Math.Sin(i * Math.PI / 4)));
        return low;
    }

    /// <summary>Whether nothing older stands there, and it isn't too steep.</summary>
    static bool Clear(double west, double north, double room)
    {
        double x = X(north), z = Z(west);
        if (Valleys.Away(x, z) < 0.3 || Ruins.Taken(x, z) || Hollows.Near(x, z, room + 2) || Wrecks.Near(west, north, room) || Chasms.Near(x, z, Chasms.Over + 6 + room) || Regions.Deep(west, north) < room) return false;
        foreach (var f in Formations.All) if ((f.West - west) * (f.West - west) + (f.North - north) * (f.North - north) < (f.Size + room + 2) * (f.Size + room + 2)) return false;
        foreach (var l in Waymarks.Lamps) if ((l.West - west) * (l.West - west) + (l.North - north) * (l.North - north) < (room + 2) * (room + 2)) return false;
        foreach (var s in Waymarks.Signs) if ((s.West - west) * (s.West - west) + (s.North - north) * (s.North - north) < (room + 3) * (room + 3)) return false;
        foreach (var t in Tendrils.Land) foreach (var q in t.Line) if ((q[0] - x) * (q[0] - x) + (q[2] - z) * (q[2] - z) < (room + 6) * (room + 6)) return false;
        foreach (var water in Waters.All) if (Waters.Inside(water, x, z, 2) && Ground.Height(x, z) < water.Full + 0.5) return false;
        foreach (var ship in Ships.All) if ((ship.West - west) * (ship.West - west) + (ship.North - north) * (ship.North - north) < 46 * 46) return false;
        if (Regions.Within(west, north, room) || (west + 290) * (west + 290) + (north + 335) * (north + 335) < 95 * 95) return false;
        double sx = Up(west, north + 1.5) - Up(west, north - 1.5), sz = Up(west + 1.5, north) - Up(west - 1.5, north);
        return Math.Sqrt(sx * sx + sz * sz) / 3 < 0.45;
    }
}
