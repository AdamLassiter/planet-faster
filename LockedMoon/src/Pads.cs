using System;
using System.Collections.Generic;

namespace LockedMoon;

/// <summary>Level ground under what is too large for a slope. Only maths.</summary>
public static class Pads
{
    /// <summary>A rectangle around a middle in metres west and north. It is long in the direction of its turn: 0 is west, 90 is north.</summary>
    public struct Pad { public double West, North, Long, Wide, Turn, Up, Edge; }

    static readonly List<Pad> All = Make();

    static Pad P(double west, double north, double long_, double wide, double turn, double up, double edge) => new Pad { West = west, North = north, Long = long_, Wide = wide, Turn = turn, Up = up, Edge = edge };

    static List<Pad> Make()
    {
        var all = new List<Pad>
        {
            // The boss's house, the rover, the shuttle and the drill of Lowgate, and a container.
            P(-247.5, -358.5, 20, 12, 90, 173.3, 6), P(-224, -371, 18.5, 8.5, 100, 173.2, 9), P(-245, -291, 10.5, 7.5, 130, 173.3, 8), P(-333, -291, 11, 11, 20, 173.2, 9), P(-254, -284, 3.2, 2.6, 60, 173.8, 5),
            // The glassblower's room, and the two at the harbour.
            P(1172, -92, 5.5, 5.5, 0, 178.1, 7), P(-1031, -452, 5.5, 5.5, 4, 111.4, 6), P(-1029, -473, 5.5, 5.5, 4, 109.8, 6),
            // The Nursery, and the hut between the dishes.
            P(Wilds.NurseryWest, Wilds.NurseryNorth - 3, 28, 21, 90, Wilds.NurseryUp, 16), P(Wilds.ListenWest + 2, Wilds.ListenNorth + 1, 8, 7.5, 0, Wilds.ListenUp, 9),
            // A floor without a house, and a rover far from any road.
            P(-791, 448, 8, 8, 0, Wilds.FloorUp, 8), P(966, -887, 20, 10, 300, 105.6, 14),
        };
        foreach (var ship in Ships.All) all.Add(P(ship.West, ship.North, 37, 30, ship.Heading, ship.Ground, 13));
        return all;
    }

    /// <summary>The height there, once the ground has been made level.</summary>
    public static double Level(double x, double z, double height)
    {
        double west = z - Ground.CentreZ, north = x - Ground.CentreX;
        foreach (var p in All)
        {
            double w = west - p.West, n = north - p.North, far = p.Long + p.Wide + p.Edge;
            if (w > far || w < -far || n > far || n < -far) continue;
            double a = p.Turn * Math.PI / 180, along = Math.Abs(w * Math.Cos(a) + n * Math.Sin(a)) - p.Long, across = Math.Abs(-w * Math.Sin(a) + n * Math.Cos(a)) - p.Wide;
            double off = along > 0 && across > 0 ? Math.Sqrt(along * along + across * across) : Math.Max(along, across);
            height += (p.Up - height) * (1 - Ground.Smooth(off / p.Edge));
        }
        return height;
    }
}
