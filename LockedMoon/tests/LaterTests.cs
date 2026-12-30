using System;
using System.Collections.Generic;

namespace LockedMoon.Tests;

/// <summary>Lowgate, the mine and the regions.</summary>
static class LaterTests
{
    static double Now(double w, double n) => Edits.Height(Ground.CentreX + n, Ground.CentreZ + w);

    public static void Run(Action<bool, string> check)
    {
        if (Environment.GetEnvironmentVariable("LOCKEDMOON_PLACES") is string to) { Write(to); return; }
        var ids = new HashSet<int>(); var notes = new HashSet<string>(); var names = new HashSet<string>();
        foreach (var note in Edits.Notes()) if (!notes.Add(note.Id)) check(false, $"two notes are called {note.Id}");
        // Story.cs has every note once, and every one of them lies somewhere.
        var senders = new Dictionary<string, string>();
        foreach (string id in Story.Ids)
        {
            var (sender, text) = Story.Find(id); string first = sender.Split(',')[0];
            check(notes.Contains("LockedMoon_Log_" + id), $"the note {id} lies somewhere");
            check(text.Length > 20 && text.Length < 460 && text == text.Trim() && !text.Contains("\r"), $"the note {id} fits the window");
            foreach (char c in text + sender) if (c > 126) check(false, $"{id} can be shown in the game's font");
            check(!senders.TryGetValue(first, out string known) || known == sender, $"{first} is always called the same");
            senders[first] = sender;
        }
        foreach (string id in Story.Retired) check(!notes.Contains("LockedMoon_Log_" + id), $"the note {id} is gone");
        Console.WriteLine($"{notes.Count} notes from {senders.Count} senders");
        foreach (var site in Ruins.Sites) foreach (var c in site.Chests) ids.Add(c.Id);
        foreach (var place in Later.All)
        {
            string name = place.Name ?? "the mine";
            Console.WriteLine($"{name}: {place.Parts.Count} parts, {place.Copies.Count} copies, {place.Props.Count} things, {place.Lamps.Count} lamps, {place.Notes.Count} notes, {place.Chests.Count} chests");
            if (place.Name != null) check(names.Add(name), $"two places are called {name}");
            foreach (var c in place.Chests)
            {
                check(ids.Add(c.Box.Id), $"two chests have the number {c.Box.Id}");
                check(c.Box.Id >= (Array.Exists(Ships.All, x => x.Name == name) ? 172000001 : Later.InMine) && c.Box.Id < 172001000, $"{c.Box.Id} is one of the later places' numbers");
                check(c.Box.Loot.Length > 0, $"{c.Box.Id} has something in it");
            }
            foreach (var part in place.Parts) Whole(check, part.Name, part.Shape);
            // Everything stands where it can be reached.
            void On(string what, double w, double n, double up, double deep)
            {
                double x = Ground.CentreX + n, z = Ground.CentreZ + w, ground = Now(w, n);
                if (place.Name == null)
                {
                    if (what != "P_Pipes_Insert_03") check(Mine.Air(w, n, up + 0.9, out _) < -0.1, $"{what} at {w:0.0} {n:0.0} is inside the mine ({Mine.Air(w, n, up + 0.9, out _):0.0})");
                    if (!Stock.Has(what)) check(Mine.Air(w, n, up - 0.5, out _) > 0, $"{what} at {w:0.0} {n:0.0} stands on the floor");
                }
                else check(up > ground - deep, $"{what} at {w:0.0} {n:0.0} is {ground - up:0.0} m under the ground");
                check(Math.Sqrt((w - place.West) * (w - place.West) + (n - place.North) * (n - place.North)) < place.Reach, $"{what} at {w:0} {n:0} is within {name}");
                foreach (var site in Ruins.Sites) if (site.Name != place.Name) check((w - site.West) * (w - site.West) + (n - site.North) * (n - site.North) > site.Level * site.Level, $"{what} at {w:0} {n:0} is clear of {site.Name}");
            }
            foreach (var n in place.Notes) On(n.Log.Id, n.Log.West, n.Log.North, n.Up, 0.1);
            foreach (var c in place.Chests) On("chest " + c.Box.Id, c.Box.West, c.Box.North, c.Up, 0.1);
            foreach (var b in place.Boards) On("sign " + b.Text.Split('\n')[0], b.West, b.North, b.Up, 0.1);
            // The game's large buildings have a foundation, ships are half buried, and posts go deep. What can be reached in and around them is for editor/tools/walk.py.
            foreach (var p in place.Props) On(p.Model, p.West, p.North, p.Up, p.Model == "WreckPilar" ? 8 : p.Model == "Foundation" ? 5.5 : Nature.Has(p.Model) ? 0.8 : p.Model == "P_Container_03" || p.Model == "EnergyGenerator4" ? 1.2 : p.Model.StartsWith("Ship_B") ? 5.5 : Stock.Has(p.Model) ? 2.4 : p.Model == "TradePlatform1" || p.Model == "ComAntenna" ? 2 : 0.4);
            foreach (var l in place.Lamps) if (place.Name == null) check(Mine.Air(l.West, l.North, l.Up, out _) < 0.6, $"the lamp at {l.West:0.0} {l.North:0.0} {l.Up:0.0} isn't inside rock"); else check(l.Up > Now(l.West, l.North), $"the lamp at {l.West:0} {l.North:0} is above the ground");
            foreach (var (w, n, r) in place.Room)
                foreach (var h in Hollows.All) if (h.Cave) foreach (var (hw, hn) in h.Points) check((w - hw) * (w - hw) + (n - hn) * (n - hn) > r * r, $"{name} is clear of a cave at {w:0} {n:0}");
        }

        // Nothing where people drive, except what spans it.
        foreach (var place in Later.All)
            foreach (var c in place.Copies)
                foreach (var road in Valleys.Routes)
                    for (double m = 0; m < road.Length; m += 3) { var (w, n) = road.At(m, out _, out _); check((w - c.Z + Ground.CentreZ) * (w - c.Z + Ground.CentreZ) + (n - c.X + Ground.CentreX) * (n - c.X + Ground.CentreX) > 36, $"{road.Name} is free at {w:0} {n:0} in {place.Name}"); }
        foreach (var ore in Deposits.AtStart()) check(!Later.Takes(ore.X, ore.Z, 0.5), $"no ore is inside something at {ore.Z - Ground.CentreZ:0} {ore.X - Ground.CentreX:0}");

        MineIsWhole(check);
        Covered(check);
        IceTunnels(check);
        Hiding(check);
    }

    /// <summary>The ground and the things of each place, for editor/tools/walk.py: it knows the shapes of the game's buildings, and checks what can be reached.</summary>
    static void Write(string folder)
    {
        static string N(double v) => v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
        void One(string name, double west, double north, double reach, List<string> lines)
        {
            const double cell = 0.5;
            int m = (int)(2 * reach / cell) + 1;
            var heights = new float[m * m]; var free = new byte[m * m];
            System.Threading.Tasks.Parallel.For(0, m, i =>
            {
                for (int j = 0; j < m; j++)
                {
                    double w = west - reach + i * cell, n = north - reach + j * cell, x = Ground.CentreX + n, z = Ground.CentreZ + w;
                    heights[i * m + j] = (float)Edits.Height(x, z);
                    int taken = Regions.Deep(w, n) < 6 ? 1 : 0;
                    if (Hollows.Near(x, z, 1)) taken |= 2;
                    foreach (var l in Waymarks.Lamps) if ((l.West - w) * (l.West - w) + (l.North - n) * (l.North - n) < 1) taken |= 4;
                    foreach (var f in Formations.All) if ((f.West - w) * (f.West - w) + (f.North - n) * (f.North - n) < f.Size * f.Size) taken |= 8;
                    if (name == "The Held Sea" && heights[i * m + j] < Regions.SeaUp - 0.5 && HeldSea.Beside(w, n) > 1.6 && !HeldSea.Aboard(w, n)) taken |= 16; // solid ice
                    free[i * m + j] = (byte)taken;
                }
            });
            var bytes = new byte[m * m * 4]; Buffer.BlockCopy(heights, 0, bytes, 0, bytes.Length);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, name + ".ground"), bytes);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, name + ".taken"), free);
            lines.Insert(0, $"place\t{N(west)}\t{N(north)}\t{N(reach)}\t{m}\t{N(cell)}");
            System.IO.File.WriteAllLines(System.IO.Path.Combine(folder, name + ".things"), lines);
        }
        var things = new Dictionary<string, List<string>>();
        foreach (var place in Later.All)
        {
            var lines = new List<string>();
            foreach (var p in place.Props) if (!Nature.Has(p.Model)) lines.Add($"prop\t{p.Model}\t{N(p.West)}\t{N(p.North)}\t{N(p.Up)}\t{N(p.Turn)}\t{N(p.Tilt)}\t{N(p.Size)}");
            foreach (var n in place.Notes) lines.Add($"note\t{n.Log.Id}\t{N(n.Log.West)}\t{N(n.Log.North)}\t{N(n.Up)}");
            foreach (var c in place.Chests) lines.Add($"chest\t{c.Box.Id}\t{N(c.Box.West)}\t{N(c.Box.North)}\t{N(c.Up)}");
            foreach (var b in place.Boards) lines.Add($"board\t{b.Text.Split('\n')[0]}\t{N(b.West)}\t{N(b.North)}\t{N(b.Up)}");
            things[place.Name ?? "mine"] = lines;
            if (place.Name == null || Ruins.Sites.Exists(x => x.Name == place.Name)) continue;
            // What was made for it is walked on, too.
            var solid = new List<float>();
            if (place.Unnamed || place.Parts.Exists(x => x.Floor) || place.Name == "The Moorings" || place.Name == "The Nursery" || place.Name == "The Held Sea")
                foreach (var part in place.Parts) if (!part.Bare && part.From <= 0 && part.Name != "Poles") foreach (int i in part.Shape.Triangles) { solid.Add((float)(part.Shape.Points[i * 3 + 2] - Ground.CentreZ)); solid.Add(part.Shape.Points[i * 3 + 1]); solid.Add((float)(part.Shape.Points[i * 3] - Ground.CentreX)); }
            var made = new byte[solid.Count * 4]; Buffer.BlockCopy(solid.ToArray(), 0, made, 0, made.Length);
            if (made.Length > 0) System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, (place.Unnamed ? "Scenes" : place.Name) + ".solid"), made);
            if (place.Unnamed)
            {
                // Each scene by itself, around its note, or its chest if nobody left one. What lies beside the roads has none, and only mustn't stand in each other.
                if (place.Notes.Count == 0) { System.IO.File.WriteAllLines(System.IO.Path.Combine(folder, place.Name + ".beside"), lines); foreach (var part in place.Parts) if (part.Name == "Poles") Console.WriteLine($"{part.Name}: {part.Shape.Triangles.Length / 3} triangles from {part.Shape.Points[2] - Ground.CentreZ:0} {part.Shape.Points[0] - Ground.CentreX:0}"); }
                var spots = place.Notes.ConvertAll(n => (name: n.Log.Id, west: n.Log.West, north: n.Log.North));
                foreach (var c in place.Chests) if (place.Notes.Count > 0 && !spots.Exists(o => (o.west - c.Box.West) * (o.west - c.Box.West) + (o.north - c.Box.North) * (o.north - c.Box.North) < 24 * 24)) spots.Add(("chest " + c.Box.Id, c.Box.West, c.Box.North));
                foreach (var o in spots)
                    One("Scene " + o.name, o.west, o.north, 26, lines.FindAll(l => { var f = l.Split('\t'); double w = double.Parse(f[2], System.Globalization.CultureInfo.InvariantCulture) - o.west, m = double.Parse(f[3], System.Globalization.CultureInfo.InvariantCulture) - o.north; return w * w + m * m < 24 * 24; }));
                continue;
            }
            One(place.Name, place.West, place.North, place.Name == "Lowgate" ? place.Reach + 12 : place.Name == "The Held Sea" ? 126 : place.Reach, new List<string>(lines));
        }
        foreach (var site in Ruins.Sites)
        {
            if (site.Name != "Survey ship" && !Array.Exists(Wrecks.All, w => w.Name == site.Name)) continue;
            var lines = things.TryGetValue(site.Name, out var aboard) ? aboard : new List<string>();
            foreach (var p in site.Pieces) if (p.Model != null) lines.Add($"prop\t{p.Model}\t{N(site.West + p.West)}\t{N(site.North + p.North)}\t{N(Now(site.West + p.West, site.North + p.North) - p.Sink)}\t{N(p.Turn)}\t{N(p.Tilt)}\t{N(p.Scale)}");
            foreach (var n in site.Logs) lines.Add($"note\t{n.Id}\t{N(site.West + n.West)}\t{N(site.North + n.North)}\t{N(Now(site.West + n.West, site.North + n.North))}");
            foreach (var c in site.Chests) lines.Add($"chest\t{c.Id}\t{N(site.West + c.West)}\t{N(site.North + c.North)}\t{N(Now(site.West + c.West, site.North + c.North))}");
            One(site.Name, site.West, site.North, 62, lines);
        }
        // The tunnels: what stands in them, and their middle every half metre, from the street outside.
        var ways = things["mine"];
        ways.AddRange(things["Lowgate"].FindAll(l => l.StartsWith("prop\tP_Corridor")));
        foreach (var run in Mine.Runs)
            for (double m = run == Mine.Runs[0] ? -8 : 0; m < run.Length; m += 0.5)
            {
                var at = run.At(m, out double dw, out double dn);
                double back = Math.Min(0, m);
                ways.Add($"way\t{run.Name}\t{N(at.west + dw * back)}\t{N(at.north + dn * back)}\t{N(at.up)}\t{N(dw)}\t{N(dn)}\t{N(at.half)}");
            }
        System.IO.File.WriteAllLines(System.IO.Path.Combine(folder, "The mine.ways"), ways);
    }

    static void Whole(Action<bool, string> check, string name, Shapes.Shape shape)
    {
        int points = shape.Points.Length / 3;
        foreach (int i in shape.Triangles) if (i < 0 || i >= points) { check(false, $"{name} has a triangle without a point"); return; }
        foreach (float p in shape.Points) if (float.IsNaN(p) || Math.Abs(p) > 5000) { check(false, $"{name} has a point nowhere"); return; }
        check(shape.Triangles.Length > 0, $"{name} can be seen");
        // A line without any width can't.
        double area = 0;
        for (int i = 0; i < shape.Triangles.Length; i += 3)
        {
            int a = shape.Triangles[i] * 3, b = shape.Triangles[i + 1] * 3, c = shape.Triangles[i + 2] * 3; var p = shape.Points;
            double ux = p[b] - p[a], uy = p[b + 1] - p[a + 1], uz = p[b + 2] - p[a + 2], vx = p[c] - p[a], vy = p[c + 1] - p[a + 1], vz = p[c + 2] - p[a + 2];
            area += Math.Sqrt((uy * vz - uz * vy) * (uy * vz - uz * vy) + (uz * vx - ux * vz) * (uz * vx - ux * vz) + (ux * vy - uy * vx) * (ux * vy - uy * vx)) / 2;
        }
        check(area > 1e-3 * shape.Triangles.Length / 3 * 0.02, $"{name} has a surface ({area:0.0000} m2)");
        if (name == "Poles") check(area > 3 * shape.Triangles.Length / 160.0, $"{name} are thick enough to see ({area:0.0} m2)");
    }

    /// <summary>What lies and grows on the ground.</summary>
    static void Covered(Action<bool, string> check)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var kinds = new int[Enum.GetValues(typeof(Cover.Kind)).Length];
        int tiles = 0, most = 0, plants = 0, green = 0;
        double[] stages = { 0, Stages.FirstStir * 3, Stages.Thaw * 3, Stages.Rain * 5, Stages.Eye * 2, Stages.Breathable, Stages.Life * 1.2, Stages.Complete * 1.1 };
        string[] parts = { "far west", "west", "middle", "east", "far east" };
        var many = new int[parts.Length, stages.Length]; var each = new int[parts.Length];
        for (int i = -86; i <= 86; i += 5)
            for (int j = -86; j <= 86; j += 7)
            {
                var items = Cover.Of(i, j);
                if (Math.Sqrt(i * i + j * j) * Cover.Tile > 1700) continue;
                tiles++; most = Math.Max(most, items.Count);
                double west = (i + 0.5) * Cover.Tile; int part = west > 1000 ? 0 : west > 400 ? 1 : west > -400 ? 2 : west > -1000 ? 3 : 4; each[part]++;
                int here = 0;
                foreach (var item in items)
                {
                    kinds[(int)item.Kind]++;
                    if (item.Kind >= Cover.FirstPlant) here++;
                    for (int s = 0; s < stages.Length; s++) if (item.There(stages[s])) many[part, s]++;
                    if (Math.Abs(item.Y - Edits.Height(item.X, item.Z)) > 0.01 || Later.Takes(item.X, item.Z, -1) || double.IsNaN(item.Size) || item.Size <= 0) check(false, $"{item.Kind} at {item.Z - Ground.CentreZ:0} {item.X - Ground.CentreX:0} lies where it should");
                }
                plants = Math.Max(plants, here); if (here > 8) green++;
            }
        Console.WriteLine($"{tiles} squares of ground cover in {clock.ElapsedMilliseconds} ms, at most {most} things and {plants} plants in one, {green} are green in the end");
        Console.WriteLine(string.Join(", ", Array.ConvertAll((Cover.Kind[])Enum.GetValues(typeof(Cover.Kind)), k => $"{k} {(double)kinds[(int)k] / tiles:0.0}")));
        for (int p = 0; p < parts.Length; p++) { var row = new string[stages.Length]; for (int s = 0; s < row.Length; s++) row[s] = ((double)many[p, s] / each[p]).ToString("0"); Console.WriteLine($"  {parts[p]}: {string.Join(" ", row)} for each square as it goes on"); }
        foreach (Cover.Kind k in Enum.GetValues(typeof(Cover.Kind))) check(kinds[(int)k] > 0, $"{k} is somewhere");
        for (int p = 0; p < parts.Length; p++) check(many[p, 0] > 4 * each[p], $"something lies on the ground in the {parts[p]} from the start");
        check(clock.ElapsedMilliseconds < tiles * 25, "a square is worked out quickly");
        var a = Cover.Of(12, -31); var b = Cover.Of(12, -31); bool same = a.Count == b.Count;
        for (int i = 0; same && i < a.Count; i++) same = a[i].X == b[i].X && a[i].Kind == b[i].Kind && a[i].From == b[i].From;
        check(same, "everybody sees the same ground cover");
        clock.Restart(); int triangles = 0, surfaces = 0;
        for (int i = 0; i < 40; i++) foreach (var pair in Cover.Merge(Cover.Of(i - 20, 9), i % 2 == 0 ? 0 : Stages.Rain)) { Whole(check, pair.Key.ToString(), pair.Value); triangles += pair.Value.Triangles.Length / 3; surfaces++; }
        Console.WriteLine($"{triangles / 40} triangles in {surfaces / 40.0:0.0} surfaces for each square");
        var hairs = Cover.Hairs(); Console.WriteLine($"{hairs.Count} tufts of hair, one at {hairs[hairs.Count / 2].Z - Ground.CentreZ:0} {hairs[hairs.Count / 2].X - Ground.CentreX:0}, one at {hairs[200].Z - Ground.CentreZ:0} {hairs[200].X - Ground.CentreX:0}"); check(hairs.Count > 150, "there are hairs beside the limbs");
        for (int i = 0; i < 3; i++) Whole(check, "a tuft", Cover.Tuft(i));
    }

    static void MineIsWhole(Action<bool, string> check)
    {
        foreach (var run in Mine.Runs)
        {
            double before = 0, cover = 1e9;
            for (double m = 0; m <= run.Length; m += 0.5)
            {
                var p = run.At(m, out _, out _);
                // Up from below to the floor.
                double floor = p.up - 1.5;
                while (floor < p.up + 2 && Mine.Air(p.west, p.north, floor, out _) > 0) floor += 0.05;
                check(Math.Abs(floor - p.up) < 1.1 || Math.Abs(p.west - Mine.ShaftWest) < 5 && Math.Abs(p.north - Mine.ShaftNorth) < 5, $"{run.Name} has its floor at {p.west:0} {p.north:0} ({floor - p.up:0.0})");
                if (m > 0) check(floor - before < 0.45, $"{run.Name} can be walked at {p.west:0} {p.north:0} (a step of {floor - before:0.00})");
                before = floor;
                foreach (double up in new[] { 0.9, 1.7, 2.2 }) check(Mine.Air(p.west, p.north, p.up + up, out _) < -0.3, $"{run.Name} is high enough at {p.west:0} {p.north:0}");
                if (run.Name != "Adit" || m > 12) cover = Math.Min(cover, Now(p.west, p.north) - p.up - p.high);
            }
            check(cover > 2.5, $"there is rock above {run.Name} ({cover:0.0} m)");
        }

        var holes = Mine.Holes();
        double step = Ground.Size / (double)(Ground.Points - 1);
        Console.WriteLine($"{holes.Count} squares of the ground are left out for the mine");
        check(holes.Count > 0 && holes.Count < 90, "the ground is open at the gate");
        foreach (var (i, j) in holes)
        {
            double w = Ground.MinZ + j * step - Ground.CentreZ, n = Ground.MinX + i * step - Ground.CentreX;
            check(Math.Abs(w - Mine.GateWest) < 8 && Math.Abs(n - Mine.GateNorth) < 16, $"the hole at {w:0} {n:0} is at the gate");
        }

        int triangles = 0, wrong = 0, open = 0;
        foreach (var piece in Mine.Walls())
        {
            check(piece.Points.Length == piece.Normals.Length && piece.Points.Length == piece.Skin.Length, "the walls' points belong together");
            foreach (var (list, points) in new[] { (piece.Rock, piece.Points), (piece.Flesh, piece.Skin) })
                for (int t = 0; t < list.Length; t += 3)
                {
                    double[] P(int k) => new double[] { points[list[t + k] * 3], points[list[t + k] * 3 + 1], points[list[t + k] * 3 + 2] };
                    double[] a = P(0), b = P(1), c = P(2);
                    double ux = b[0] - a[0], uy = b[1] - a[1], uz = b[2] - a[2], vx = c[0] - a[0], vy = c[1] - a[1], vz = c[2] - a[2], nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx, l = Math.Sqrt(nx * nx + ny * ny + nz * nz);
                    if (l < 0.02) continue;
                    double x = (a[0] + b[0] + c[0]) / 3, y = (a[1] + b[1] + c[1]) / 3, z = (a[2] + b[2] + c[2]) / 3;
                    double At(double s) => Mine.Air(z + s * nz / l - Ground.CentreZ, x + s * nx / l - Ground.CentreX, y + s * ny / l, out _);
                    triangles++;
                    if (At(0.35) > At(-0.35)) wrong++;
                    if (Math.Abs(At(0)) > 1.2) open++;
                }
        }
        Console.WriteLine($"{triangles} triangles in the mine, {wrong} seem to face the wrong way, {open} lie off the walls");
        check(wrong < triangles * 0.01, "the walls of the mine face inwards");
        check(open < triangles * 0.01, "the walls of the mine are where the space ends");
        // Each edge belongs to two triangles, or there is a gap to fall through.
        var edges = new Dictionary<(long, long), int>(); var seen = new HashSet<(long, long, long)>();
        foreach (var piece in Mine.Walls())
        {
            long Key(int k) => Hash(piece.Points[k * 3], piece.Points[k * 3 + 1], piece.Points[k * 3 + 2]);
            foreach (var list in new[] { piece.Rock, piece.Flesh })
                for (int t = 0; t < list.Length; t += 3)
                {
                    long a = Key(list[t]), b = Key(list[t + 1]), c = Key(list[t + 2]);
                    if (a == b || b == c || a == c || !seen.Add((a, b, c))) continue;
                    foreach (var (e, f) in new[] { (a, b), (b, c), (c, a) }) { var key = e < f ? (e, f) : (f, e); edges.TryGetValue(key, out int n); edges[key] = n + 1; }
                }
        }
        Ways(check);
        int loose = 0; foreach (var pair in edges) if (pair.Value == 1 && North(pair.Key.Item1) < Mine.GateNorth - 14) loose++;
        Console.WriteLine($"{loose} of {edges.Count} edges in the mine have nothing beside them");
        check(loose == 0, "the walls of the mine have no gaps");
        foreach (var gate in Mine.Gates) check(Mine.Air(gate.West, gate.North, gate.Up + 1, out _) < -0.6, $"gate {gate.Number} stands in the tunnel");
        for (int k = 0; k < 24; k++)
        {
            double a = k * Math.PI / 12, w = Mine.HeartWest + 7 * Math.Cos(a), n = Mine.HeartNorth + 7 * Math.Sin(a);
            check(Mine.Air(w, n, Mine.HeartUp, out _) < 0, "the heart hangs free");
        }
        check(Mine.Inside(Ground.CentreX + Mine.HeartNorth, Mine.ChamberUp, Ground.CentreZ + Mine.HeartWest) && Mine.Depth(Ground.CentreX + Mine.HeartNorth, Mine.ChamberUp + 1.7, Ground.CentreZ + Mine.HeartWest) == 1, "it is dark in the chamber");
        check(!Mine.Inside(Ground.CentreX + Mine.HeartNorth, Now(Mine.HeartWest, Mine.HeartNorth), Ground.CentreZ + Mine.HeartWest), "above the chamber is outside");
        check(Mine.Depth(Ground.CentreX - 338, Now(-300, -338) + 1.7, Ground.CentreZ - 300) == 0, "it isn't dark in the town");
    }

    /// <summary>Everything in the mine can be walked in both directions: walls stop somebody from one side only, so each side counts.</summary>
    static void Ways(Action<bool, string> check)
    {
        var faces = new Dictionary<(int, int), List<double[]>>();
        void Take(float[] points, int[] list)
        {
            for (int t = 0; t < list.Length; t += 3)
            {
                var f = new double[9];
                for (int k = 0; k < 3; k++) { f[k * 3] = points[list[t + k] * 3] - Ground.CentreX; f[k * 3 + 1] = points[list[t + k] * 3 + 1]; f[k * 3 + 2] = points[list[t + k] * 3 + 2] - Ground.CentreZ; }
                for (int i = (int)Math.Floor(Math.Min(f[0], Math.Min(f[3], f[6])) / 2); i <= Math.Floor(Math.Max(f[0], Math.Max(f[3], f[6])) / 2); i++)
                    for (int j = (int)Math.Floor(Math.Min(f[2], Math.Min(f[5], f[8])) / 2); j <= Math.Floor(Math.Max(f[2], Math.Max(f[5], f[8])) / 2); j++)
                    { if (!faces.TryGetValue((i, j), out var here)) faces[(i, j)] = here = new List<double[]>(); here.Add(f); }
            }
        }
        foreach (var piece in Mine.Walls()) { Take(piece.Points, piece.Rock); Take(piece.Skin, piece.Flesh); }
        foreach (var part in Later.All.Find(p => p.Name == "Lowgate").Parts) Take(part.Shape.Points, part.Shape.Triangles);
        // Whether a short step goes through a face, from whichever side.
        bool Blocked(double[] a, double[] b)
        {
            foreach (var key in new HashSet<(int, int)> { ((int)Math.Floor(a[0] / 2), (int)Math.Floor(a[2] / 2)), ((int)Math.Floor(b[0] / 2), (int)Math.Floor(b[2] / 2)) })
            {
                if (!faces.TryGetValue(key, out var here)) continue;
                foreach (var f in here)
                {
                    double S(double[] p, double[] q, int i, int j) // the volume between a line and an edge
                    {
                        double ux = f[i * 3] - p[0], uy = f[i * 3 + 1] - p[1], uz = f[i * 3 + 2] - p[2], vx = f[j * 3] - p[0], vy = f[j * 3 + 1] - p[1], vz = f[j * 3 + 2] - p[2], wx = q[0] - p[0], wy = q[1] - p[1], wz = q[2] - p[2];
                        return wx * (uy * vz - uz * vy) + wy * (uz * vx - ux * vz) + wz * (ux * vy - uy * vx);
                    }
                    double x = S(a, b, 0, 1), y = S(a, b, 1, 2), z = S(a, b, 2, 0);
                    if (!(x > 0 && y > 0 && z > 0 || x < 0 && y < 0 && z < 0)) continue;
                    double ex = f[3] - f[0], ey = f[4] - f[1], ez = f[5] - f[2], gx = f[6] - f[0], gy = f[7] - f[1], gz = f[8] - f[2], nx = ey * gz - ez * gy, ny = ez * gx - ex * gz, nz = ex * gy - ey * gx;
                    double from = (a[0] - f[0]) * nx + (a[1] - f[1]) * ny + (a[2] - f[2]) * nz, to = (b[0] - f[0]) * nx + (b[1] - f[1]) * ny + (b[2] - f[2]) * nz;
                    if (from > 0 != to > 0) return true;
                }
            }
            return false;
        }
        foreach (var run in Mine.Runs)
            foreach (double side in run.Name == "Adit" ? new[] { 0, -0.8, 0.8, -1.4, 1.4 } : new[] { 0, -0.5, 0.5 })
                foreach (double up in new[] { 0.75, 1.3, 1.95 })
                {
                    double[] before = null;
                    // Out in front of the gate as well.
                    for (double m = run.Name == "Adit" ? -9 : 0; m <= run.Length; m += 0.5)
                    {
                        var p = run.At(Math.Max(0, m), out double dw, out double dn);
                        double w = p.west - dn * side + Math.Min(0, m) * dw, n = p.north + dw * side + Math.Min(0, m) * dn;
                        var here = new[] { n, (m < 0 ? Math.Max(p.up, Now(w, n)) : p.up) + up, w };
                        if (before != null && Blocked(before, here)) { check(false, $"{run.Name} can be walked both ways at {w:0.0} {n:0.0}, {up} m up, {m:0.0} m in"); break; }
                        before = here;
                    }
                }
    }

    /// <summary>A place to the centimetre, as one number.</summary>
    static long Hash(double x, double y, double z) => ((long)Math.Round((x + 3000) * 100) << 42) | ((long)Math.Round((z + 3000) * 100) << 21) | (long)Math.Round(y * 100);
    static double North(long hash) => (hash >> 42) / 100.0 - 3000 - Ground.CentreX;

    /// <summary>From how much of what is around it a chest can be seen, at 10 to 45 metres.</summary>
    static double Seen(double west, double north, double up, List<double[]> walls)
    {
        int all = 0, seen = 0; double y = up + 0.7;
        for (int k = 0; k < 48; k++)
            foreach (double far in new[] { 10.0, 20, 32, 45 })
            {
                double a = k * Math.PI / 24, dw = far * Math.Cos(a), dn = far * Math.Sin(a), dy = Now(west + dw, north + dn) + 1.7 - y; all++;
                bool free = true;
                for (double t = 1.5 / far; t < 1 && free; t += 1 / far) free = Now(west + dw * t, north + dn * t) < y + dy * t;
                foreach (var q in walls)
                {
                    if (!free) break;
                    // Where the line meets the triangle: corner, then two sides, as west, up, north.
                    double e1 = q[3], e2 = q[4], e3 = q[5], f1 = q[6], f2 = q[7], f3 = q[8];
                    double h1 = dy * f3 - dn * f2, h2 = dn * f1 - dw * f3, h3 = dw * f2 - dy * f1, d = e1 * h1 + e2 * h2 + e3 * h3;
                    if (Math.Abs(d) < 1e-9) continue;
                    double s1 = west - q[0], s2 = y - q[1], s3 = north - q[2], u = (s1 * h1 + s2 * h2 + s3 * h3) / d;
                    if (u < 0 || u > 1) continue;
                    double q1 = s2 * e3 - s3 * e2, q2 = s3 * e1 - s1 * e3, q3 = s1 * e2 - s2 * e1, v = (dw * q1 + dy * q2 + dn * q3) / d, r = (f1 * q1 + f2 * q2 + f3 * q3) / d;
                    if (v >= 0 && u + v <= 1 && r > 0 && r < 1) free = false;
                }
                if (free) seen++;
            }
        return (double)seen / all;
    }

    /// <summary>Golden chests are for people who look for them.</summary>
    static void Hiding(Action<bool, string> check)
    {
        static double[] Wall(double[] a, double[] b, double[] c) => new[] { a[0], a[1], a[2], b[0] - a[0], b[1] - a[1], b[2] - a[2], c[0] - a[0], c[1] - a[1], c[2] - a[2] };
        foreach (var place in Later.All)
            foreach (var chest in place.Chests)
            {
                if (!chest.Box.Gold || place.Name == null || Array.Exists(Ships.All, x => x.Name == place.Name)) continue; // those are indoors
                double cw = chest.Box.West, cn = chest.Box.North;
                var walls = new List<double[]>();
                void Take(Shapes.Shape shape, Func<double, double, double, double[]> to)
                {
                    for (int i = 0; i < shape.Triangles.Length; i += 3)
                    {
                        var q = new double[3][];
                        for (int k = 0; k < 3; k++) { int o = shape.Triangles[i + k] * 3; q[k] = to(shape.Points[o], shape.Points[o + 1], shape.Points[o + 2]); }
                        if (Math.Abs(q[0][0] - cw) + Math.Abs(q[0][2] - cn) < 14) walls.Add(Wall(q[0], q[1], q[2]));
                    }
                }
                foreach (var part in place.Parts) if (part.Skin != Later.Skin.Ice && part.Skin != Later.Skin.Sea) Take(part.Shape, (x, y, z) => new[] { z - Ground.CentreZ, y, x - Ground.CentreX });
                foreach (var o in place.Copies)
                {
                    if (Math.Abs(o.Z - Ground.CentreZ - cw) + Math.Abs(o.X - Ground.CentreX - cn) > 14) continue;
                    double c = Math.Cos(o.Turn * Math.PI / 180), s = Math.Sin(o.Turn * Math.PI / 180), ct = Math.Cos(o.Tilt * Math.PI / 180), st = Math.Sin(o.Tilt * Math.PI / 180);
                    Take(place.Shapes[o.Shape].shape, (x, y, z) => { double b = y * ct - z * st, l = y * st + z * ct; return new[] { o.Z - Ground.CentreZ + o.Size * (l * c - x * s), o.Y + o.Size * b, o.X - Ground.CentreX + o.Size * (x * c + l * s) }; });
                }
                double seen = Seen(cw, cn, chest.Up, walls);
                Console.WriteLine($"golden chest {chest.Box.Id} in {place.Name}: seen from {seen:P0} of what is around it");
                check(seen < 0.35, $"golden chest {chest.Box.Id} is hidden");
            }
        foreach (var f in Formations.All)
        {
            if (!f.Hides || f.Kind == Formations.Kind.Arch) continue;
            var walls = new List<double[]>();
            foreach (var (w, n, high, wide, _, _) in System.Linq.Enumerable.Concat(Formations.Stones(f), Array.IndexOf(Formations.Golden, f.Number) >= 0 ? Formations.Around(f) : Array.Empty<(double, double, double, double, double, double)>()))
            {
                double up = Now(w, n), r = high * wide * 0.4;
                for (int k = 0; k < 6; k++)
                {
                    double a = k * Math.PI / 3, b = a + Math.PI / 3;
                    double[] P(double q, double u) => new[] { w + r * Math.Cos(q), up + u, n + r * Math.Sin(q) };
                    walls.Add(Wall(P(a, -1), P(b, -1), P(a, high * 0.75))); walls.Add(Wall(P(b, -1), P(b, high * 0.75), P(a, high * 0.75)));
                }
            }
            double seen = Seen(f.ChestWest, f.ChestNorth, Now(f.ChestWest, f.ChestNorth), walls);
            bool gold = Array.Exists(System.Linq.Enumerable.ToArray(Hidden.Sites()), x => x.Chests.Length > 0 && x.Chests[0].Gold && x.Chests[0].Id == 172000400 + f.Number);
            Console.WriteLine($"formation {f.Number} {f.Kind} at {f.West:0} {f.North:0}: seen from {seen:P0}, {Valleys.Away(X(f.North), Z(f.West)):0} m from the road{(gold ? ", GOLD" : "")}");
            if (gold) check(seen < 0.35, $"the golden chest in formation {f.Number} is hidden");
        }
    }
    static double X(double north) => Ground.CentreX + north;
    static double Z(double west) => Ground.CentreZ + west;

    static void IceTunnels(Action<bool, string> check)
    {
        // Somebody can walk through the ice: down from the harbour to the big ship, and out on the other side. Not too steep, and nothing hangs into the way.
        var place = Later.All.Find(p => p.Name == "The Held Sea");
        var ice = new List<(double w, double n, double y)>();
        int wrong = 0, walls = 0;
        foreach (var part in place.Parts)
        {
            if (part.Name != "Sea" && part.Name != "Tunnel in the sea") continue;
            for (int i = 0; i < part.Shape.Triangles.Length; i += 3)
            {
                var q = new double[3, 3]; for (int k = 0; k < 3; k++) for (int l = 0; l < 3; l++) q[k, l] = part.Shape.Points[part.Shape.Triangles[i + k] * 3 + l];
                for (int a = 0; a <= 3; a++) for (int b = 0; a + b <= 3; b++) { double s = a / 3.0, t = b / 3.0, r = 1 - s - t; ice.Add((q[0, 2] * r + q[1, 2] * s + q[2, 2] * t - Ground.CentreZ, q[0, 0] * r + q[1, 0] * s + q[2, 0] * t - Ground.CentreX, q[0, 1] * r + q[1, 1] * s + q[2, 1] * t)); }
                if (part.Name == "Sea") continue;
                double ux = q[1, 0] - q[0, 0], uy = q[1, 1] - q[0, 1], uz = q[1, 2] - q[0, 2], vx = q[2, 0] - q[0, 0], vy = q[2, 1] - q[0, 1], vz = q[2, 2] - q[0, 2], x = uy * vz - uz * vy, y = uz * vx - ux * vz, z = ux * vy - uy * vx, len = Math.Sqrt(x * x + y * y + z * z);
                double mx = (q[0, 0] + q[1, 0] + q[2, 0]) / 3, my = (q[0, 1] + q[1, 1] + q[2, 1]) / 3, mz = (q[0, 2] + q[1, 2] + q[2, 2]) / 3;
                if (len < 0.05 || my > Regions.SeaUp - 4) continue;
                double In(double d) => HeldSea.Air(mz + d * z / len - Ground.CentreZ, mx + d * x / len - Ground.CentreX, my + d * y / len);
                walls++; if (In(0.4) > In(-0.4)) wrong++;
            }
        }
        check(walls > 20000 && wrong < walls / 100, $"the walls of the tunnels are seen from inside ({wrong} of {walls} aren't)");
        var clock = System.Diagnostics.Stopwatch.StartNew(); int faces = 0;
        foreach (var wall in HeldSea.Walls((w, n) => Regions.SeaUp)) faces += wall.Triangles.Length / 3;
        Console.WriteLine($"tunnels of {faces} faces in {clock.ElapsedMilliseconds} ms under the ice");
        foreach (var way in HeldSea.Ways)
        {
            double last = 1e9, low = 1e9;
            for (double m = way == HeldSea.Ways[2] ? 6 : 1; m < HeldSea.Length(way) - 1; m += 1)
            {
                var at = HeldSea.At(way, m, out _, out _); double w = at.West, n = at.North, ground = Now(w, n);
                check(Math.Abs(ground - last) < 0.95 || last > 1e8, $"the way under the ice can be walked at {w:0} {n:0} ({ground - last:0.00})"); last = ground;
                foreach (var o in ice) if ((o.w - w) * (o.w - w) + (o.n - n) * (o.n - n) < 1.6 * 1.6 && o.y > ground + 0.3) low = Math.Min(low, o.y - ground);
            }
            Console.WriteLine($"a way of {HeldSea.Length(way):0} m under the ice, at least {low:0.0} m high in its middle");
            check(low > 2.8, "nothing hangs into the way under the ice");
        }
        var top = place.Parts.Find(p => p.Name == "Sea").Shape;
        int over = 0;
        for (int t = 0; t < top.Triangles.Length; t += 3)
        {
            int a = top.Triangles[t] * 3, b = top.Triangles[t + 1] * 3, c = top.Triangles[t + 2] * 3;
            double y = (top.Points[b + 2] - top.Points[a + 2]) * (double)(top.Points[c] - top.Points[a]) - (top.Points[b] - top.Points[a]) * (double)(top.Points[c + 2] - top.Points[a + 2]);
            if (y < 0) over++;
        }
        check(over < top.Triangles.Length / 3 * 0.12, $"most of the sea faces up ({over} of {top.Triangles.Length / 3} don't)");
    }
}
