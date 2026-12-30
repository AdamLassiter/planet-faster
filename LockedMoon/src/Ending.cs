using System;
using System.Collections.Generic;

namespace LockedMoon;

public enum Outcome { None, Turning, Breaker, Waking }

/// <summary>The three ways to make the moon turn, and what each needs. Only facts and maths.</summary>
public static class Ending
{
    public const string StillCell = "LockedMoonStillCell";
    public const double StillCellUnlock = 5e10;
    public const string Tree = "LockedMoonTreeSeed", Fish = "LockedMoonFishEggs", Frog = "LockedMoonFrogEggs", Butterfly = "LockedMoonButterflyLarvae";

    /// <summary>Living things of this moon: the game's, in another colour, and grown from its own.</summary>
    public struct Living { public string Id, Name, Model, Description; public string[] Recipe; }

    public static readonly Living[] LivingThings =
    {
        new Living { Id = Tree, Name = "Twilight Tree Seed", Model = "Tree1Seed", Description = "A tree that leans neither towards the light nor away from it.", Recipe = new[] { "Tree1Seed", "Mutagen3", OwnOre.Stillglass } },
        new Living { Id = Fish, Name = "Meltwater Fish Eggs", Model = "Fish1Eggs", Description = "Pale fish for water that was ice until yesterday.", Recipe = new[] { "Fish1Eggs", "Mutagen3", OwnOre.Stillglass } },
        new Living { Id = Frog, Name = "Beat Frog Eggs", Model = "Frog1Eggs", Description = "It calls once, waits, and calls twice.", Recipe = new[] { "Frog1Eggs", "Mutagen3", OwnOre.Stillglass } },
        new Living { Id = Butterfly, Name = "Dusk Butterfly Larva", Model = "Butterfly1Larvae", Description = "It flies only along the line between day and night.", Recipe = new[] { "Butterfly1Larvae", "Mutagen3", OwnOre.Stillglass } },
    };

    /// <summary>A container that waits for certain things. When it has them all it uses them up, for good.</summary>
    public struct Slot
    {
        public int Number;
        public string Title;
        public (string item, int count)[] Needs;
        public Outcome For;
        /// <summary>The terraformation index from which it accepts anything.</summary>
        public double From;
    }

    const int FirstSlot = 172001000;
    public const int Engines = 6, Hull = 10, WarmWest = 20, WarmEast = 21, Feeding = 22;

    public static int ContainerId(int number) => FirstSlot + number;
    public static string Flag(int number) => "LockedMoon_Slot_" + number;
    public const string Beaten = "LockedMoon_Beaten";
    public static string Flag(Outcome outcome) => "LockedMoon_Ending_" + outcome;
    public static string FallenFlag(int chunk) => "LockedMoon_Fallen_" + chunk;

    public static readonly Slot[] Slots = MakeSlots();

    static Slot[] MakeSlots()
    {
        var all = new List<Slot>();
        for (int i = 0; i < Engines; i++)
            all.Add(new Slot { Number = i, Title = $"Engine {i + 1}", For = Outcome.Turning, From = Stages.Eye, Needs = new[] { (StillCell, 1), (OwnOre.Stillglass, 3), ("Alloy", 4) } });
        all.Add(new Slot { Number = Hull, Title = "Strike ship", For = Outcome.Breaker, From = Stages.Eye, Needs = new[] { (StillCell, 2), ("Explosive", 6), ("RocketReactor", 2) } });
        all.Add(new Slot { Number = WarmWest, Title = "The burnt limb", For = Outcome.Waking, From = Stages.Eye, Needs = new[] { (StillCell, 3), ("ice", 6) } });
        all.Add(new Slot { Number = WarmEast, Title = "The frozen limb", For = Outcome.Waking, From = Stages.Eye, Needs = new[] { (StillCell, 3), ("Sulfur", 6) } });
        all.Add(new Slot { Number = Feeding, Title = "The sleeper", For = Outcome.Waking, From = Stages.Life, Needs = new[] { (Butterfly, 2), (Fish, 2), (Frog, 2), (Tree, 1) } });
        return all.ToArray();
    }

    public static Slot Find(int number) => Array.Find(Slots, s => s.Number == number);

    public static string NeedsText(Slot slot, Func<string, string> name)
    {
        var parts = new List<string>();
        foreach (var (item, count) in slot.Needs) parts.Add($"{count} x {name(item)}");
        return string.Join(", ", parts);
    }

    public static bool Complete(Slot slot, Func<string, int> inside)
    {
        foreach (var (item, count) in slot.Needs) if (inside(item) < count) return false;
        return true;
    }

    /// <summary>What still has to be done for an ending. Empty when it can begin.</summary>
    public static bool Ready(Outcome outcome, double index, Func<string, bool> has)
    {
        if (index < (outcome == Outcome.Waking ? Stages.Life : Stages.Loosened)) return false;
        foreach (var slot in Slots) if (slot.For == outcome && !has(Flag(slot.Number))) return false;
        return outcome != Outcome.Waking || has(Beaten);
    }

    /// <summary>Its beat: one, a wait, two, a wait. It answers when it has heard that twice.</summary>
    public class Beat
    {
        const double ShortMost = 0.9, LongLeast = 1.4, LongMost = 7;
        readonly List<double> _taps = new List<double>();

        public bool Tap(double time)
        {
            _taps.Add(time);
            if (_taps.Count > 6) _taps.RemoveAt(0);
            if (_taps.Count < 6) return false;
            for (int i = 1; i < 6; i++)
            {
                double gap = _taps[i] - _taps[i - 1];
                bool quick = i == 2 || i == 5; // the second of each pair
                if (quick ? gap > ShortMost : gap < LongLeast || gap > LongMost) return false;
            }
            _taps.Clear();
            return true;
        }
    }

    /// <summary>Shown over the first sunrise, one after the other.</summary>
    public static readonly (Outcome outcome, string[] lines)[] Closing =
    {
        (Outcome.Turning, new[] { "Six engines, eleven minutes, and a sound that nobody will describe the same way twice.", "The moon turns. It turns because you made it, and it will go on turning after everybody has forgotten how.", "Something let go, a long way down. You will never know what it was." }),
        (Outcome.Breaker, new[] { "It opened its eye for the last time to see what was coming.", "The moon turns. There is nothing left to stop it.", "One beat. A long pause. You wait for the other two." }),
        (Outcome.Waking, new[] { "It had held on for longer than there have been people, because nobody ever told it that it could let go.", "The moon turns. Nobody pushed.", "One beat. A pause. Two beats. Good morning." }),
    };

    public static readonly (Outcome outcome, string sender, string text)[] Texts =
    {
        (Outcome.Turning, "MessageSender_Sentinel", "All six engines report full thrust. For eleven minutes nothing happened. Then something under the East Chasm let go, all at once, and our instruments recorded a sound they were not built to record.\n\nThe moon is turning. The first sunrise in the east has been filed under 'expected'.\n\nThe geological irregularity has sunk beyond the range of any survey. It will not be back. If you ever learn what it was, please do not tell us.\n\nYour sentence has been reviewed. Well done."),
        (Outcome.Breaker, "MessageSender_Sentinel", "Impact confirmed. The irregularity opened, and has not closed.\n\nThe moon is turning, freely and without resistance. The transmission you may have been hearing, one beat and then two, has ended. Our analysts call this a clean signal.\n\nAs agreed, your sentence is shortened. The schedule is met and the figures are excellent.\n\nIt is very quiet there now. We are told one gets used to that."),
        (Outcome.Waking, "LockedMoon_Sender_Wren", "This is a recording, set to send itself if the sun ever rises on the hut.\n\nSo somebody stayed. Somebody warmed it, and fed it, and was patient.\n\nThey will write that you made the moon turn. You and I know better. You asked, and it said yes.\n\nIt will go on listening now. If you are ever down by the chasm in the evening, tap once, and wait.\n\nThank you. I hope you have moss."),
    };
}
