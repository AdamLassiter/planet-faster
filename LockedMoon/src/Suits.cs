namespace LockedMoon;

/// <summary>What the heat and cold suits are. Only facts, like <see cref="Deposits"/>.</summary>
public static class Suits
{
    /// <summary>The game allows one piece of gear of each kind. Its own kinds are 0 to 21.</summary>
    public const int HeatKind = 101, ColdKind = 102;

    public struct Suit
    {
        /// <summary>Written into saves. Never change it.</summary>
        public string Id;
        public string Name, Description;
        public Danger Against;
        public int Level;
        /// <summary>How much slower the gauge fills, in percent.</summary>
        public int Protection;
        /// <summary>The moon's terraformation index that unlocks it.</summary>
        public float Unlock;
        /// <summary>The game's own item ids. The first level needs only what lies in the twilight; the others need ore from the opposite side.</summary>
        public string[] Recipe;
    }

    static readonly int[] Protection = { 60, 85, 95 };
    static readonly float[] Unlock = { 0, 175000, 5000000 }; // the second when a new game gets the craft station it needs

    public static readonly Suit[] All =
    {
        Make(Danger.Heat, 1, "ice", "Aluminium", "ice", "Silicon", "Magnesium"),
        Make(Danger.Heat, 2, "Osmium", "LockedMoonHeatSuit1", "Osmium", "ice", "Aluminium", "ice"),
        Make(Danger.Heat, 3, OwnOre.Stillglass, "LockedMoonHeatSuit2", OwnOre.Stillglass, "Alloy", "Osmium", "Osmium"),
        Make(Danger.Cold, 1, "Cobalt", "Titanium", "Cobalt", "Silicon", "Magnesium"),
        Make(Danger.Cold, 2, "Sulfur", "LockedMoonColdSuit1", "Sulfur", "Iridium", "Titanium", "Iridium"),
        Make(Danger.Cold, 3, OwnOre.Stillglass, "LockedMoonColdSuit2", OwnOre.Stillglass, "Alloy", "Uranim", "Iridium"),
    };

    static Suit Make(Danger against, int level, params string[] recipe)
    {
        bool heat = against == Danger.Heat;
        return new Suit
        {
            Id = $"LockedMoon{(heat ? "Heat" : "Cold")}Suit{level}", // the game reads the level from the last digit
            Name = $"{(heat ? "Heat" : "Cold")} Suit T{level}",
            Description = heat ? $"Direct sunlight on the hot side of the Locked Moon burns you {Protection[level - 1]}% more slowly."
                : $"You freeze {Protection[level - 1]}% more slowly on the cold side of the Locked Moon.",
            Against = against, Level = level, Protection = Protection[level - 1], Unlock = Unlock[level - 1], Recipe = recipe,
        };
    }

    /// <summary>Seconds until the gauge is full with a suit of this protection.</summary>
    public static double SecondsToLast(double west, int protection) => Climate.SecondsToLast(west) / (1 - System.Math.Min(99, protection) / 100.0);
}
