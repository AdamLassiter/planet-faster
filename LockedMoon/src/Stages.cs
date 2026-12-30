using System;

namespace LockedMoon;

/// <summary>The moon's terraformation stages. Only facts and maths.</summary>
public static class Stages
{
    public const double FirstStir = 2e6, Thaw = 1.5e8, Rain = 2e9, Eye = 3.5e10, Loosened = 5e11, Breathable = 7.5e11, Life = 2.5e12, Complete = 7e12;

    public struct Stage
    {
        public string Id, Name;
        public double Start;
        /// <summary>The game's stage whose picture it uses.</summary>
        public string Picture;
        /// <summary>Metres from the middle to the edges of the strip without danger.</summary>
        public double Safe;
        /// <summary>What Sentinel Corp writes when it begins, or null.</summary>
        public string Message;
    }

    public static readonly Stage[] All =
    {
        new Stage { Id = "LockedMoonHeld", Name = "Held", Start = 0, Picture = "Barren", Safe = Climate.Strip, Message =
            "Welcome to your new assignment.\n\nOur survey lists this moon as tidally locked: one side always faces the sun, the other never does. Please disregard the measurements that suggest it should be turning. Our instruments have been recalibrated twice.\n\nAn earlier contractor, the Meridian Project, worked here and left without filing a final report. Anything they left behind may be used. We are told some of their lamps are still lit.\n\nStay in the twilight until you are properly equipped." },
        new Stage { Id = "LockedMoonStir", Name = "First Stir", Start = FirstStir, Picture = "SeismicActivity", Safe = Climate.Strip, Message =
            "We have recorded a tremor near your position. Part of a ridge in the northern twilight is no longer where our map shows it.\n\nWe have filed this as a geological irregularity. The chasm it left contains a glass our laboratory cannot identify. Samples keep the temperature at which they formed, whatever we do to them. You are welcome to use it." },
        new Stage { Id = "LockedMoonThaw", Name = "Thaw", Start = Thaw, Picture = "IceMelting", Safe = 480, Message =
            "The temperature difference between the two sides is falling, and the zone you can work in is growing.\n\nA second geological irregularity has withdrawn, this time on the hot side. Some of the ground above it did not fall. It rose. Please do not include this in your public reports." },
        new Stage { Id = "LockedMoonRain", Name = "Rain", Start = Rain, Picture = "Rain", Safe = 700 },
        new Stage { Id = "LockedMoonEye", Name = "The Eye", Start = Eye, Picture = "Dead", Safe = 900, Message =
            "The largest of the geological irregularities has left the cold side.\n\nOur orbital camera shows something at the bottom of the chasm. In one picture out of forty it looks different. The analyst who noticed this has been given leave.\n\nWe are sure there is an explanation. Please continue." },
        new Stage { Id = "LockedMoonLoosened", Name = "Loosened", Start = Loosened, Picture = "SeismicShocks", Safe = 1180, Message =
            "Our models agree that very little is keeping this moon as it is.\n\nThe Meridian Project paid for a ring of engines, and for a ship that does not appear in its accounts. We would not object to either being finished. Your sentence could be looked at again.\n\nPlease disregard any notes you find in the hut. Their author was not well." },
        new Stage { Id = "LockedMoonBreathable", Name = "Breathable", Start = Breathable, Picture = "Breathable", Safe = 1180 },
        new Stage { Id = "LockedMoonLife", Name = "Life", Start = Life, Picture = "Life", Safe = 1180 },
        new Stage { Id = "LockedMoonComplete", Name = "Complete", Start = Complete, Picture = "Complete", Safe = 1180, Message =
            "Congratulations. You have terraformed a moon that, according to our own survey, should not have been possible to terraform.\n\nThe file on geological irregularities has been closed. If anything on this moon looks at you, you are advised not to mention it.\n\nThis has been noted in your case file." },
    };

    public static Stage At(double index)
    {
        var now = All[0];
        foreach (var stage in All) if (index >= stage.Start) now = stage;
        return now;
    }

    /// <summary>Whether players see it happen. After loading a save, or joining a game, it has happened before.</summary>
    public static bool Watched(double before, double start) => before >= start * 0.5;

    public static string MessageId(Stage stage) => "Message_" + stage.Id;
}
