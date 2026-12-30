using System;

namespace LockedMoon;

/// <summary>Coolers and burners: buildings that protect players from heat or cold and use up ore from the other side of the moon. Only facts and maths.</summary>
public static class Supplies
{
    public struct Building
    {
        /// <summary>Written into saves. Never change it.</summary>
        public string Id;
        public string Name, Description;
        public Danger Against;
        public int Level;
        /// <summary>The game's id of what it uses up, and the name on its screen.</summary>
        public string Fuel, FuelName;
        public float Reach, Unlock;
        /// <summary>How many pieces fit into its container.</summary>
        public int Slots;
        /// <summary>The game's heater that it looks like, in other colours.</summary>
        public string LooksLike;
        public string[] Recipe;
    }

    /// <summary>Seconds that one piece lasts, and that the last warmth or cold lingers once the pieces are gone.</summary>
    public const double PieceSeconds = 60, FadeSeconds = 30;

    public static readonly Building[] All =
    {
        Make(Danger.Heat, 1, 14, 0, "Aluminium", "Iron", "Aluminium", "ice", "Silicon"),
        Make(Danger.Cold, 1, 20, 0, "Iron", "Titanium", "Iron", "Sulfur", "Magnesium"),
        Make(Danger.Heat, 2, 30, (float)Stages.FirstStir, OwnOre.Stillglass, "Alloy", OwnOre.Stillglass, "ice", "Aluminium", "ice"),
        Make(Danger.Cold, 2, 45, (float)Stages.FirstStir, OwnOre.Stillglass, "Alloy", OwnOre.Stillglass, "Sulfur", "Titanium", "Sulfur"),
        Make(Danger.Heat, 3, 44, (float)Stages.Thaw, OwnOre.Stillglass, OwnOre.Stillglass, "Alloy", "Osmium", "ice", "ice", "Alloy"),
        Make(Danger.Cold, 3, 64, (float)Stages.Thaw, OwnOre.Stillglass, OwnOre.Stillglass, "Alloy", "Iridium", "Sulfur", "Sulfur", "Alloy"),
    };

    static Building Make(Danger against, int level, float reach, float unlock, params string[] recipe)
    {
        bool heat = against == Danger.Heat;
        string fuel = heat ? "ice" : "sulfur";
        return new Building
        {
            Id = $"LockedMoon{(heat ? "Cooler" : "Burner")}{level}", Name = $"{(heat ? "Ice Cooler" : "Sulfur Burner")} T{level}",
            Description = $"Keeps players within {reach:0} m safe from the {(heat ? "heat" : "cold")} of the Locked Moon. Needs no power, but uses up one {fuel} every minute.",
            Against = against, Level = level, Fuel = heat ? "ice" : "Sulfur", FuelName = heat ? "Ice" : "Sulfur", Reach = reach, Unlock = unlock, Slots = level == 1 ? 12 : level == 2 ? 20 : 30, LooksLike = "Heater" + (level + 1), Recipe = recipe,
        };
    }

    /// <summary>What a building still has besides the pieces inside it.</summary>
    public class Store
    {
        double _piece, _fade;

        /// <summary>Lets time pass. Returns whether it takes a piece from the container now.</summary>
        public bool Pass(double seconds, int pieces)
        {
            _piece -= seconds;
            if (_piece > 0) return false;
            if (pieces > 0) { _piece = PieceSeconds; _fade = FadeSeconds; return true; }
            _fade = Math.Max(0, _fade + _piece); // what is left of the time after the last piece
            _piece = 0;
            return false;
        }

        public string Text(string fuelName, int pieces)
        {
            double seconds = _piece + pieces * PieceSeconds;
            return seconds > 0 ? $"{fuelName} {Math.Ceiling(seconds / 60):0} min" : _fade > 0 ? $"{fuelName} {Fading}" : $"{fuelName} empty";
        }

        /// <summary>Continues from the text on the screen, which is in the save.</summary>
        public static Store From(string text, int pieces)
        {
            var store = new Store { _fade = Strength(text) > 0 ? FadeSeconds : 0 };
            var words = (text ?? "").Split(' ');
            if (words.Length >= 2 && words[words.Length - 1] == "min" && int.TryParse(words[words.Length - 2], out int minutes))
                store._piece = Math.Max(0, Math.Min(PieceSeconds, minutes * 60.0 - pieces * PieceSeconds));
            return store;
        }
    }

    const string Fading = "fading";

    /// <summary>What part of its reach a building has, from the text on its screen. Every player can see that text.</summary>
    public static float Strength(string text) => string.IsNullOrEmpty(text) ? 0 : text.EndsWith(" min") ? 1 : text.EndsWith(Fading) ? 0.6f : 0;
}
