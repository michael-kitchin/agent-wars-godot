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

    /// <summary>A unit whose experience keeps the weather off, when it is infantry or armor.</summary>
    Veteran = 2,

    /// <summary>The most experienced units.</summary>
    OldGuard = 3,
}
