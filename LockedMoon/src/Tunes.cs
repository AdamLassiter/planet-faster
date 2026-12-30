namespace LockedMoon;

/// <summary>Which of the game's own music plays at which stages. Only facts. All of it comes with the base game.</summary>
public static class Tunes
{
    public static readonly (string track, double from, double to)[] All =
    {
        ("Nothing But Sand", 0, Stages.Thaw), ("Ruins of a Moon Station", 0, Stages.Rain), ("Serenity", 0, Stages.Rain), ("Delving Deep", 0, Stages.Eye), ("Precursor Remnants", Stages.FirstStir, Stages.Loosened),
        ("Unfolding Expanse", Stages.Thaw, Stages.Eye), ("Base Building", Stages.Thaw, Stages.Loosened), ("Open Space", Stages.Rain, Stages.Breathable), ("Selenea Theme", Stages.Rain, Stages.Loosened),
        ("Echoes of the Wardens", Stages.Eye, Stages.Life), ("The Wardens", Stages.Eye, Stages.Life), ("Shipwreck", Stages.Eye, Stages.Breathable), ("A Primordial World", Stages.Loosened, double.MaxValue),
        ("Steady Progress", Stages.Breathable, double.MaxValue), ("New Growth", Stages.Breathable, double.MaxValue), ("The Majestic Coast", Stages.Life, double.MaxValue), ("Fields of Metal", Stages.Life, double.MaxValue),
    };
}
