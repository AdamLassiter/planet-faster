using System.Collections.Generic;
using System;
using System.IO;
using HarmonyLib;

namespace LockedMoon.Tests;

public static class Tests
{
    static int _failures;

    public static int Run()
    {
        try
        {
            // Which class the game touches first must not matter.
            string first = Environment.GetEnvironmentVariable("LOCKEDMOON_FIRST");
            if (first != null) System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(Ground).Assembly.GetType("LockedMoon." + first, true).TypeHandle);
            if (first != null) { Console.WriteLine($"{first} first: {Ground.Height(1350, 50):0.000} {Ruins.Sites.Count} {Pools.Lava.Level:0.000} {Chunks.All.Length}"); return 0; }
            var parts = new Dictionary<string, Action> { ["shape"] = () => { Shape(); Sides(); }, ["ores"] = () => { Ores(); Gear(); Fuel(); Playthrough(); Ladder(); Patches(); }, ["places"] = () => { ByHand(); Changes(); Places(); Endings(); }, ["regions"] = () => LaterTests.Run(Check), ["growth"] = () => { Sights(); Growth(); if (Environment.GetEnvironmentVariable("LOCKEDMOON_SHAPES") is string to) Draw(to); } };
            string only = Environment.GetEnvironmentVariable("LOCKEDMOON_PARTS");
            foreach (var part in parts) if (only == null || only == part.Key) part.Value();
        }
        catch (Exception e) { Console.WriteLine(e); _failures++; }
        Console.WriteLine(_failures == 0 ? "ALL PASSED" : _failures + " FAILURES");
        return _failures;
    }

    static void Check(bool ok, string what) { if (!ok) { _failures++; Console.WriteLine("FAIL " + what); } }

    static void Shape()
    {
        var time = System.Diagnostics.Stopwatch.StartNew();
        var heights = Ground.Heights();
        Console.WriteLine($"heights: {time.ElapsedMilliseconds} ms");
        time.Restart();
        var textures = Ground.Textures(heights, 3);
        Console.WriteLine($"textures: {time.ElapsedMilliseconds} ms");

        float min = 1, max = 0; double sum = 0; int steep = 0, inside = 0;
        double step = Ground.Size / (double)(Ground.Points - 1);
        for (int j = 1; j < Ground.Points - 1; j++)
            for (int i = 1; i < Ground.Points - 1; i++)
            {
                float h = heights[j, i]; min = Math.Min(min, h); max = Math.Max(max, h);
                double x = i * step - Ground.Size / 2, z = j * step - Ground.Size / 2;
                if (Math.Sqrt(x * x + z * z) > Ground.WallStart) continue;
                double sx = (heights[j, i + 1] - heights[j, i - 1]) * Ground.MaxHeight / (2 * step), sz = (heights[j + 1, i] - heights[j - 1, i]) * Ground.MaxHeight / (2 * step);
                inside++; if (sx * sx + sz * sz > 1) steep++;
            }
        Console.WriteLine($"ground from {min * Ground.MaxHeight:0} to {max * Ground.MaxHeight:0} m, {100.0 * steep / inside:0.0}% steeper than 45 degrees");
        Check((min > 0.01f || Edits.AnyGround) && min > -0.0001f && max < 0.99f, "the ground is not cut off"); // by hand it may be dug to the very bottom
        Check(steep < inside / 5, "most of the ground can be walked on");
        Walks(heights);
        if (Environment.GetEnvironmentVariable("LOCKEDMOON_HEIGHTS") != null) Dump();
        Marks();

        float centre = Ground.Height(Ground.CentreX, Ground.CentreZ), low = centre, high = centre;
        for (int a = 0; a < 360; a += 5)
            for (int d = 0; d <= 40; d += 5)
            {
                float h = Ground.Height(Ground.CentreX + d * Math.Cos(a * Math.PI / 180), Ground.CentreZ + d * Math.Sin(a * Math.PI / 180));
                low = Math.Min(low, h); high = Math.Max(high, h);
            }
        Check(high - low < 0.01f, $"the landing place is flat ({low} to {high})");
        for (int i = 0; i < Ground.Points; i++)
            foreach (float h in new[] { heights[0, i], heights[Ground.Points - 1, i], heights[i, 0], heights[i, Ground.Points - 1] })
                if (Math.Abs(h * Ground.MaxHeight - Ground.Outside) > 0.05f) { Check(false, $"the edge meets the plain around the map ({h * Ground.MaxHeight})"); i = Ground.Points; break; }
        // Changes when the shape does. Once people build here, check it against a fixed number: the ground must not move under buildings.
        for (int k = 0; k < 6; k++) { double x = 400 + 170 * k, z = 300 - 130 * k; sum += Ground.Height(x, z) * (k + 1); }
        Console.WriteLine($"SHAPE {sum:0.000}");
        for (int j = 0; j < Ground.TexturePoints; j += 7)
            for (int i = 0; i < Ground.TexturePoints; i += 7)
            {
                float total = textures[j, i, 0] + textures[j, i, 1] + textures[j, i, 2];
                if (Math.Abs(total - 1) > 0.001f) { Check(false, "textures add up to 1"); return; }
            }

        string picture = Environment.GetEnvironmentVariable("LOCKEDMOON_HEIGHTS"); // for looking at the shape
        if (picture == null) return;
        var bytes = new byte[Ground.Points * Ground.Points * 4];
        Buffer.BlockCopy(heights, 0, bytes, 0, bytes.Length);
        File.WriteAllBytes(picture, bytes);
    }

    static bool[,] _reached;
    const int Coarse = 2;

    /// <summary>Whether somebody without a jetpack can walk from the landing place to everything that isn't down in a chasm.</summary>
    static void Walks(float[,] heights)
    {
        int n = (Ground.Points - 1) / Coarse + 1;
        double step = Ground.Size / (double)(n - 1);
        var reached = _reached = new bool[n, n];
        var open = new int[n * n]; // not Queue<>: see the note on the game's runtime
        int first = 0, last = 0;
        void Go(int i, int j) { if (!reached[j, i]) { reached[j, i] = true; open[last++] = j * n + i; } }
        Go((int)Math.Round((Ground.CentreX - Ground.MinX) / step), (int)Math.Round((Ground.CentreZ - Ground.MinZ) / step));
        while (first < last)
        {
            int at = open[first++], i = at % n, j = at / n;
            foreach (var (di, dj) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int a = i + di, b = j + dj;
                if (a < 0 || b < 0 || a >= n || b >= n) continue;
                if (Math.Abs(heights[b * Coarse, a * Coarse] - heights[j * Coarse, i * Coarse]) * Ground.MaxHeight <= step * 0.9) Go(a, b);
            }
        }
        int inside = 0, can = 0, high = 0, highCan = 0;
        for (int j = 0; j < n; j += 2)
            for (int i = 0; i < n; i += 2)
            {
                double x = Ground.MinX + i * step, z = Ground.MinZ + j * step;
                if (Math.Sqrt((x - Ground.CentreX) * (x - Ground.CentreX) + (z - Ground.CentreZ) * (z - Ground.CentreZ)) > 1700) continue;
                inside++; if (reached[j, i]) can++;
                if (Valleys.Rise(x, z) > 30) { high++; if (reached[j, i]) highCan++; }
            }
        Console.WriteLine($"{100.0 * can / inside:0}% of the moon can be walked to, {100.0 * high / inside:0}% is high ground and {100.0 * highCan / high:0}% of that can be walked to");
        Check(can > inside * 0.75, "most of the moon can be walked to");
        Check(high > inside * 0.35 && high < inside * 0.7, "there is high and low ground");
        foreach (var place in Valleys.Places) Check(Reached(place.west, place.north), $"{place.name} can be walked to");
        int hidden = 0, reachable = 0;
        foreach (var site in Ruins.Sites) if (site.Name == "Formation") { hidden++; if (Reached(site.West, site.North)) reachable++; } else if (!Chasms.Near(Ground.CentreX + site.North, Ground.CentreZ + site.West, 0)) Check(Reached(site.West, site.North), $"{site.Name} at {site.West:0}, {site.North:0} can be walked to");
        foreach (var route in Valleys.Routes)
            for (double m = 0; m < route.Length; m += 5) { var (w, k) = route.At(m, out _, out _); Check(Reached(w, k), $"{route.Name} can be walked at {m} m ({w:0}, {k:0})"); }
        Console.WriteLine($"{reachable} of {hidden} chests among the rocks can be reached on foot");
        Check(reachable > hidden * 0.9, "most hiding places can be walked to");
        foreach (var h in Hollows.All)
        {
            Check(Reached(h.Middle.west, h.Middle.north), $"hollow {h.Number} can be walked into");
            if (h.Closed == Hollows.Plug.None) continue;
            // Without its opening nobody walks in: everything past the plug is lower than the ground around it.
            var (w, k) = h.Points[Math.Min(h.Last, h.PlugAt + 4)]; double x = Ground.CentreX + k, z = Ground.CentreZ + w;
            Check(Ground.Open(x, z) - Ground.Height(x, z) > 6, $"hollow {h.Number} has walls behind its plug ({Ground.Open(x, z) - Ground.Height(x, z):0.0} m)");
        }
        var ores = Deposits.All(); int ore = 0;
        foreach (var o in ores) if (Reached(o.Z - Ground.CentreZ, o.X - Ground.CentreX)) ore++;
        Console.WriteLine($"{100.0 * ore / ores.Count:0}% of the ore can be walked to");
        Check(ore > ores.Count * 0.8, "most of the ore can be walked to");
        // Where people had built before there were valleys, the ground may not move.
        int spots = 0; string which = "";
        foreach (var (w, k, y) in Built())
        {
            double by = Edits.Height(Ground.CentreX + k, Ground.CentreZ + w) - y;
            if (by > 0.1 && spots++ < 6) which += $"\n    {Math.Abs(w):0} m {(w < 0 ? "east" : "west")}, {Math.Abs(k):0} m {(k < 0 ? "south" : "north")}: {by:0.0} m deep";
        }
        Check(spots == 0, $"the ground buries what is built in Chill-1 at {spots} places. Lower it there with the map editor, or raise what is built.{which}");
    }

    /// <summary>The places in tests/built.txt.</summary>
    static List<(double west, double north, double y)> Built()
    {
        var all = new List<(double, double, double)>();
        foreach (string line in File.ReadAllLines(Path.Combine(Path.GetDirectoryName(typeof(Tests).Assembly.Location), "built.txt")))
        {
            if (line.Length == 0 || line[0] == '#') continue;
            var parts = Array.ConvertAll(line.Split(' '), s => double.Parse(s, System.Globalization.CultureInfo.InvariantCulture));
            all.Add((parts[0], parts[1], parts[2]));
        }
        Check(all.Count > 100, "the places where something was built are known");
        return all;
    }

    /// <summary>What the map editor writes is read back as it was, and what it has written for this version makes sense.</summary>
    /// <summary>Writes where things are, for looking at a map of them.</summary>
    static void List(string file)
    {
        var all = new List<string>();
        void One(string kind, double w, double n, double size, string name = "") => all.Add(FormattableString.Invariant($"{kind}\t{w:0.0}\t{n:0.0}\t{size:0.0}\t{name}"));
        foreach (var l in Waymarks.Lamps) One("lamp", l.West, l.North, 1);
        foreach (var r in Waymarks.Rocks()) One("rock", r.Z - Ground.CentreZ, r.X - Ground.CentreX, r.High * r.Wide / 2);
        foreach (var s in Waymarks.Signs) One("sign", s.West, s.North, 2);
        foreach (var b in Waymarks.Beacons) One("beacon", b.West, b.North, 3, b.Place);
        foreach (var s in Ruins.Sites) One("site", s.West, s.North, Math.Max(s.Level, 5), s.Name);
        foreach (var f in Formations.All) One("formation", f.West, f.North, f.Size, f.Kind.ToString());
        foreach (var h in Hollows.All) for (int i = 0; i < h.Points.Length; i++) One("hollow", h.Points[i].west, h.Points[i].north, h.Half[i], h.Number.ToString());
        foreach (var r in Valleys.Routes) for (double m = 0; m < r.Length; m += 8) { var (w, n) = r.At(m, out _, out _); One("road", w, n, r.Half, r.Name); }
        foreach (var o in Deposits.AtStart()) One("ore", o.Z - Ground.CentreZ, o.X - Ground.CentreX, 1, o.Group);
        File.WriteAllLines(file, all.ToArray());
    }

    static void ByHand()
    {
        if (Environment.GetEnvironmentVariable("LOCKEDMOON_LIST") is string list) List(list);
        var known = new HashSet<string>();
        foreach (var r in Waymarks.Rocks()) known.Add(Edits.Key("rock", r.Z - Ground.CentreZ, r.X - Ground.CentreX));
        foreach (var l in Waymarks.Lamps) known.Add(Edits.Key("lamp", l.West, l.North));
        foreach (var b in Waymarks.Beacons) known.Add(Edits.Key("beacon", b.West, b.North));
        foreach (var s in Waymarks.Signs) known.Add(Edits.Key("sign", s.West, s.North));
        foreach (var site in Ruins.Sites)
        {
            foreach (var p in site.Pieces) known.Add(Edits.Key(p.Model ?? "slab", site.West + p.West, site.North + p.North));
            foreach (var c in site.Chests) known.Add(Edits.Key("chest", site.West + c.West, site.North + c.North));
            foreach (var l in site.Logs) known.Add(Edits.Key("note", site.West + l.West, site.North + l.North));
        }
        int lost = 0;
        foreach (var pair in Edits.Changes) if (!known.Contains(pair.Key)) { lost++; Console.WriteLine($"changed by hand, but not there any more: {pair.Key}"); }
        var ids = new HashSet<int>();
        foreach (var a in Edits.New) Check(ids.Add(a.Id) && a.Id < Edits.NextId && a.Id > 0, $"number {a.Id} is used once");
        Console.WriteLine($"by hand: {Edits.Changes.Count} changes, {lost} of them lost, {Edits.New.Count} new things");

        string before = Edits.WriteThings(); var ground = new MemoryStream(); Edits.WriteGround(ground);
        Edits.Clear();
        double x = Ground.MinX + 2000 * (Ground.Size / 4096.0), z = Ground.MinZ + 1000 * (Ground.Size / 4096.0), was = Ground.Height(x, z);
        Edits.SetGround((i, j) => i == 2000 && j == 1000 ? (short)-250 : (short)0);
        Check(Math.Abs(Edits.Height(x, z) - was + 2.5) < 1e-3 && Ground.Height(x, z) == was && Edits.Lift(x + 2, z) == 0 && Math.Abs(Edits.Lift(x + Ground.Size / 8192.0, z) + 1.25) < 1e-3, "the ground follows the editor, and the calculated one doesn't");
        var one = new MemoryStream(); Edits.WriteGround(one); Edits.Clear(); one.Position = 0; Edits.ReadGround(one);
        Check(Math.Abs(Edits.Lift(x, z) + 2.5) < 1e-6, "ground is read back");
        const string things = "next\t9\nmoved\trock\t-1.5\t20\t1\t2\t0.25\t0\t90\t0\t2\t2\t2\ngone\tlamp\t5\t6\nnew\t3\tnote\tSomebody\t1\t2\t0\t0\t0\t0\t1\t1\t1\tOne.\\nTwo\\\\three.\n";
        Edits.ReadThings(things); string again = Edits.WriteThings(); Edits.ReadThings(again);
        Check(Edits.WriteThings() == again && Edits.New[0].Text == "One.\nTwo\\three." && Edits.Find("lamp", 5, 6).Gone && Edits.Find("rock", -1.5, 20).Pose.Above == 0.25 && Edits.NextId == 9, "things are read back");
        ground.Position = 0; Edits.Clear(); if (ground.Length > 12) Edits.ReadGround(ground); Edits.ReadThings(before);
        Check(Edits.WriteThings() == before, "the real changes are back");
    }

    /// <summary>Lamps, signs, beacons and rocks help, and are in nobody's way.</summary>
    static void Marks()
    {
        int lit = 0;
        foreach (var lamp in Waymarks.Lamps) { if (lamp.Lit) lit++; Check(Valleys.Away(Ground.CentreX + lamp.North, Ground.CentreZ + lamp.West) < 0 && Reached(lamp.West, lamp.North), $"the lamp at {lamp.West:0}, {lamp.North:0} stands in a valley"); }
        foreach (var route in Valleys.Routes)
        {
            // On a road the next lamp is always near.
            double longest = 0, last = 0;
            for (double m = 0; m <= route.Length; m += 5)
            {
                var (w, n) = route.At(m, out _, out _);
                if (Waymarks.Lamps.Exists(l => (l.West - w) * (l.West - w) + (l.North - n) * (l.North - n) < 60 * 60) || w * w + n * n < 130 * 130) last = m;
                longest = Math.Max(longest, m - last);
            }
            for (double m = 0; m <= route.Length; m += 5)
            {
                var (w, n) = route.At(m, out _, out _);
                foreach (var water in Waters.All) if (!water.Sea && Waters.Inside(water, Ground.CentreX + n, Ground.CentreZ + w) && Ruins.Height(w, n) < water.Full) { Check(false, $"{route.Name} is under {water.Name} at {m} m ({w:0}, {n:0})"); break; }
            }
            Check(longest <= 150, $"{route.Name} has lamps all along, but none for {longest} m");
        }
        Check(Waymarks.Beacons.Length == 10, "ten beacons");
        foreach (var beacon in Waymarks.Beacons)
        {
            var (w, n) = Valleys.Find(beacon.Place);
            double above = Ruins.Height(beacon.West, beacon.North) - Ruins.Height(w, n);
            Check(above > 35, $"the beacon of {beacon.Place} stands {above:0} m above it");
        }
        foreach (var sign in Waymarks.Signs) Check(sign.Boards.Length > 1 && Valleys.Away(Ground.CentreX + sign.North, Ground.CentreZ + sign.West) < -8 && !Ruins.Taken(Ground.CentreX + sign.North, Ground.CentreZ + sign.West), $"the sign at {sign.West}, {sign.North} stands free in a valley");
        var rocks = Waymarks.Rocks(); var again = Waymarks.Rocks();
        Console.WriteLine($"{Waymarks.Lamps.Count} lamps, {lit} lit, and {rocks.Count} rocks");
        Check(rocks.Count > 300 && rocks.Count == again.Count && rocks[rocks.Count - 1].Equals(again[again.Count - 1]), "the rocks are the same every time");
        foreach (var rock in rocks) foreach (var route in Valleys.Routes) for (double m = 0; m < route.Length; m += 10)
        {
            var (w, n) = route.At(m, out _, out _);
            double dx = rock.X - Ground.CentreX - n, dz = rock.Z - Ground.CentreZ - w;
            if (dx * dx + dz * dz < 144) { Check(false, $"a rock stands in the way on {route.Name} at {m} m"); break; }
        }
        Flesh.Make(out var colours, out var bumps);
        const int side = Flesh.Pixels; double across = 0, inside = 0, red = 0, green = 0, blue = 0;
        for (int y = 0; y < side; y++) { across += Math.Abs(colours[y * side * 4] - colours[(y * side + side - 1) * 4]); inside += Math.Abs(colours[(y * side + 500) * 4] - colours[(y * side + 501) * 4]); for (int x = 0; x < side; x += 8) { red += colours[(y * side + x) * 4]; green += colours[(y * side + x) * 4 + 1]; blue += colours[(y * side + x) * 4 + 2]; } }
        Check(across < inside * 4 + side && bumps.Length == colours.Length && red > green * 2 && blue > green * 2, "the skin is purple and has no seam");
    }

    /// <summary>Whether there is ground to walk to within a few metres.</summary>
    static void Dump() { var b = new byte[_reached.Length]; Buffer.BlockCopy(_reached, 0, b, 0, b.Length); File.WriteAllBytes(Environment.GetEnvironmentVariable("LOCKEDMOON_HEIGHTS") + ".reach", b); }

    /// <summary>The ground with what was changed by hand.</summary>
    static double Now(double west, double north) => Edits.Height(Ground.CentreX + north, Ground.CentreZ + west);

    static bool Reached(double west, double north)
    {
        double step = Ground.Size / (double)(_reached.GetLength(0) - 1);
        int i = (int)Math.Round((Ground.CentreX + north - Ground.MinX) / step), j = (int)Math.Round((Ground.CentreZ + west - Ground.MinZ) / step);
        for (int b = -2; b <= 2; b++) for (int a = -2; a <= 2; a++) if (_reached[j + b, i + a]) return true;
        return false;
    }

    static void Sides()
    {
        Check(Climate.SideAt(0) == Danger.None && Climate.SideAt(500) == Danger.Heat && Climate.SideAt(-500) == Danger.Cold, "hot west, cold east");
        double night = 2, sun = -1;
        for (double d = -2800; d <= 2800; d += 10)
        {
            double n = Climate.Night(d), s = Climate.SunHeight(d), t = Climate.SecondsToLast(d);
            Check(n >= 0 && n <= 1 && n <= night, $"it gets lighter towards the west ({d})"); night = n;
            Check(s >= 30 && s <= 60 && s >= sun, $"the sun rises towards the west ({d})"); sun = s;
            Check(t >= 4.9 && (Math.Abs(d) > Climate.Strip) == !double.IsInfinity(t), $"time to last at {d}: {t}");
        }
        for (double d = 350; d <= 1700; d += 10)
            Check(Climate.SecondsToLast(d + 10) <= Climate.SecondsToLast(d) && Climate.SecondsToLast(-d - 10) <= Climate.SecondsToLast(-d), $"further out is never safer ({d})");
        foreach (int d in new[] { 350, 500, 700, 850, 1000 }) Console.WriteLine($"time at {d} m: heat {Climate.SecondsToLast(d):0}, cold {Climate.SecondsToLast(-d):0}");
        Console.WriteLine($"night at the landing place {Climate.Night(0):0.00}, at the edges {Climate.Night(340):0.00} and {Climate.Night(-340):0.00}");
        for (double u = 0; u < 1; u += 0.07)
            for (double v = 0; v < 1; v += 0.01)
                Check(Ground.Mottle(u, v) is > 0.2 and < 0.95 && Math.Abs(Ground.Mottle(u, v) - Ground.Mottle(u + 1, v)) < 1e-6 && Math.Abs(Ground.Mottle(0, v) - Ground.Mottle(0.99999, v)) < 0.01, $"the plain's pattern repeats without a seam ({u}, {v})");
    }

    /// <summary>With what lies under the limbs until they leave.</summary>
    static List<Deposits.Ore> AllOre() { var all = Deposits.AtStart(); all.AddRange(Chasms.OnTheFloor().FindAll(o => !Ruins.Taken(o.X, o.Z))); return all; }

    static void Ores()
    {
        var a = AllOre(); var b = AllOre();
        Console.WriteLine($"{a.Count} pieces of ore");
        Check(Deposits.All().Count == Deposits.PatchCount * 6, "every piece found a place");
        string save = Environment.GetEnvironmentVariable("PLANETFASTER_SAVE"); // a late save has every ore in it
        if (save != null)
        {
            string text = File.ReadAllText(save);
            foreach (var ore in a) if (ore.Group != OwnOre.Stillglass && text.IndexOf("\"gId\":\"" + ore.Group + "\"", StringComparison.Ordinal) < 0) { Check(false, $"the game knows {ore.Group}"); break; }
            foreach (var vein in Deposits.Veins) if (vein.group != OwnOre.Stillglass) Check(text.IndexOf("\"gId\":\"" + vein.group + "\"", StringComparison.Ordinal) >= 0, $"the game knows {vein.group}");
        }
        var ids = new HashSet<int>();
        foreach (var ore in a) Check(ids.Add(ore.Id) && ore.Id >= 150000000 && ore.Id < 200000000, $"{ore.Id} is used once and is a scene number");
        string moonSave = Environment.GetEnvironmentVariable("LOCKEDMOON_OLD_SAVE");
        if (moonSave != null)
        {
            var culture = System.Globalization.CultureInfo.InvariantCulture;
            int old = 0, ores = 0;
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(moonSave), "\\{\"id\":(\\d+),\"gId\":\"([^\"]*)\"[^{}]*?\"pos\":\"([^\"]*)\",\"rot\":\"([^\"]*)\""))
            {
                var p = Array.ConvertAll(m.Groups[3].Value.Split(','), v => float.Parse(v, culture)); var r = Array.ConvertAll(m.Groups[4].Value.Split(','), v => float.Parse(v, culture));
                if (p.Length < 3 || p[0] == 0 && p[1] == 0 && p[2] == 0) continue;
                bool isOld = Deposits.IsOldPiece(m.Groups[2].Value, p[0], p[1], p[2], r[0], r[2]);
                if (Array.Exists(Deposits.Veins, v => v.group == m.Groups[2].Value)) ores++;
                if (isOld) old++; else Console.WriteLine("kept: " + m.Value);
            }
            Console.WriteLine($"old save: {ores} ore pieces on the ground, {old} would be replaced");
        }
        int middle = 0;
        for (int i = 0; i < a.Count; i++)
        {
            Check(a[i].Equals(b[i]), "the ore lies in the same place every time");
            double dx = a[i].X - Ground.CentreX, dz = a[i].Z - Ground.CentreZ;
            Check(Math.Sqrt(dx * dx + dz * dz) <= Ground.WallStart + 0.1 && Math.Abs(a[i].Y - Ground.Height(a[i].X, a[i].Z)) < 0.05, $"{a[i].Group} lies on the ground inside the wall");
            if (Climate.SideAt(dz) == Danger.None) middle++;
        }
        // The climb: what can be had without a suit, then with each level.
        double Nearest(string ore, double fromMiddle) { double best = 1e9; foreach (var o in a) if (o.Group == ore) best = Math.Min(best, fromMiddle == 0 ? Math.Abs(o.Z - Ground.CentreZ) : Math.Sqrt(Math.Pow(o.X - Ground.CentreX, 2) + Math.Pow(o.Z - Ground.CentreZ, 2))); return best; }
        foreach (string ore in new[] { "Cobalt", "Iron", "Magnesium", "Silicon", "Titanium", "Aluminium", "ice" }) // super alloy, and water
        {
            int safe = 0; foreach (var o in a) if (o.Group == ore && Climate.SideAt(o.Z - Ground.CentreZ) == Danger.None) safe++;
            Console.WriteLine($"{ore}: {safe} pieces in the twilight, the nearest {Nearest(ore, 1):0} m from the landing place");
            Check(safe >= 60 && Nearest(ore, 1) < 700, $"a new game can get {ore}");
        }
        foreach (string ore in new[] { "Iridium", "Sulfur", "Uranim", "Osmium", "Zeolite" }) Check(Nearest(ore, 0) > Climate.Strip, $"{ore} takes a trip into danger");
        Check(Nearest("Iridium", 0) < 420, "iridium for the first heater is close to the edge");
        int last = 0;
        foreach (var suit in Suits.All) foreach (string id in suit.Recipe) if (Array.Exists(a.ToArray(), o => o.Group == id))
        {
            double out_ = Nearest(id, 0); if (out_ <= Climate.Strip) continue;
            int side = Array.Find(a.ToArray(), o => o.Group == id).Z > Ground.CentreZ ? 1 : -1, protection = Suits.All[suit.Level - 2].Protection; // the other suit, one level lower
            last++; Check(Suits.SecondsToLast(side * out_, protection) > 50, $"{id} for {suit.Id} can be reached: {Suits.SecondsToLast(side * out_, protection):0} s");
        }
        Check(last > 5, "the climb was checked");
        Check(middle >= 1800, "there is enough to start with in the twilight");
        foreach (var (ore, x, z) in Deposits.Veins) Check((ore == "Alloy" || Array.Exists(a.ToArray(), o => o.Group == ore)) && Math.Sqrt(x * x + z * z) < Ground.WallStart, $"the {ore} vein is inside the wall, and the ore exists");
    }

    static void Gear()
    {
        string save = Environment.GetEnvironmentVariable("PLANETFASTER_SAVE"), text = save == null ? null : File.ReadAllText(save);
        var known = new HashSet<string> { OwnOre.Stillglass };
        foreach (var suit in Suits.All)
        {
            Check(known.Add(suit.Id) && suit.Id.EndsWith(suit.Level.ToString()), $"{suit.Id} is used once and ends in its level");
            if (suit.Level > 1) Check(Array.IndexOf(suit.Recipe, suit.Id.Substring(0, suit.Id.Length - 1) + (suit.Level - 1)) >= 0, $"{suit.Id} is made from the level before");
            foreach (string id in suit.Recipe)
            {
                Check(known.Contains(id) || text == null || text.IndexOf("\"gId\":\"" + id + "\"", StringComparison.Ordinal) >= 0, $"{id} for {suit.Id} exists");
                if (suit.Level == 1) Check(Deposits.All().Exists(o => o.Group == id && Climate.SideAt(o.Z - Ground.CentreZ) == Danger.None), $"{id} for {suit.Id} lies in the twilight");
            }
            int s = suit.Against == Danger.Heat ? 1 : -1;
            Console.WriteLine($"{suit.Name}: {Suits.SecondsToLast(s * 500, suit.Protection):0} s at 500 m, {Suits.SecondsToLast(s * 700, suit.Protection):0} s at 700 m, {Suits.SecondsToLast(s * 1000, suit.Protection):0} s at 1000 m");
        }
        Check(Suits.SecondsToLast(700, 0) == Climate.SecondsToLast(700), "no suit changes nothing");
    }

    static void Fuel()
    {
        foreach (var b in Supplies.All) Check(b.Fuel == (b.Against == Danger.Heat ? "ice" : "Sulfur") && Array.IndexOf(b.Recipe, b.Fuel) >= 0, $"{b.Id} uses and needs ore from the other side");
        // Two pieces last two minutes, then it lingers for half a minute.
        int pieces = 2, seconds = 0, fading = 0;
        var store = Supplies.Store.From(null, pieces);
        while (seconds < 3600)
        {
            if (store.Pass(5, pieces)) pieces--;
            string text = store.Text("Ice", pieces);
            // Saving and loading at any time changes the time left by less than a minute.
            string again = Supplies.Store.From(text, pieces).Text("Ice", pieces);
            Check(again == text, $"'{text}' is '{again}' after loading");
            float strength = Supplies.Strength(text);
            if (strength == 0) break;
            if (strength < 1) fading += 5;
            seconds += 5;
        }
        Console.WriteLine($"two pieces: {seconds} s, of which fading {fading} s");
        Check(pieces == 0 && Math.Abs(seconds - 150) <= 10 && Math.Abs(fading - 30) <= 10, "supplies last as long as they should");
        Check(Supplies.Strength(null) == 0 && Supplies.Strength("My box") == 0 && Supplies.Strength(new Supplies.Store().Text("Ice", 0)) == 0, "nothing inside, no protection");
        pieces = 1; Check(store.Pass(5, pieces) && Supplies.Strength(store.Text("Ice", 0)) == 1, "it starts again when refilled");
    }

    static void Changes()
    {
        double last = -1, safe = 0;
        foreach (var stage in Stages.All) { Check(stage.Start > last && stage.Safe >= safe, $"{stage.Name} comes after the stage before it"); last = stage.Start; safe = stage.Safe; }
        Check(Stages.At(0).Name == "Held" && Stages.At(Stages.Thaw).Name == "Thaw" && Stages.At(Stages.Thaw - 1).Name == "First Stir" && Stages.At(1e30).Name == "Complete", "the index decides the stage");

        foreach (var c in Chasms.All)
        {
            Chasms.Place(c, 0, 0, out double x, out double z);
            double drop = Ground.Surface(x, z) - Ground.Height(x, z), least = 100, steepest = 0, first = 0, second = 0, before = double.NaN;
            Check(drop > 60, $"the {c.Name} is {drop:0} m deep");
            // The limb covers the hole everywhere.
            for (double along = -c.HalfLength; along <= c.HalfLength; along += 2)
                for (double across = -c.HalfWidth; across <= c.HalfWidth; across += 2)
                {
                    Chasms.Limb(c, along, across, out double lx, out double ly, out double lz);
                    if (Ground.Surface(lx, lz) - Ground.Height(lx, lz) > 1) least = Math.Min(least, ly - Ground.Surface(lx, lz));
                }
            // Along the middle it can be walked.
            for (double along = -c.HalfLength - 10; along <= c.HalfLength + 10; along += 2)
            {
                Chasms.Place(c, along, 0, out x, out z);
                double h = Ground.Height(x, z);
                if (!double.IsNaN(before)) { double s = Math.Abs(h - before) / 2; steepest = Math.Max(steepest, s); if (along < 0) first = Math.Max(first, s); else second = Math.Max(second, s); }
                before = h;
            }
            Check(Math.Min(first, second) < 0.9, $"the {c.Name} can be walked into from one end ({first:0.00}, {second:0.00})");
            Console.WriteLine($"{c.Name}: {drop:0} m deep, the limb lies at least {least:0.0} m above the hole, steepest step along it {steepest:0.00}");
            Check(least > 0, $"the limb closes the {c.Name}");
            
            for (int a = 0; a < 360; a += 10) Check(Chasms.Openness(c, 400 + 160 * Math.Cos(a), 300 + 160 * Math.Sin(a)) == 0, "no chasm at the landing place");
            Upwards(Shapes.Limb(c), c.Name + " limb");
        }
        foreach (var chunk in Chunks.All)
        {
            var shape = Shapes.Chunk(chunk);
            double volume = 0;
            for (int t = 0; t < shape.Triangles.Length; t += 3)
            {
                var p = Corners(shape, t);
                volume += p[0][0] * (p[1][1] * p[2][2] - p[1][2] * p[2][1]) - p[0][1] * (p[1][0] * p[2][2] - p[1][2] * p[2][0]) + p[0][2] * (p[1][0] * p[2][1] - p[1][1] * p[2][0]);
            }
            Check(volume / 6 > chunk.Radius * chunk.Radius * chunk.Radius * 0.5, $"chunk {chunk.Number} faces outwards ({volume / 6:0} m3)");
            Check(Chunks.Ore(chunk).TrueForAll(o => o.Id < 200000000), "ids belong to the scene");
        }
        foreach (bool other in new[] { false, true })
        {
            var lid = Shapes.Lid(10, other);
            for (int t = 0; t < lid.Triangles.Length; t += 3)
            {
                var p = Corners(lid, t); var n = Normal(p);
                if (n[0] * n[0] + n[1] * n[1] + n[2] * n[2] > 1e-6 && n[0] * p[0][0] + n[1] * p[0][1] + n[2] * p[0][2] < 0) { Check(false, "lids face outwards"); break; }
            }
        }

        double opened = 0, longest = 0, closed = 0, most = 0; int times = 0; bool was = false; double lasted = 0;
        for (double t = 0; t < 7200; t += 0.02)
        {
            double open = Eye.Open(t, out _, out _);
            if (open > 0) { opened += 0.02; lasted += 0.02; closed = 0; if (!was) times++; }
            else { longest = Math.Max(longest, lasted); lasted = 0; closed += 0.02; most = Math.Max(most, closed); }
            was = open > 0;
        }
        Console.WriteLine($"in two hours the eye opens {times} times, for {longest:0.0} s at most, and stays closed for {most:0} s at most");
        Check(times == 80 && longest < 2.8 && most < 125, "the eye opens now and then");

        var ids = new HashSet<int>();
        foreach (var ore in AllOre()) Check(ids.Add(ore.Id), "every number is used once");
        foreach (var chunk in Chunks.All) foreach (var ore in Chunks.Ore(chunk)) Check(ids.Add(ore.Id), "every number is used once");
    }

    static void Places()
    {
        var ids = new HashSet<string>(); var texts = new HashSet<string>(); int logs = 0;
        foreach (var site in Ruins.Sites)
        {
            double away = Math.Sqrt(site.West * site.West + site.North * site.North), uneven = Ruins.Unevenness(site.West, site.North, site.Level);
            if (site.Level > 0) Console.WriteLine($"{site.Name}: {site.West:0} m west, {site.North:0} m north, uneven by {uneven:0.0} m");
            Check(away < Ground.WallStart - 60, $"{site.Name} is inside the wall");
            Check(site.Level == 0 || uneven < site.Level * 0.35, $"{site.Name} stands on level ground");
            foreach (var log in site.Logs) { logs++; Check(texts.Add(log.Id) && log.Text.Length > 20, $"{log.Id} has its own text"); foreach (char ch in log.Text) if (ch > 126) { Check(false, $"{log.Id} can be shown in the game's font"); break; } }
            foreach (var chest in site.Chests) Check(ids.Add(chest.Id.ToString()) && chest.Id < 200000000 && chest.Loot.Length <= 12, "chests have their own numbers");
        }
        Console.WriteLine($"{logs} logs, {ids.Count} chests");
    }

    static void Endings()
    {
        double[] song = { 0, 3, 3.6, 6.6, 9.6, 10.2 };
        bool Plays(double[] taps, double speed = 1) { var beat = new Ending.Beat(); bool heard = false; foreach (double t in taps) heard = beat.Tap(100 + t * speed); return heard; }
        Check(Plays(song) && Plays(song, 0.7) && Plays(song, 1.4), "the sleeper knows its beat, a little faster or slower too");
        Check(!Plays(new double[] { 0, 1, 2, 3, 4, 5 }) && !Plays(new double[] { 0, .3, .6, .9, 1.2, 1.5 }) && !Plays(new double[] { 0, 3, 6, 9, 12, 15 }), "and nothing else");
        Check(Plays(new double[] { 0, 3, 3.6, 6.6, 7.2, 10.2, 10.8, 13.8, 16.8, 17.4 }), "a mistake before it doesn't matter");
        var own = new List<double>(); // what is heard at the chasm, from its first beat
        for (int i = 0; i < 2; i++) foreach (double b in Eye.Beats) own.Add(i * Eye.BeatSeconds + b);
        Check(Plays(own.ToArray()), "copying what is heard at the chasm works");

        var done = new HashSet<string>();
        foreach (var slot in Ending.Slots)
        {
            Check(!Ending.Ready(slot.For, 1e13, done.Contains), $"{slot.For} waits for {slot.Title}");
            Check(!Ending.Complete(slot, i => 0) && Ending.Complete(slot, i => 9), $"{slot.Title} knows when it is complete");
            Check(Ruins.Sites.FindAll(s => Array.Exists(s.Slots, x => x.number == slot.Number)).Count == 1, $"{slot.Title} stands in one place");
            done.Add(Ending.Flag(slot.Number));
        }
        Check(Ending.Ready(Outcome.Turning, Stages.Loosened, done.Contains) && !Ending.Ready(Outcome.Turning, Stages.Loosened - 1, done.Contains), "the engines work from Loosened on");
        Check(!Ending.Ready(Outcome.Waking, 1e13, done.Contains), "The Waking needs the beat");
        done.Add(Ending.Beaten);
        Check(Ending.Ready(Outcome.Waking, Stages.Life, done.Contains) && !Ending.Ready(Outcome.Waking, Stages.Life - 1, done.Contains), "The Waking needs the Life stage");
        foreach (Outcome each in new[] { Outcome.Turning, Outcome.Breaker, Outcome.Waking })
            Check(Array.Exists(Ending.Texts, t => t.outcome == each && t.text.Length > 100), $"{each} has its text");
        var sites = Ruins.Sites.FindAll(s => s.Level > 0);
        foreach (var a in sites) foreach (var b in sites) if (a != b) Check(Math.Sqrt(Math.Pow(a.West - b.West, 2) + Math.Pow(a.North - b.North, 2)) > a.Level + b.Level, $"{a.Name} and {b.Name} are apart");
        Climate.Safe = Climate.Everywhere;
        Check(Climate.SideAt(1700) == Danger.None && Climate.SideAt(-1700) == Danger.None, "nothing burns or freezes once the moon turns");
        Climate.Safe = Climate.Strip;
    }

    static void Growth()
    {
        // The edges of every body of water are inside the ground, and it touches nothing it shouldn't.
        foreach (var water in Waters.All)
        {
            double rim = double.MaxValue, floor = double.MaxValue, wet = 0;
            for (double a = -1; a <= 1; a += 0.004)
            {
                rim = Math.Min(rim, Math.Min(Now(water.West + a * water.HalfWest, water.North - water.HalfNorth), Now(water.West + a * water.HalfWest, water.North + water.HalfNorth)));
                rim = Math.Min(rim, Math.Min(Now(water.West - water.HalfWest, water.North + a * water.HalfNorth), Now(water.West + water.HalfWest, water.North + a * water.HalfNorth)));
            }
            for (double w = -water.HalfWest; w < water.HalfWest; w += 4)
                for (double n = -water.HalfNorth; n < water.HalfNorth; n += 4) { double h = Ruins.Height(water.West + w, water.North + n); floor = Math.Min(floor, h); if (h < water.Full) wet += 16; }
            Console.WriteLine($"{water.Name}: rim {rim:0.0} m, floor {floor:0.0} m, full at {water.Full:0.0} m, {wet / 10000:0.0} hectares");
            Check(rim > water.Full + 0.3, $"{water.Name} is held by the ground all around");
            Check(floor < water.Full - 3 && wet > 1500, $"{water.Name} is deep and wide enough");
            Check(Math.Abs(water.West) - water.HalfWest > 40 || Math.Abs(water.North) - water.HalfNorth > 40, $"{water.Name} keeps away from the landing place");
            foreach (var site in Ruins.Sites)
            {
                double low = double.MaxValue;
                for (int a = 0; a < 16; a++) low = Math.Min(low, Ruins.Height(site.West + (site.Level + 2) * Math.Cos(a * Math.PI / 8), site.North + (site.Level + 2) * Math.Sin(a * Math.PI / 8)));
                bool near = Waters.Inside(water, Ground.CentreX + site.North, Ground.CentreZ + site.West, site.Level);
                Check(!near || low > water.Full, $"{site.Name} stays above {water.Name} ({low:0.0} m)");
            }
            foreach (var c in Chasms.All)
                for (double along = -1; along <= 1; along += 0.05)
                    for (int side = -1; side <= 1; side++) { Chasms.Place(c, along * (c.HalfLength + Chasms.Over), side * (c.HalfWidth + Chasms.Over), out double x, out double z); if (Waters.Inside(water, x, z)) { Check(false, $"{water.Name} stays out of the {c.Name}"); along = 2; break; } }
            if (!water.Sea) Check(Waters.Level(water, water.From) < water.Full && Math.Abs(Waters.Level(water, 1e13) - water.Full) < 1e-6 && Waters.Level(water, water.From * 1.3) > Waters.Level(water, water.From), $"{water.Name} rises");
        }

        var plants = Plants.All();
        int trees = plants.FindAll(p => Plants.Kinds[p.Kind].tree).Count, early = plants.FindAll(p => p.From < Stages.Eye).Count;
        Console.WriteLine($"{plants.Count - trees} plants, {trees} trees, {early} before The Eye");
        Check(plants.Count - trees > 600 && trees > 200 && early > 150 && plants.TrueForAll(p => p.From >= Stages.Rain && p.From <= Stages.Complete), "plants grow from Rain to Complete");
        Check(plants.TrueForAll(p => Math.Abs(p.Z - Ground.CentreZ) < Stages.At(p.From).Safe && Math.Abs(p.Y - Edits.Height(p.X, p.Z)) < 0.5), "and where it is neither too hot nor too cold");
        Check(Plants.Moss(1300, 0, false) == 0 && Plants.Moss(-1300, 0, false) == 0 && Plants.Grown(100, 99) == 0 && Plants.Grown(100, 200) == 1, "moss keeps to the twilight");
        double moss = 0; for (int i = 0; i < 400; i++) moss += Plants.Moss((i % 20 - 10) * 60, (i / 20 - 10) * 150, false) / 400;
        Check(moss > 0.4 && moss < 0.95, $"moss covers much of it ({moss:0.00})");

        foreach (var stage in Stages.All)
        {
            int tunes = 0; foreach (var (_, from, to) in Tunes.All) if (from <= stage.Start && stage.Start < to) tunes++;
            Check(tunes >= 3, $"{stage.Name} has {tunes} pieces of music");
        }
        foreach (var (track, from, to) in Tunes.All) Check(Array.Exists(Stages.All, s => s.Start == from) && (to == double.MaxValue || Array.Exists(Stages.All, s => s.Start == to)), $"{track} begins and ends with a stage");

        var names = new HashSet<string>();
        for (double w = -1700; w < 1700; w += 15) for (double n = -1700; n < 1700; n += 15) { var name = Areas.At(w, n, 1e13, i => true); if (name != null) names.Add(name); }
        foreach (var water in Waters.All) Check(names.Contains(water.Name), $"{water.Name} is named");
        Check(names.Contains("Survey ship") && names.Contains("East Chasm") && Areas.At(0, 900, 0, i => true) != "North Chasm" && Areas.At(0, 0, 1e13, i => true) == null, $"places have names, {names.Count} of them");

        var ids = new HashSet<int>(); foreach (var ore in AllOre()) ids.Add(ore.Id);
        foreach (var chunk in Chunks.All) foreach (var ore in Chunks.Ore(chunk)) ids.Add(ore.Id);
        for (int i = 0; i < Gifts.Count; i++) foreach (var ore in Gifts.At(i)) Check(ids.Add(ore.Id) && ore.Id < 200000000 && Math.Abs(ore.Y - Ground.Height(ore.X, ore.Z)) < 0.01, "gifts lie on the ground, with their own numbers");
        for (int i = 0; i < Chasms.Wandering.Length; i++)
        {
            double up = 0, down = 0; for (double t = 0; t < 300; t++) { double d = Chasms.Down(i, t); if (d < 0.1) up++; if (d > 33) down++; }
            Check(up > 30 && down > 60, $"free limb {i} comes and goes ({up:0} s up, {down:0} s down)");
            Upwards(Shapes.Limb(Chasms.Wandering[i]), Chasms.Wandering[i].Name);
        }
        foreach (var bridge in Bridges.All)
        {
            double steep = Bridges.Steepest(bridge), low = double.MaxValue, ends = -99;
            for (int i = 0; i <= 100; i++)
            {
                Bridges.Top(bridge, i / 100.0, out double x, out double y, out double z);
                double above = y - Ground.Height(x, z);
                if (i >= 8 && i <= 92) low = Math.Min(low, above);
                if (i == 0 || i == 100) ends = Math.Max(ends, above);
                Check(!Ruins.Taken(x, z), "the path keeps away from the ruins");
            }
            Console.WriteLine($"Path across the {bridge.Over.Name}: {bridge.Along:0} m along, steepest {steep:0.00}, at least {low:0.0} m above the ground");
            Check(steep < 0.8 && low > 0.3 && ends < 0, $"the {bridge.Over.Name} can be crossed");
            var tube = Bridges.Shape(bridge);
            Bridges.Top(bridge, 0.5, out double mx, out double my, out double mz);
            Check(Bridges.Blocks(bridge, mx, my, mz) && !Bridges.Blocks(bridge, mx, Ground.Height(mx, mz), mz), "a building on the chasm's floor is not in the way");
            double volume = 0;
            for (int t = 0; t < tube.Triangles.Length; t += 3)
            {
                var p = Corners(tube, t); var n = Normal(p);
                volume += ((p[0][0] - mx) * n[0] + (p[0][1] - my) * n[1] + (p[0][2] - mz) * n[2]) / 6;
            }
            Check(volume > 5000, $"the path across the {bridge.Over.Name} faces outwards ({volume:0} m3)");
        }
        foreach (Outcome each in new[] { Outcome.Turning, Outcome.Breaker, Outcome.Waking })
            Check(Array.Exists(Ending.Closing, c => c.outcome == each && c.lines.Length == 3 && Array.TrueForAll(c.lines, l => l.Length < 140)), $"{each} has its last words");
    }

    /// <summary>What the game makes from what, read from the game's own files, as far as the moon asks for it.</summary>
    static readonly Dictionary<string, string[]> Recipes = new Dictionary<string, string[]>
    {
        ["Alloy"] = new[] { "Cobalt", "Iron", "Magnesium", "Silicon", "Titanium", "Aluminium" },
        ["Bacteria1"] = new[] { "Algae1Seed", "WaterBottle1" },
        ["Bioplastic1"] = new[] { "Vegetable3Growable", "Silicon", "WaterBottle1" },
        ["Butterfly1Larvae"] = new[] { "LarvaeBase1", "Mutagen1", "Fertilizer1" },
        ["CircuitBoard1"] = new[] { "Silicon", "Iron", "Aluminium", "NitrogenCapsule1", "Bioplastic1", "Zeolite" },
        ["Explosive"] = new[] { "RedPowder1", "CircuitBoard1" },
        ["Fertilizer1"] = new[] { "Algae1Seed", "Sulfur", "Vegetable0Growable" },
        ["Fertilizer2"] = new[] { "Fertilizer1", "Algae1Seed", "Vegetable1Growable", "MethanCapsule1" },
        ["Fish1Eggs"] = new[] { "Phytoplankton1", "Mutagen1", "Fertilizer1" },
        ["Frog1Eggs"] = new[] { "Phytoplankton1", "Mutagen4", "Fertilizer1" },
        ["FusionEnergyCell"] = new[] { "PulsarQuartz", "Osmium", "Obsidian" },
        ["LarvaeBase1"] = new[] { "Mutagen3", "Phytoplankton1", "Fertilizer2" },
        ["Mutagen1"] = new[] { "Bacteria1", "MethanCapsule1", "Sulfur" },
        ["Mutagen3"] = new[] { "Bacteria1", "NitrogenCapsule1", "Sulfur" },
        ["Mutagen4"] = new[] { "Mutagen3", "Mutagen1" },
        ["PulsarQuartz"] = new[] { "Osmium", "Zeolite", "Iridium", "Uranim", "MethanCapsule1" },
        ["RedPowder1"] = new[] { "Sulfur", "Iridium" },
        ["RocketReactor"] = new[] { "Rod-iridium", "Uranim", "Alloy" },
        ["Rod-iridium"] = new[] { "Iridium" },
        ["Tree1Seed"] = new[] { "TreeRoot", "Mutagen1", "Seed1" },
        ["WaterBottle1"] = new[] { "ice" },
    };

    /// <summary>Plays the moon through on paper: everything it ever asks for can be had on it, by the stage that needs it.</summary>
    static void Playthrough()
    {
        var have = new HashSet<string>();
        var all = new Dictionary<string, string[]>(Recipes) { [Ending.StillCell] = new[] { "FusionEnergyCell", "PulsarQuartz", OwnOre.Stillglass } };
        foreach (var living in Ending.LivingThings) all[living.Id] = living.Recipe;
        foreach (var suit in Suits.All) all[suit.Id] = suit.Recipe;
        foreach (var building in Supplies.All) all[building.Id] = building.Recipe;
        void Make() { bool more = true; while (more) { more = false; foreach (var each in all) if (!have.Contains(each.Key) && Array.TrueForAll(each.Value, have.Contains)) more = have.Add(each.Key); } }
        void Need(string when, params string[] what) { Make(); foreach (string each in what) Check(have.Contains(each), $"{each} can be had by {when}"); }

        foreach (var ore in Deposits.All()) if (Math.Abs(ore.Z - Ground.CentreZ) < Climate.Strip) have.Add(ore.Group);
        Need("the start, without leaving the twilight", "LockedMoonHeatSuit1", "LockedMoonColdSuit1");
        foreach (var ore in Deposits.All()) have.Add(ore.Group);
        have.Add("MethanCapsule1"); have.Add("NitrogenCapsule1"); // gas extractors
        Need("the first suits", "LockedMoonHeatSuit2", "LockedMoonColdSuit2", "LockedMoonCooler1", "LockedMoonBurner1");
        have.Add(OwnOre.Stillglass); have.Add("Obsidian");
        Need("First Stir", "LockedMoonHeatSuit3", "LockedMoonColdSuit3", "LockedMoonCooler2", "LockedMoonBurner2");
        // Seeds lie in the ruins; vegetables and bark grow from them. Algae and plankton need machines that float.
        foreach (var site in Ruins.Sites) foreach (var chest in site.Chests) foreach (string item in chest.Loot)
        {
            if (item.EndsWith("Seed")) have.Add(item.StartsWith("Tree") ? "TreeRoot" : item.Replace("Seed", "Growable"));
            if (item.StartsWith("Seed")) have.Add(item);
        }
        foreach (var water in Waters.All) if (!water.Sea && water.From <= Stages.Thaw) { have.Add("Algae1Seed"); have.Add("Phytoplankton1"); }
        foreach (var slot in Ending.Slots) foreach (var (item, _) in slot.Needs) Need(slot.Title, item);
        Console.WriteLine($"the playthrough on paper ends with {have.Count} kinds of things");
    }

    /// <summary>From which index the game itself allows what the moon asks for. Read from the game's own files; anything not named is allowed earlier or by another unit.</summary>
    static readonly Dictionary<string, double> Allowed = new Dictionary<string, double> { ["FusionEnergyCell"] = 3.8e10, ["Mutagen3"] = 1.22e11, ["Mutagen4"] = 1.42e11, ["CircuitBoard1"] = 1.6e11, ["PulsarQuartz"] = 1.75e11 };

    /// <summary>What opens when, in order: nothing is asked for before it can be made, and no stretch is without anything new.</summary>
    static void Ladder()
    {
        double From(string item)
        {
            double from = item == Ending.StillCell ? Ending.StillCellUnlock : Allowed.TryGetValue(item, out double own) ? own : 0;
            foreach (var living in Ending.LivingThings) if (living.Id == item) { from = Stages.Life; foreach (string each in living.Recipe) from = Math.Max(from, From(each)); return from; }
            foreach (string each in item == Ending.StillCell ? new[] { "FusionEnergyCell", "PulsarQuartz" } : Recipes.TryGetValue(item, out var recipe) ? recipe : new string[0]) from = Math.Max(from, From(each));
            return from;
        }
        var steps = new List<(double at, string what)>();
        foreach (var stage in Stages.All) steps.Add((stage.Start, "stage " + stage.Name));
        foreach (var suit in Suits.All) steps.Add((suit.Unlock, suit.Name));
        foreach (var building in Supplies.All) steps.Add((building.Unlock, building.Name));
        foreach (var gate in Mine.Gates) steps.Add((gate.Opens, "mine gate " + gate.Number));
        foreach (var h in Hollows.All) if (h.Closed != Hollows.Plug.None) steps.Add((h.Opens, (h.Cave ? "cave " : "side valley ") + h.Number));
        foreach (var water in Waters.All) if (!water.Sea) steps.Add((water.From, "water " + water.Name));
        steps.Add((Ending.StillCellUnlock, "still cell"));
        foreach (var slot in Ending.Slots) steps.Add((slot.From, $"{slot.Title} accepts; can be filled at {Fillable(slot):0.##e0}"));
        double Fillable(Ending.Slot slot) { double at = 0; foreach (var (item, _) in slot.Needs) at = Math.Max(at, From(item)); return at; }
        int quartz = 0, cells = 0;
        void Count(string[] loot, double opens) { if (opens < 1.75e11) foreach (string item in loot) { if (item == "PulsarQuartz") quartz++; if (item == "FusionEnergyCell") cells++; } }
        foreach (var site in Ruins.Sites) foreach (var chest in site.Chests)
        {
            double opens = 0;
            foreach (var h in Hollows.All) if (h.Closed != Hollows.Plug.None && (chest.Id == 172000100 + h.Number || chest.Id == 172000140 + h.Number)) opens = h.Opens;
            Count(chest.Loot, opens);
        }
        foreach (var place in Later.All) foreach (var chest in place.Chests) Count(chest.Box.Loot, 0);
        Count(Chunks.Prize.Loot, 0);
        steps.Sort((a, b) => a.at.CompareTo(b.at));
        for (int i = 0; i < steps.Count; i++) Console.WriteLine($"  {steps[i].at,8:0.##e0} {(i > 0 && steps[i - 1].at > 0 ? $"x{steps[i].at / steps[i - 1].at:0.0}" : ""),-7} {steps[i].what}");
        Console.WriteLine($"  lying about before the game allows it: {quartz} pulsar quartz, {cells} fusion cells; a still cell takes 7 quartz");
        // A still cell takes two fusion cells and a quartz. Whoever looks around finds enough before the game lets them be made.
        Check(cells >= 6 && quartz >= 3, "enough lies about for the first still cells");
        for (int i = 1; i < steps.Count; i++) Check(steps[i - 1].at < Stages.FirstStir || steps[i].at <= steps[i - 1].at * 8, $"something new comes between {steps[i - 1].at:0.##e0} and {steps[i].at:0.##e0}");
        Check(From(Ending.StillCell) < Stages.Loosened, "still cells can be made before the first ending can begin");
    }

    /// <summary>Things that only exist as shapes: they face the right way and are where they should be.</summary>
    static void Sights()
    {
        double Volume(Shapes.Shape s)
        {
            double v = 0;
            double[] o = { s.Points[0], s.Points[1], s.Points[2] };
            for (int t = 0; t < s.Triangles.Length; t += 3) { var p = Corners(s, t); var n = Normal(p); v += ((p[0][0] - o[0]) * n[0] + (p[0][1] - o[1]) * n[1] + (p[0][2] - o[2]) * n[2]) / 6; }
            return v;
        }
        var clock = System.Diagnostics.Stopwatch.StartNew(); _ = Ruins.Sites; long sites = clock.ElapsedMilliseconds; _ = Tendrils.Land; long land = clock.ElapsedMilliseconds - sites;
        foreach (var h in Hollows.All) if (h.Cave) { Shapes.Roof(h, true); Shapes.Roof(h, false); } for (int i = 0; i < Tendrils.Land.Count; i++) Tendrils.Shape(Tendrils.Land[i], i); Shapes.EyeBody(); Tendrils.AroundEye(); Tendrils.Ways();
        Console.WriteLine($"sites {sites} ms, tendrils {land} ms, shapes {clock.ElapsedMilliseconds - sites - land} ms");
        int caves = 0, plugs = 0, golden = 0, blue = 0;
        double before = -1;
        foreach (var h in Hollows.All)
        {
            if (h.Closed != Hollows.Plug.None) { plugs++; Check(Volume(Shapes.Plug(h)) > 100, $"plug {h.Number} faces outwards ({Volume(Shapes.Plug(h)):0} m3)"); }
            if (!h.Cave) continue;
            caves++;
            var over = Shapes.Roof(h, true); int up = 0;
            for (int t = 0; t < over.Triangles.Length; t += 3) if (Normal(Corners(over, t))[1] > 0) up++;
            Check(up * 3 > over.Triangles.Length * 0.96, $"roof {h.Number} faces up ({up * 300.0 / over.Triangles.Length:0}%)");
            // Somebody can stand everywhere in it.
            for (int i = h.RoofFrom; i <= h.Last; i++) Check(Hollows.CeilingAt(h, h.Points[i].west, h.Points[i].north) - Ruins.Height(h.Points[i].west, h.Points[i].north) > 3, $"cave {h.Number} is high enough at {i}");
            var under = Shapes.Roof(h, false); int down = 0;
            for (int t = 0; t < under.Triangles.Length; t += 3) if (Normal(Corners(under, t))[1] <= 0) down++;
            Check(down * 3 > under.Triangles.Length * 0.9, $"ceiling {h.Number} faces down ({down * 300.0 / under.Triangles.Length:0}%)");
        }
        var kinds = new Dictionary<Formations.Kind, int>();
        foreach (var f in Formations.All) { kinds.TryGetValue(f.Kind, out int n); kinds[f.Kind] = n + 1; if (f.Kind == Formations.Kind.Arch) Check(Volume(Formations.Arch(f)) > 50, $"arch {f.Number} faces outwards"); if (f.Melts > 0) { Check(f.Melts > before && Formations.Left(f.Melts, f.Melts) == 1 && Formations.Left(f.Melts, f.Melts * 9) == 0 && f.Melts * 8 < Stages.Complete, "ice melts away"); } }
        foreach (var kind in kinds) Console.WriteLine($"{kind.Value} x {kind.Key}");
        foreach (var site in Ruins.Sites) foreach (var chest in site.Chests) if (chest.Gold) golden++; else blue++;
        Console.WriteLine($"{caves} caves, {Hollows.All.Count - caves} side valleys, {plugs} closed; {blue} blue chests and {golden + 1} golden ones; {Tendrils.Land.Count} tendrils; {Wonders.Vents().Count} vents");
        foreach (var h in Hollows.All) Console.WriteLine($"  hollow {h.Number} {(h.Cave ? "cave" : "side valley")} {h.Closed} at {h.Points[0].west:0}, {h.Points[0].north:0}, opens at {h.Opens:0.#e0}");
        Check(caves >= 11 && Hollows.All.Count >= 20 && plugs >= 11 && golden >= 8 && golden <= 14 && blue > 80, "there is much to find, and little gold");
        Check(Tendrils.Land.Count > 25 && Wonders.Vents().Count >= 10, "the land is not empty");
        for (int i = 0; i < Tendrils.Land.Count; i++) Check(Volume(Tendrils.Shape(Tendrils.Land[i], i)) > 100, $"tendril {i} faces outwards");
        foreach (var shape in Tendrils.AroundEye()) Check(Volume(shape) > 50, "the limbs at the eye face outwards");
        Upwards(Shapes.EyeBody(), "the flesh around the eye");
        // Nothing of it lies on the containers near the eye.
        foreach (var site in Ruins.Sites) if (site.Slots.Length > 0 && site.Level == 0 && site.West < 0)
        {
            double dn = Ground.CentreX + site.North, dw = Ground.CentreZ + site.West; Chasms.Place(Chasms.All[2], 0, 0, out double ex, out double ez);
            double far = Math.Sqrt((dn - ex) * (dn - ex) + (dw - ez) * (dw - ez));
            Check(far > Eye.Body((dn - ex) / far, (dw - ez) / far) + 2, $"{site.Name} is outside the flesh ({far:0} m)");
        }
        Pools.Fit();
        foreach (var site in Ruins.Sites) if (site.Slots.Length > 0) foreach (var pool in Pools.All) Check(!Pools.Hurts(pool, Ground.CentreX + site.North, Ruins.Height(site.West, site.North), Ground.CentreZ + site.West, Math.Max(pool.From, 1)), $"{site.Name} is not in {pool.Name}");
        foreach (var route in Valleys.Routes) for (double m = 0; m < route.Length; m += 5) { var (w, n) = route.At(m, out _, out _); foreach (var pool in Pools.All) if (Pools.Hurts(pool, Ground.CentreX + n, Ruins.Height(w, n), Ground.CentreZ + w, 1)) { Check(false, $"{route.Name} leads through {pool.Name}"); m = 1e9; } }
        foreach (var pool in Pools.All)
        {
            int wet = 0, rim = 0;
            for (double w = -1; w <= 1; w += 0.02) for (double n = -1; n <= 1; n += 0.02) if (Now(pool.West + w * pool.HalfWest, pool.North + n * pool.HalfNorth) < pool.Level) { wet++; if (Math.Abs(w) > 0.97 || Math.Abs(n) > 0.97) rim++; }
            Console.WriteLine($"{pool.Name}: {wet * pool.HalfWest * pool.HalfNorth / 2500:0} m2 at {pool.Level:0.0} m");
            Check(wet > 250 && rim == 0, $"{pool.Name} is held by the ground ({wet}, {rim})");
            Check(Pools.Gone(pool, pool.From) == 0 && Pools.Gone(pool, pool.To) == 1, $"{pool.Name} goes");
        }
        // The way across is never too steep, and nowhere so low that the lava reaches it.
        int ways = 0;
        foreach (var (a, b) in Chunks.Links)
        {
            double far = Math.Sqrt((a[0] - b[0]) * (a[0] - b[0]) + (a[2] - b[2]) * (a[2] - b[2])), steep = Math.Abs(a[1] - b[1]) / far;
            Check(steep < 0.75, $"way {ways} can be walked ({steep:0.00} over {far:0} m)");
            Check(Math.Min(a[1], b[1]) > Pools.Lava.Level + 40, $"way {ways} is high above the lava");
            ways++;
        }
        foreach (var shape in Tendrils.Ways()) Check(Volume(shape) > 10, $"the ways face outwards ({Volume(shape):0})");
        foreach (var wreck in Wrecks.All)
        {
            double even = Ruins.Unevenness(wreck.West, wreck.North, 6);
            Console.WriteLine($"{wreck.Name}: uneven by {even:0.0} m");
            Check(even < 0.3, $"{wreck.Name} lies level");
            Check(wreck.Rooms > 0 ? Stock.Has("Ship_B_Interior_" + wreck.Rooms) : Stock.Has(wreck.Model), $"{wreck.Name} is one of the game's ships");
        }
        var a0 = Wonders.Colour(0); var a1 = Wonders.Colour(1e14);
        Check(a0.b > a0.r && a1.g > a1.r && a1.g > a1.b, "the ground goes from pale to green");
        for (double index = 1e4; index < 1e13; index *= 1.02) { var (r, g, b) = Wonders.Colour(index); Check(Math.Abs(r - a0.r) + Math.Abs(g - a0.g) + Math.Abs(b - a0.b) < 0.02, "its colour never jumps"); a0 = (r, g, b); if (_failures > 40) break; }
    }

    /// <summary>For looking at the shapes.</summary>
    static void Draw(string folder)
    {
        void Save(string name, Shapes.Shape s)
        {
            var bytes = new byte[8 + s.Points.Length * 4 + s.Triangles.Length * 4];
            Buffer.BlockCopy(new[] { s.Points.Length, s.Triangles.Length }, 0, bytes, 0, 8);
            Buffer.BlockCopy(s.Points, 0, bytes, 8, s.Points.Length * 4); Buffer.BlockCopy(s.Triangles, 0, bytes, 8 + s.Points.Length * 4, s.Triangles.Length * 4);
            File.WriteAllBytes(Path.Combine(folder, name + ".shape"), bytes);
        }
        foreach (var h in Hollows.All) { if (h.Cave) { Save("roof" + h.Number, Shapes.Roof(h, true)); Save("ceiling" + h.Number, Shapes.Roof(h, false)); } if (h.Closed != Hollows.Plug.None) Save("plug" + h.Number, Shapes.Plug(h)); }
        foreach (var f in Formations.All) if (f.Kind == Formations.Kind.Arch) Save("arch" + f.Number, Formations.Arch(f));
        Save("eye", Shapes.EyeBody()); Save("lid0", Shapes.Lid(13.5, false)); Save("lid1", Shapes.Lid(13.5, true));
        int i = 0; foreach (var s in Tendrils.AroundEye()) Save("limb" + i++, s);
        i = 0; foreach (var s in Tendrils.Ways()) Save("way" + i++, s);
        for (i = 0; i < Tendrils.Land.Count; i++) Save("tendril" + i, Tendrils.Shape(Tendrils.Land[i], i));
        foreach (var c in Chunks.All) { var s = Shapes.Chunk(c); for (int p = 0; p < s.Points.Length; p += 3) { s.Points[p] += (float)c.X; s.Points[p + 1] += (float)c.Top; s.Points[p + 2] += (float)c.Z; } Save("chunk" + c.Number, s); }
        using (var o = new StreamWriter(Path.Combine(folder, "hollows.txt"))) foreach (var h in Hollows.All) { o.Write($"{h.Number} {h.Cave} {h.Closed} {h.RoofFrom} {h.PlugAt}"); for (i = 0; i <= h.Last; i++) o.Write($" {h.Points[i].west:0.0},{h.Points[i].north:0.0},{h.Floor[i]:0.0},{h.Half[i]:0.0}"); o.WriteLine(); }
        using (var o = new StreamWriter(Path.Combine(folder, "rocks.txt"))) foreach (var r in Waymarks.Rocks()) o.WriteLine($"{r.Z - Ground.CentreZ:0.0} {r.X - Ground.CentreX:0.0} {r.Y:0.0} {r.High:0.0} {r.Wide:0.00} {r.Look}");
        File.WriteAllBytes(Path.Combine(folder, "plates.rgba"), Wrecks.Plates()); File.WriteAllBytes(Path.Combine(folder, "lava.rgba"), Wonders.Surface(true, false)); File.WriteAllBytes(Path.Combine(folder, "nitrogen.rgba"), Wonders.Surface(false, true));
    }

    static double[][] Corners(Shapes.Shape s, int t)
    {
        var result = new double[3][];
        for (int i = 0; i < 3; i++) { int p = s.Triangles[t + i] * 3; result[i] = new double[] { s.Points[p], s.Points[p + 1], s.Points[p + 2] }; }
        return result;
    }

    static double[] Normal(double[][] p)
    {
        double ax = p[1][0] - p[0][0], ay = p[1][1] - p[0][1], az = p[1][2] - p[0][2], bx = p[2][0] - p[0][0], by = p[2][1] - p[0][1], bz = p[2][2] - p[0][2];
        return new[] { ay * bz - az * by, az * bx - ax * bz, ax * by - ay * bx };
    }

    static void Upwards(Shapes.Shape s, string name)
    {
        for (int t = 0; t < s.Triangles.Length; t += 3) if (Normal(Corners(s, t))[1] <= 0) { Check(false, $"the {name} faces upwards"); return; }
    }

    static void Patches()
    {
        var harmony = new Harmony("tests");
        harmony.PatchAll(typeof(Ground).Assembly);
        int n = 0;
        foreach (var method in harmony.GetPatchedMethods()) { n++; Console.WriteLine($"patched {method.DeclaringType.Name}.{method.Name}"); }
        Check(n == 17, $"{n} methods patched instead of 17");
    }
}
