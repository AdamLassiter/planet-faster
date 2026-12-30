namespace LockedMoon;

/// <summary>An outfit from the survey ship. It only changes how a player looks.</summary>
public static class Outfit
{
    /// <summary>Written into saves. Never change it.</summary>
    public const string Id = "LockedMoonOutfit1";
    /// <summary>Its number among the game's outfits, which are 0 to 26. Far above them, so that new ones don't collide.</summary>
    public const int Number = 100;
    public const string Name = "Outfit - Terminator Line", Description = "Survey crew issue. One half is meant for the sun, the other for the dark. It protects from neither.";
}
