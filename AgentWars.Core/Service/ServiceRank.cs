namespace AgentWars.Core.Service;

/// <summary>A unit's rank, earned by fights under fire.</summary>
/// <remarks>
/// <para>Purpose: Names the four steps of a unit's experience.</para>
/// <para>When to use: From <see cref="ServiceRanks.Of"/>. A missile has no rank.</para>
/// <para>Expected outcome: A higher value is a higher rank.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum Rank
{
    /// <summary>A new unit.</summary>
    Green = 0,

    /// <summary>A unit that has been under fire a few times.</summary>
    Seasoned = 1,

    /// <summary>A unit whose experience keeps the weather off.</summary>
    Veteran = 2,

    /// <summary>The most experienced units.</summary>
    OldGuard = 3,
}

/// <summary>The rank thresholds and words.</summary>
/// <remarks>
/// <para>Purpose: The only copy of the numbers that a rank is earned at and the words it is shown by.</para>
/// <para>When to use: Wherever a rank is decided or named.</para>
/// <para>Expected outcome: The same rank for the same count everywhere.</para>
/// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for a value that is no rank.</para>
/// </remarks>
public static class ServiceRanks
{
    /// <summary>The fights under fire that make a unit Seasoned.</summary>
    public const int SeasonedAt = 2;

    /// <summary>The fights under fire that make a unit Veteran.</summary>
    public const int VeteranAt = 5;

    /// <summary>The fights under fire that make a unit Old Guard.</summary>
    public const int OldGuardAt = 10;

    /// <summary>Gives the rank of a count of fights under fire.</summary>
    /// <param name="fightsUnderFire">The count.</param>
    /// <returns>The rank.</returns>
    public static Rank Of(int fightsUnderFire) => fightsUnderFire switch
    {
        >= OldGuardAt => Rank.OldGuard,
        >= VeteranAt => Rank.Veteran,
        >= SeasonedAt => Rank.Seasoned,
        _ => Rank.Green,
    };

    /// <summary>Gives the word a rank is shown by.</summary>
    /// <param name="rank">The rank.</param>
    /// <returns>The word.</returns>
    public static string Word(Rank rank) => rank switch
    {
        Rank.Green => "Green",
        Rank.Seasoned => "Seasoned",
        Rank.Veteran => "Veteran",
        Rank.OldGuard => "Old Guard",
        _ => throw new ArgumentOutOfRangeException(nameof(rank), rank, "Not a rank."),
    };
}
