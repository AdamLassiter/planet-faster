using System;
using System.Collections.Generic;
using static LockedMoon.Later;

namespace LockedMoon;

/// <summary>The ships that somebody can walk into. The game made rooms for this hull; its nose stands open, and it lies so deep that the ground leads up to its door. Only facts and maths.</summary>
public static class Ships
{
    public class Ship
    {
        /// <summary>The same as the site beside it.</summary>
        public string Name;
        /// <summary>Its middle. The nose points towards the heading: 0 is west, 90 is north.</summary>
        public double West, North, Heading, Ground;
        /// <summary>Which of the game's two.</summary>
        public int Kind;
    }

    const double Size = 0.8, Dive = 2;
    /// <summary>Its deck in the model, from the middle of the foot, and the door.</summary>
    const double Deck = 5.92, Door = -16.8, Sill = 5.68;

    public static readonly Ship[] All = Find();

    static Ship[] Find()
    {
        var all = new List<Ship> { new Ship { Name = "Survey ship", West = -110, North = -1350, Heading = 90, Ground = 120, Kind = 2 } };
        foreach (var w in Wrecks.All) if (w.Rooms > 0) all.Add(new Ship { Name = w.Name, West = w.West, North = w.North, Heading = w.Heading, Ground = w.Level, Kind = w.Rooms });
        all.Add(new Ship { Name = "The Held Sea", West = -1133, North = -462, Heading = 70, Ground = 75, Kind = 1 });
        return all.ToArray();
    }

    /// <summary>The height of its foot, so that the door opens just above the ground.</summary>
    static double Foot(Ship s) => s.Ground + 0.08 - (Sill * Math.Cos(Dive * Math.PI / 180) + Door * Math.Sin(Dive * Math.PI / 180));

    /// <summary>A place inside: to its right as it is modelled, and from its middle towards the stern.</summary>
    static (double west, double north, double up) Aboard(Ship s, double x, double z, double over = 0)
    {
        double tilt = -Dive * Math.PI / 180, turn = (s.Heading + 180) * Math.PI / 180, y = Deck * Math.Cos(tilt) - z * Math.Sin(tilt), l = Deck * Math.Sin(tilt) + z * Math.Cos(tilt);
        return (s.West - x * Math.Sin(turn) + l * Math.Cos(turn), s.North + x * Math.Cos(turn) + l * Math.Sin(turn), Foot(s) + y + over);
    }

    /// <summary>Puts it there, with some of its lamps still on, and keeps its room free.</summary>
    static void Put(Place p, Ship s)
    {
        p.Put("Ship_B_Interior_" + s.Kind, s.West, s.North, Foot(s), s.Heading + 180, -Dive, Size);
        foreach (var (x, z) in s.Kind == 1 ? new[] { (4.0, -13.0), (6.5, -1.0), (-6.0, 5.0), (7.0, 13.0), (2.0, 21.5), (-4.8, 17.5) } : new[] { (4.0, -13.0), (6.5, -1.0), (-4.5, 5.0), (7.0, 12.0), (0.0, 21.5) })
        { var (w, n, u) = Aboard(s, x, z, 2.7); p.Shine(w, n, u, 1); }
        // Its engines. The game shows this hull only from afar, with empty bays that look like ways in.
        foreach (int side in new[] { -1, 1 })
            foreach (var (x, z, up, size) in new[] { (19.3, 4.5, 7.75, 2.0), (23.3, 4.5, 7.7, 2.0), (27.1, 4.5, 7.75, 1.7), (17.7, 27.0, 6.8, 1.85), (21.2, 27.0, 6.9, 1.55) })
            { var (w, n, u) = Aboard(s, side * x * Size, z * Size, up * Size - Deck); p.Put("P_Reactor_02", w, n, u, s.Heading + 180, -Dive, size * Size); }
        double a = s.Heading * Math.PI / 180, c = Math.Cos(a), d = Math.Sin(a);
        for (double l = -34; l <= 46; l += 8) for (double q = -26; q <= 26; q += 6.5) p.Room.Add((s.West + l * c - q * d, s.North + l * d + q * c, 5));
    }

    /// <summary>Where things can lie: the first cabin, the hold, and the furthest room.</summary>
    static (double x, double z)[] Rooms(int kind) => kind == 1 ? new[] { (-8.0, 4.5), (10.0, 15.0), (-4.8, 14.8) } : new[] { (-8.0, 5.5), (4.0, 14.0), (-5.0, 13.5) };

    internal static Place Inside(Ship s)
    {
        var p = new Place { Name = s.Name, West = s.West, North = s.North, Reach = 60 };
        Put(p, s);
        var spots = Rooms(s.Kind);
        Chest At((double x, double z) spot, Ruins.Chest box) { var (w, n, u) = Aboard(s, spot.x, spot.z, 0.02); box.West = w; box.North = n; return new Chest { Box = box, Up = u }; }
        void Say(double x, double z, Ruins.Log log) { var (w, n, u) = Aboard(s, x, z, 0.02); log.West = w; log.North = n; p.Notes.Add(new Note { Log = log, Up = u }); }
        if (s.Name == "Survey ship")
        {
            foreach (var (box, i) in Ruins.InSurveyShip()) p.Chests.Add(At(spots[i], box));
            Say(8, -13.4, Ruins.SecondOfSurvey);
            return p;
        }
        var wreck = Array.Find(Wrecks.All, w => w.Name == s.Name);
        p.Chests.Add(At(spots[1], Hidden.Blue(Hidden.InWreck + wreck.Number * 4, 0, 0, Hidden.Level(s.West))));
        // The golden ones lie in the room that is furthest from the door.
        int last = Hidden.InWreck + wreck.Number * 4 + 2;
        p.Chests.Add(At(spots[2], wreck.Number == 1 || wreck.Number == 4 ? Hidden.Golden(last, 0, 0) : Hidden.Blue(last, 0, 0, Hidden.Level(s.West) + 1)));
        if (Hidden.Second(wreck) is Ruins.Log left) Say(8, -13.4, left);
        return p;
    }

    /// <summary>The one that lay in the harbour's sea when it stopped.</summary>
    internal static void Drown(Place p)
    {
        var s = Array.Find(All, x => x.Name == p.Name);
        Put(p, s);
        var spots = Rooms(s.Kind);
        { var (w, n, u) = Aboard(s, spots[2].x, spots[2].z, 0.02); p.Gold(InRegions + 4, w, n, u); }
        { var (w, n, u) = Aboard(s, spots[0].x, spots[0].z, 0.02); p.Box(InRegions + 5, w, n, u, 3, "Rod-osmium"); }
        { var (w, n, u) = Aboard(s, 8, -13.4, 0.02); p.Say("Sea1", w, n, u); }
    }
}
