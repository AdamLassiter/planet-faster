using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace LockedMoon;

/// <summary>What has been changed by hand in the map editor: ground, moved or removed things, and new ones. It lies on top of the calculated moon,
/// and the calculations never look at it, so a change in one place moves nothing in another. Only facts and maths.</summary>
public static class Edits
{
    /// <summary>Where a thing stands: metres west and north, above the ground there, its turn in degrees around three axes, and its size compared to before.</summary>
    public struct Pose { public double West, North, Above, TiltX, Turn, TiltZ, SizeX, SizeY, SizeZ; }

    /// <summary>A change to a calculated thing, which is known by its kind and its calculated place.</summary>
    public class Change { public string Kind; public double West, North; public bool Gone; public Pose Pose; }

    public class Added
    {
        /// <summary>Never used twice, because saves remember opened chests by it.</summary>
        public int Id;
        /// <summary>rock, lamp, building, slab, chest, gold, safe, note or board.</summary>
        public string Kind;
        /// <summary>Which rock, whose lamp, which building, what is in the chest, or who wrote the note.</summary>
        public string What;
        public string Text = "";
        public Pose Pose;
    }

    // Written into saves when a chest has been opened. Never change it.
    const int FirstChest = 172500000;
    public const string NotePrefix = "LockedMoon_Log_Added";
    /// <summary>Points of the ground in one stored square, along each side.</summary>
    const int Square = 64;
    const int Magic = 0x314D474C;
    /// <summary>Metres for each step of a stored height.</summary>
    public const double Fine = 0.01;

    public static readonly Dictionary<string, Change> Changes = new Dictionary<string, Change>();
    public static readonly List<Added> New = new List<Added>();
    public static int NextId = 1;
    static Dictionary<int, short[]> _ground = new Dictionary<int, short[]>();

    static Edits()
    {
        var all = typeof(Edits).Assembly;
        using (var ground = all.GetManifestResourceStream("ground.bin")) if (ground != null) ReadGround(ground);
        using (var things = all.GetManifestResourceStream("things.txt")) if (things != null) ReadThings(new StreamReader(things, Encoding.UTF8).ReadToEnd());
    }

    public static bool AnyGround => _ground.Count > 0;

    static string F(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);
    static double D(string s) => double.Parse(s, CultureInfo.InvariantCulture);

    public static string Key(string kind, double west, double north) => kind + " " + (west + 0.0).ToString("0.0", CultureInfo.InvariantCulture).Replace("-0.0", "0.0") + " " + (north + 0.0).ToString("0.0", CultureInfo.InvariantCulture);
    public static Change Find(string kind, double west, double north) => Changes.Count > 0 && Changes.TryGetValue(Key(kind, west, north), out var change) ? change : null;

    /// <summary>Metres that the ground has been raised at a point of the height map.</summary>
    static double At(int i, int j)
    {
        if (i < 0 || j < 0 || i >= Ground.Points || j >= Ground.Points) return 0;
        return _ground.TryGetValue(j / Square * 1000 + i / Square, out var square) ? square[j % Square * Square + i % Square] * Fine : 0;
    }

    /// <summary>Metres that the ground has been raised by hand at a place.</summary>
    static double ByHand(double x, double z)
    {
        if (_ground.Count == 0) return 0;
        const double step = Ground.Size / (double)(Ground.Points - 1);
        double u = (x - Ground.MinX) / step, v = (z - Ground.MinZ) / step;
        int i = (int)Math.Floor(u + 1e-7), j = (int)Math.Floor(v + 1e-7);
        u = Math.Max(0, u - i); v = Math.Max(0, v - j);
        double a = At(i, j), b = u > 0 ? At(i + 1, j) : a, c = v > 0 ? At(i, j + 1) : a, d = u > 0 && v > 0 ? At(i + 1, j + 1) : 0;
        return a * (1 - u) * (1 - v) + b * u * (1 - v) + c * (1 - u) * v + d * u * v;
    }

    /// <summary>The calculated ground, as the later places need it.</summary>
    public static double Calculated(double x, double z) => Later.Shape(x, z, Ground.Height(x, z));

    /// <summary>The ground as it is in the game.</summary>
    public static double Height(double x, double z) => Calculated(x, z) + ByHand(x, z);

    /// <summary>How much higher that is than what the older calculations know.</summary>
    public static double Lift(double x, double z) { double old = Ground.Height(x, z); return Later.Shape(x, z, old) - old + ByHand(x, z); }

    public static double Raised(int i, int j) => At(i, j);

    /// <summary>Remembers how much each point of the ground is raised, in steps of <see cref="Fine"/>.</summary>
    public static void SetGround(Func<int, int, short> raised)
    {
        var all = new Dictionary<int, short[]>();
        for (int bj = 0; bj * Square < Ground.Points; bj++)
            for (int bi = 0; bi * Square < Ground.Points; bi++)
            {
                short[] square = null;
                for (int j = 0; j < Square; j++)
                    for (int i = 0; i < Square; i++)
                    {
                        int x = bi * Square + i, z = bj * Square + j;
                        short by = x < Ground.Points && z < Ground.Points ? raised(x, z) : (short)0;
                        if (by != 0) (square ??= new short[Square * Square])[j * Square + i] = by;
                    }
                if (square != null) all[bj * 1000 + bi] = square;
            }
        _ground = all;
    }

    public static void ReadGround(Stream from)
    {
        var all = new Dictionary<int, short[]>();
        var reader = new BinaryReader(from);
        if (reader.ReadInt32() != Magic || reader.ReadInt32() != Ground.Points) throw new InvalidDataException("This is not the ground of this moon.");
        for (int n = reader.ReadInt32(); n > 0; n--)
        {
            int key = reader.ReadInt32();
            var square = new short[Square * Square];
            for (int i = 0; i < square.Length; i++) square[i] = reader.ReadInt16();
            all[key] = square;
        }
        _ground = all;
    }

    public static void WriteGround(Stream to)
    {
        var writer = new BinaryWriter(to);
        writer.Write(Magic); writer.Write(Ground.Points); writer.Write(_ground.Count);
        var keys = new List<int>(_ground.Keys);
        keys.Sort();
        foreach (int key in keys) { writer.Write(key); foreach (short by in _ground[key]) writer.Write(by); }
        writer.Flush();
    }

    public static void Clear() { _ground = new Dictionary<int, short[]>(); Changes.Clear(); New.Clear(); NextId = 1; }

    static string Line(Pose p) => string.Join("\t", F(p.West), F(p.North), F(p.Above), F(p.TiltX), F(p.Turn), F(p.TiltZ), F(p.SizeX), F(p.SizeY), F(p.SizeZ));
    static Pose Read(string[] parts, int at) => new Pose { West = D(parts[at]), North = D(parts[at + 1]), Above = D(parts[at + 2]), TiltX = D(parts[at + 3]), Turn = D(parts[at + 4]), TiltZ = D(parts[at + 5]), SizeX = D(parts[at + 6]), SizeY = D(parts[at + 7]), SizeZ = D(parts[at + 8]) };
    static string Pack(string text) => (text ?? "").Replace("\\", "\\\\").Replace("\r", "").Replace("\n", "\\n").Replace("\t", " ");
    static string Unpack(string text)
    {
        var all = new StringBuilder();
        for (int i = 0; i < text.Length; i++) if (text[i] == '\\' && i + 1 < text.Length) all.Append(text[++i] == 'n' ? '\n' : text[i]); else all.Append(text[i]);
        return all.ToString();
    }

    public static void ReadThings(string text)
    {
        Changes.Clear(); New.Clear(); NextId = 1;
        foreach (string line in text.Replace("\r", "").Split('\n'))
        {
            if (line.Length == 0 || line[0] == '#') continue;
            var parts = line.Split('\t');
            if (parts[0] == "next") NextId = Math.Max(NextId, int.Parse(parts[1], CultureInfo.InvariantCulture));
            else if (parts[0] == "gone" || parts[0] == "moved")
            {
                var change = new Change { Kind = parts[1], West = D(parts[2]), North = D(parts[3]), Gone = parts[0] == "gone" };
                if (!change.Gone) change.Pose = Read(parts, 4);
                Changes[Key(change.Kind, change.West, change.North)] = change;
            }
            else if (parts[0] == "new")
            {
                var added = new Added { Id = int.Parse(parts[1], CultureInfo.InvariantCulture), Kind = parts[2], What = Unpack(parts[3]), Pose = Read(parts, 4), Text = Unpack(parts[13]) };
                New.Add(added);
                NextId = Math.Max(NextId, added.Id + 1);
            }
            else throw new InvalidDataException("Not understood: " + line);
        }
    }

    public static string WriteThings()
    {
        var lines = new List<string>();
        foreach (var c in Changes.Values) lines.Add(c.Gone ? $"gone\t{c.Kind}\t{F(c.West)}\t{F(c.North)}" : $"moved\t{c.Kind}\t{F(c.West)}\t{F(c.North)}\t{Line(c.Pose)}");
        lines.Sort(string.CompareOrdinal);
        var added = new List<Added>(New);
        added.Sort((a, b) => a.Id.CompareTo(b.Id));
        foreach (var a in added) lines.Add($"new\t{a.Id.ToString(CultureInfo.InvariantCulture)}\t{a.Kind}\t{Pack(a.What)}\t{Line(a.Pose)}\t{Pack(a.Text)}");
        return "# Made by the map editor. Heights are metres above the ground.\nnext\t" + NextId.ToString(CultureInfo.InvariantCulture) + "\n" + string.Join("\n", lines) + "\n";
    }

    public static bool IsChest(string kind) => kind == "chest" || kind == "gold" || kind == "safe";

    /// <summary>A chest that was added. Without a list of its own it holds what is usual there.</summary>
    public static Ruins.Chest Chest(Added added)
    {
        int id = FirstChest + added.Id;
        var items = Array.FindAll(Array.ConvertAll((added.What ?? "").Split(','), s => s.Trim()), s => s.Length > 0);
        return new Ruins.Chest { Id = id, Gold = added.Kind == "gold", Safe = added.Kind == "safe", Loot = items.Length > 0 ? items : added.Kind == "gold" ? Hidden.Gold(id) : Hidden.Fill(id, Hidden.Level(added.Pose.West)) };
    }

    public static Ruins.Log Note(Added added) => new Ruins.Log { Id = NotePrefix + added.Id, Sender = string.IsNullOrEmpty(added.What) ? "Somebody" : added.What, Text = added.Text };

    /// <summary>All notes that can be read, also those that were added.</summary>
    public static List<Ruins.Log> Notes()
    {
        var all = new List<Ruins.Log>();
        foreach (var site in Ruins.Sites) all.AddRange(site.Logs);
        foreach (var place in Later.All) foreach (var note in place.Notes) all.Add(note.Log);
        foreach (var added in New) if (added.Kind == "note") all.Add(Note(added));
        return all;
    }

    /// <summary>Whether something was put there by hand, so that no ore sticks out of it.</summary>
    public static bool Covers(double west, double north)
    {
        foreach (var a in New) if (Within(a.Pose, a.Kind == "building" ? 5 : a.Kind == "rock" ? 3 : a.Kind == "slab" ? Math.Max(a.Pose.SizeX, a.Pose.SizeZ) / 2 : 1.2)) return true;
        foreach (var c in Changes.Values) if (!c.Gone && Within(c.Pose, c.Kind == "rock" ? 3 : c.Kind == "chest" || c.Kind == "note" || c.Kind == "lamp" ? 1.2 : 5)) return true;
        return false;

        bool Within(Pose p, double reach) => (p.West - west) * (p.West - west) + (p.North - north) * (p.North - north) < reach * reach;
    }
}
