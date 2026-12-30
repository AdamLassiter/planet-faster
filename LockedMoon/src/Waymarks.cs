using System;
using System.Collections.Generic;

namespace LockedMoon;

/// <summary>What shows the way: lamps along the valleys, signs where they meet, beacons on the heights, and rocks. Only facts and maths.</summary>
public static class Waymarks
{
    public struct Lamp { public double West, North; public int Crew; public bool Lit; }
    /// <summary>A beacon stands on high ground near the place that it marks.</summary>
    public struct Beacon { public string Place; public double West, North; public int Crew; }
    public struct Board { public string Text; public double TowardsWest, TowardsNorth; }
    public struct Sign { public double West, North; public Board[] Boards; }
    public struct Rock { public double X, Y, Z, High, Turn, Tilt; public int Kind; public Look Look; public double Wide, Melts; }
    public enum Look { Warm, Cold, Glass }

    const double LampEvery = 46;

    static double X(double north) => Ground.CentreX + north;
    static double Z(double west) => Ground.CentreZ + west;

    /// <summary>Where nothing may be put: where people land, where they had built before there were valleys, on chasms and in lakes.</summary>
    static bool Free(double west, double north, double room, double landing = 72, bool drySeas = false)
    {
        double x = X(north), z = Z(west);
        if (west * west + north * north < (landing + room) * (landing + room)) return false;
        foreach (var place in Valleys.Places)
            if (place.name.EndsWith("outpost") && Apart(west, north, place.west, place.north) < 46 + room) return false;
        float y = Ground.Height(x, z);
        foreach (var water in Waters.All) if (!(drySeas && water.Sea) && Waters.Inside(water, x, z) && y < water.Full + 1.5) return false;
        return !Chasms.Near(x, z, Chasms.Over + 4 + room) && !Ruins.Taken(x, z) && !Hollows.Near(x, z, room + 1) && !Wrecks.Near(west, north, room);
    }

    static double Apart(double w, double n, double w2, double n2) => Math.Sqrt((w - w2) * (w - w2) + (n - n2) * (n - n2));

    public static readonly List<Lamp> Lamps = MakeLamps();

    static List<Lamp> MakeLamps()
    {
        var all = new List<Lamp>();
        foreach (var route in Valleys.Routes)
        {
            double length = route.Length;
            int side = 1;
            for (double m = LampEvery / 2; m < length; m += LampEvery, side = -side)
            {
                var (west, north) = route.At(m, out double dw, out double dn);
                // As far to the side as the valley is wide there.
                double out_ = route.Half + 6;
                while (out_ > 4 && Valleys.Away(X(north + dw * side * out_), Z(west - dn * side * out_)) > -6) out_ -= 1;
                west -= dn * side * out_; north += dw * side * out_;
                if (!Free(west, north, 1, drySeas: true) || Deposits.Slope(X(north), Z(west)) > 0.45 || all.Exists(l => Apart(west, north, l.West, l.North) < 20)) continue;
                all.Add(new Lamp { West = west, North = north, Crew = route.Lamps, Lit = Ground.Random((int)west, (int)north, 81) > 0.16 });
            }
        }
        return all;
    }

    public static readonly Beacon[] Beacons = MakeBeacons();

    static Beacon[] MakeBeacons()
    {
        var all = new List<Beacon>();
        foreach (var (name, crew) in new[] { ("Halfway House", 1), ("Day Station", 2), ("Night Station", 3), ("Keeper's hut", 3), ("Engine 1", 2), ("Engine 2", 2), ("Engine 3", 3), ("Engine 4", 3), ("Engine 5", 2), ("Engine 6", 2) })
        {
            var (west, north) = Valleys.Find(name);
            double best = double.MinValue, w = west, n = north;
            for (double away = 40; away <= 340; away += 10)
                for (int turn = 0; turn < 24; turn++)
                {
                    double a = west + away * Math.Cos(turn * Math.PI / 12), b = north + away * Math.Sin(turn * Math.PI / 12);
                    if (a * a + b * b > 1720.0 * 1720 || !Free(a, b, 3) || Valleys.Rise(X(b), Z(a)) < 35 || Deposits.Slope(X(b), Z(a)) > 0.4) continue;
                    double worth = Ruins.Height(a, b) - 0.25 * away - (away > 150 ? 1000 : 0); // further only if there is nothing nearer
                    if (worth > best) { best = worth; w = a; n = b; }
                }
            if (best == double.MinValue) continue;
            all.Add(new Beacon { Place = name, West = w, North = n, Crew = crew });
        }
        return all.ToArray();
    }

    const string ShadeRoad = "Shade Road to Engine 1";

    public static readonly Sign[] Signs =
    {
        At(-40, 50, (0, 0), "Halfway House", "Day Station", "Bridge"),
        At(38, -270, (10, -280), "Landing field", "Night Station", "Engine 5", "Engine 6"),
        At(350, 236, (380, 260), "Landing field", ShadeRoad),
        At(722, 372, (735, 395), "Engine 1", "West ridge", "Day Station"),
        At(-30, 588, (-45, 600), "Bridge", "Engine 2", "Landing field"),
        At(-775, -330, (-800, -310), "Keeper's hut", "Engine 4", "Halfway House"),
        At(-945, 575, (-970, 560), "Engine 3", "Night Station"),
        At(140, -505, (125, -520), "Engine 6", "Engine 5", "Halfway House"),
    };

    static Sign At(double west, double north, (double, double) from, params string[] to) => new Sign
    {
        West = west, North = north,
        Boards = Array.ConvertAll(to, name =>
        {
            var target = name == "Landing field" ? (0, 0) : name == "Bridge" ? (60, 800) : name == "West ridge" ? (940, -30) : name == ShadeRoad ? Valleys.Find("Engine 1") : Valleys.Find(name);
            var next = Valleys.Way(from, target, out double metres);
            return new Board { Text = $"{name}  {Math.Round(metres / 10) * 10:0} m", TowardsWest = next.west, TowardsNorth = next.north };
        }),
    };

    /// <summary>Boulders where cliffs end, and spires on the heights. None of them on ore, or in a valley's way.</summary>
    public static List<Rock> Rocks()
    {
        var all = new List<Rock>();
        var ores = Deposits.All();
        var random = new Random(8800);
        foreach (var f in Formations.All)
            foreach (var (west, north, high, wide, turn, lean) in Formations.Stones(f))
            {
                double x = X(north), z = Z(west), room = Math.Max(1, high * wide * 0.4);
                if (f.Hides && Apart(west, north, f.ChestWest, f.ChestNorth) < room + 2.2 || Valleys.Away(x, z) < -5 || Array.Exists(Beacons, b => Apart(west, north, b.West, b.North) < room + 4) || Lamps.Exists(l => Apart(west, north, l.West, l.North) < room + 3) || Hollows.Near(x, z, room) || ores.Exists(o => Math.Abs(o.X - x) < room + 1.5 && Math.Abs(o.Z - z) < room + 1.5)) continue;
                double low = double.MaxValue;
                for (int i = 0; i < 8; i++) low = Math.Min(low, Ground.Height(x + room * Math.Cos(i * Math.PI / 4), z + room * Math.Sin(i * Math.PI / 4)));
                all.Add(new Rock { X = x, Y = low - high * (0.06 + lean * 0.003), Z = z, High = high, Wide = wide, Turn = turn, Tilt = lean, Kind = random.Next(1000), Melts = f.Melts, Look = f.Kind == Formations.Kind.Ice ? Look.Cold : f.Kind == Formations.Kind.Glass ? Look.Glass : Look.Warm });
            }
        // Two tall ones where a valley begins.
        foreach (var route in Valleys.Routes)
        {
            var (west, north) = route.At(Math.Min(100, route.Length / 3), out double dw, out double dn);
            foreach (int side in new[] { -1, 1 }) Add(west - dn * side * (route.Half + 3), north + dw * side * (route.Half + 3), 11 + 6 * random.NextDouble(), 1);
        }
        for (int tries = 0, feet = 0, spires = 0; tries < 40000 && (feet < 300 || spires < 110); tries++)
        {
            double angle = random.NextDouble() * 2 * Math.PI, away = 1680 * Math.Sqrt(random.NextDouble()), west = away * Math.Cos(angle), north = away * Math.Sin(angle), size = random.NextDouble();
            double x = X(north), z = Z(west), edge = Valleys.Away(x, z);
            if (edge < -5) continue;
            double slope = Deposits.Slope(x, z);
            if (slope > 0.55) continue;
            if (spires < 110 && edge > 45 && Valleys.Rise(x, z) > 35 && slope < 0.35 && tries % 4 == 0) { if (Add(west, north, 7 + 15 * size * size, 1)) spires++; }
            else if (feet < 300)
            {
                double here = Ground.Height(x, z), up = 0;
                for (int i = 0; i < 8; i++) up = Math.Max(up, Ground.Height(x + 16 * Math.Cos(i * Math.PI / 4), z + 16 * Math.Sin(i * Math.PI / 4)) - here);
                if (up > 13 && Add(west, north, 1.5 + 5.5 * size * size, 3)) feet++;
            }
        }
        all.RemoveAll(r => Later.Takes(r.X, r.Z, r.High * r.Wide * 0.4));
        for (int i = 0; i < all.Count; i++) { var r = all[i]; r.Y += Edits.Lift(r.X, r.Z); all[i] = r; }
        foreach (var f in Formations.All)
            if (Array.IndexOf(Formations.Golden, f.Number) >= 0)
                foreach (var (west, north, high, wide, turn, lean) in Formations.Around(f))
                    all.Add(new Rock { X = X(north), Y = Ground.Height(X(north), Z(west)) - 0.6, Z = Z(west), High = high, Wide = wide, Turn = turn, Tilt = lean, Kind = f.Number + all.Count, Look = Look.Warm });
        return all;

        bool Add(double west, double north, double high, double tilt)
        {
            double x = X(north), z = Z(west), room = high * 0.6;
            if (!Free(west, north, room, 100)) return false;
            foreach (var ore in ores) if (Math.Abs(ore.X - x) < room + 2 && Math.Abs(ore.Z - z) < room + 2) return false;
            foreach (var rock in all) if (Math.Abs(rock.X - x) < room + rock.High * 0.4 && Math.Abs(rock.Z - z) < room + rock.High * 0.4) return false;
            foreach (var lamp in Lamps) if (Apart(west, north, lamp.West, lamp.North) < room + 3) return false;
            foreach (var beacon in Beacons) if (Apart(west, north, beacon.West, beacon.North) < room + 4) return false;
            foreach (var sign in Signs) if (Apart(west, north, sign.West, sign.North) < room + 8) return false;
            // It has to reach the ground on its lower side too.
            double low = double.MaxValue;
            for (int i = 0; i < 8; i++) low = Math.Min(low, Ground.Height(x + room * 0.7 * Math.Cos(i * Math.PI / 4), z + room * 0.7 * Math.Sin(i * Math.PI / 4)));
            all.Add(new Rock { X = x, Y = low - high * 0.06, Z = z, High = high, Turn = random.NextDouble() * 360, Tilt = (random.NextDouble() * 2 - 1) * 5 * tilt, Kind = random.Next(1000), Look = west < -250 && random.Next(3) > 0 ? Look.Cold : Look.Warm, Wide = 1 });
            return true;
        }
    }
}
