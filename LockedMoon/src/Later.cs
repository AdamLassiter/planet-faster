using System;
using System.Collections.Generic;

namespace LockedMoon;

/// <summary>Places that were added once people had already built on the moon. The older calculations never ask about them, so that no ore, rock or cave changes its place.
/// What stands in their way is left out at the very end instead. Only facts and maths; <see cref="LaterScene"/> builds them.</summary>
public static class Later
{
    public enum Skin { Sheet, Rust, Teal, White, Concrete, Steel, Glass, Bone, Ice, Sea, Stone, Flesh, Dark, Sinter, Pool, WarmPool, Glow }

    /// <summary>A surface in world coordinates. Square things have a face for each side; the others are smooth.</summary>
    public class Part
    {
        public string Name;
        public Shapes.Shape Shape;
        public Skin Skin;
        public bool Square, Thin;
        public double Tile = 4;
        /// <summary>When it is there, by the terraformation index. 0 for from the start, and for ever.</summary>
        public double From, Until;
        /// <summary>Nobody bumps into it. / People stand on it.</summary>
        public bool Bare, Floor;
    }

    /// <summary>The same shape at many places.</summary>
    public struct Copy { public int Shape; public double X, Y, Z, Turn, Tilt, Size, From, Until; public bool Breathes; }
    /// <summary>The look of one of the game's buildings.</summary>
    public struct Prop { public string Model; public double West, North, Up, Turn, Tilt, Size, From, Until; public bool Watches; }
    /// <summary>Steam over something hot.</summary>
    public struct Vapour { public double West, North, Up, Size, From; }
    public struct Lamp { public double West, North, Up; public int Crew; }
    public struct Note { public Ruins.Log Log; public double Up; }
    public struct Chest { public Ruins.Chest Box; public double Up; }
    public struct Board { public double West, North, Up, Turn; public string Text; }

    /// <summary>What the air is like there, as the game's own zones have it.</summary>
    public class Mood { public double R, G, B, Light, From, To; }

    public class Place
    {
        public string Name;
        public double West, North, Reach;
        /// <summary>Many small things all over the moon, which are no place of their own.</summary>
        public bool Unnamed;
        public Mood Mood;
        public readonly List<Part> Parts = new List<Part>();
        public readonly List<(Shapes.Shape shape, Skin skin, double tile)> Shapes = new List<(Shapes.Shape, Skin, double)>();
        public readonly List<Copy> Copies = new List<Copy>();
        public readonly List<Prop> Props = new List<Prop>();
        public readonly List<Lamp> Lamps = new List<Lamp>();
        public readonly List<Note> Notes = new List<Note>();
        public readonly List<Chest> Chests = new List<Chest>();
        public readonly List<Vapour> Steam = new List<Vapour>();
        public readonly List<Board> Boards = new List<Board>();
        /// <summary>Where neither ore nor rocks may be.</summary>
        public readonly List<(double west, double north, double reach)> Room = new List<(double, double, double)>();

        internal Part Add(string name, Shapes.Shape shape, Skin skin, double tile = 4, bool square = true, bool thin = false)
        {
            var part = new Part { Name = name, Shape = shape, Skin = skin, Tile = tile, Square = square, Thin = thin };
            if (shape.Triangles.Length > 0) Parts.Add(part);
            return part;
        }
        /// <summary>Something that isn't there at first.</summary>
        internal void Grow(string model, double west, double north, double up, double turn, double size, double from) => Props.Add(new Prop { Model = model, West = west, North = north, Up = up, Turn = turn, Size = size, From = from });
        internal void Say(string id, double west, double north, double up) => Notes.Add(new Note { Log = Ruins.L(id, west, north), Up = up });
        internal void Box(int id, double west, double north, double up, int level, params string[] more)
        {
            var loot = new List<string>(more);
            loot.AddRange(Hidden.Fill(id, level));
            Chests.Add(new Chest { Up = up, Box = new Ruins.Chest { Id = id, West = west, North = north, Loot = loot.GetRange(0, Math.Min(12, loot.Count)).ToArray() } });
        }
        internal void Gold(int id, double west, double north, double up) => Chests.Add(new Chest { Up = up, Box = new Ruins.Chest { Id = id, West = west, North = north, Gold = true, Loot = Hidden.Gold(id) } });
        internal void Put(string model, double west, double north, double up, double turn = 0, double tilt = 0, double size = 1) => Props.Add(new Prop { Model = model, West = west, North = north, Up = up, Turn = turn, Tilt = tilt, Size = size });
        /// <summary>A chair in front of something, turned to it.</summary>
        internal void Seat(string model, double west, double north, double up, double toWest, double toNorth) => Put(model, west, north, up, Math.Atan2(toWest - west, north - toNorth) * 180 / Math.PI);
        internal void Shine(double west, double north, double up, int crew) => Lamps.Add(new Lamp { West = west, North = north, Up = up, Crew = crew });
    }

    // Written into saves when a chest has been opened. Never change them.
    public const int InMine = 172000600, InTown = 172000640, InRegions = 172000680;

    static List<Place> _all;
    static readonly object Lock = new object();

    /// <summary>The first call takes a moment.</summary>
    public static List<Place> All { get { lock (Lock) return _all ??= Make(); } }

    static List<Place> Make()
    {
        var all = new List<Place> { Lowgate.Town(), Lowgate.Below(), Regions.Forest(), Regions.Sea(), Regions.Ribs(), Regions.Quiet() };
        foreach (var ship in Ships.All) if (!all.Exists(p => p.Name == ship.Name)) all.Add(Ships.Inside(ship));
        all.AddRange(Wilds.Make());
        return all;
    }

    internal static double Up(double west, double north) => Edits.Height(Ground.CentreX + north, Ground.CentreZ + west);

    /// <summary>The ground as these places need it.</summary>
    public static double Shape(double x, double z, double height) => Mine.Open(x, z, Pads.Level(x, z, Lowgate.Level(x, z, height)));

    /// <summary>Whether one of these places needs the room there.</summary>
    public static bool Takes(double x, double z, double room)
    {
        double west = z - Ground.CentreZ, north = x - Ground.CentreX;
        foreach (var place in All)
        {
            double far = place.Reach + room;
            if ((west - place.West) * (west - place.West) + (north - place.North) * (north - place.North) > far * far) continue;
            foreach (var (w, n, r) in place.Room) if ((west - w) * (west - w) + (north - n) * (north - n) < (r + room) * (r + room)) return true;
        }
        return false;
    }

    /// <summary>The place around somebody, or null.</summary>
    public static Place At(double west, double north)
    {
        foreach (var place in All) if (place.Name != null && !place.Unnamed && (west - place.West) * (west - place.West) + (north - place.North) * (north - place.North) < place.Reach * place.Reach) return place;
        return null;
    }

    /// <summary>Turns a shape, first around the axis to its right and then around the upright one, and moves it. Degrees, like in the engine.</summary>
    internal static Shapes.Shape Move(Shapes.Shape shape, double x, double y, double z, double turn, double pitch = 0, double size = 1)
    {
        double c = Math.Cos(turn * Math.PI / 180), s = Math.Sin(turn * Math.PI / 180), cp = Math.Cos(pitch * Math.PI / 180), sp = Math.Sin(pitch * Math.PI / 180);
        var points = new float[shape.Points.Length];
        for (int i = 0; i < points.Length; i += 3)
        {
            double a = shape.Points[i] * size, b = shape.Points[i + 1] * size, d = shape.Points[i + 2] * size, e = b * cp - d * sp, f = b * sp + d * cp;
            points[i] = (float)(x + a * c + f * s); points[i + 1] = (float)(y + e); points[i + 2] = (float)(z - a * s + f * c);
        }
        return new Shapes.Shape { Points = points, Triangles = shape.Triangles };
    }
}
