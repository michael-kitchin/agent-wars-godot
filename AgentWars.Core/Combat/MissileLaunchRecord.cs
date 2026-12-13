using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Combat;

/// <summary>What one missile launch did.</summary>
/// <remarks>
/// <para>Purpose: One row of the launch list: the missile, where it came from and went, who held the target, and the features before and after.</para>
/// <para>When to use: In the combat ledger, filled by <see cref="MissileStrikes"/>.</para>
/// <para>Expected outcome: An immutable value. Destroyed counts are never above the counts before.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record MissileLaunchRecord
{
    /// <summary>The missile.</summary>
    /// <remarks>
    /// <para>Purpose: Names the spent unit.</para>
    /// <para>When to use: Always set.</para>
    /// <para>Expected outcome: A missile ID.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required UnitId Unit { get; init; }

    /// <summary>The missile's owner.</summary>
    /// <remarks>
    /// <para>Purpose: Who launched.</para>
    /// <para>When to use: Always set.</para>
    /// <para>Expected outcome: An owner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Owner Owner { get; init; }

    /// <summary>The hex the missile left.</summary>
    /// <remarks>
    /// <para>Purpose: The origin of the launch.</para>
    /// <para>When to use: Always set.</para>
    /// <para>Expected outcome: A strategic hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell From { get; init; }

    /// <summary>The hex it hit.</summary>
    /// <remarks>
    /// <para>Purpose: The target of the launch.</para>
    /// <para>When to use: Always set.</para>
    /// <para>Expected outcome: A strategic hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell Target { get; init; }

    /// <summary>Who controlled the target, or null.</summary>
    /// <remarks>
    /// <para>Purpose: The controller when the missile landed.</para>
    /// <para>When to use: Always set.</para>
    /// <para>Expected outcome: An owner or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Owner? TargetController { get; init; }

    /// <summary>The urban cells that stood before the launch.</summary>
    /// <remarks>
    /// <para>Purpose: Counts of the roll targets.</para>
    /// <para>When to use: Always set.</para>
    /// <para>Expected outcome: Zero or more.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int UrbanBefore { get; init; }

    /// <summary>The urban cells destroyed.</summary>
    /// <remarks>
    /// <para>Purpose: Counts the hits on cities.</para>
    /// <para>When to use: Always set.</para>
    /// <para>Expected outcome: At most <see cref="UrbanBefore"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int UrbanDestroyed { get; init; }

    /// <summary>The airports that stood before the launch.</summary>
    /// <remarks>
    /// <para>Purpose: Counts of the roll targets.</para>
    /// <para>When to use: Always set.</para>
    /// <para>Expected outcome: Zero or more.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int AirportsBefore { get; init; }

    /// <summary>The airports destroyed.</summary>
    /// <remarks>
    /// <para>Purpose: Counts the hits on airports.</para>
    /// <para>When to use: Always set.</para>
    /// <para>Expected outcome: At most <see cref="AirportsBefore"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int AirportsDestroyed { get; init; }

    /// <summary>The seaports that stood before the launch.</summary>
    /// <remarks>
    /// <para>Purpose: Counts of the roll targets.</para>
    /// <para>When to use: Always set.</para>
    /// <para>Expected outcome: Zero or more.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int SeaportsBefore { get; init; }

    /// <summary>The seaports destroyed.</summary>
    /// <remarks>
    /// <para>Purpose: Counts the hits on seaports.</para>
    /// <para>When to use: Always set.</para>
    /// <para>Expected outcome: At most <see cref="SeaportsBefore"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int SeaportsDestroyed { get; init; }

    /// <summary>The fortified cells that stood before the launch.</summary>
    /// <remarks>
    /// <para>Purpose: A fortified cell is not counted as a city, airport or seaport.</para>
    /// <para>When to use: Always set.</para>
    /// <para>Expected outcome: Zero or more.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int FortificationsBefore { get; init; }

    /// <summary>The fortifications destroyed.</summary>
    /// <remarks>
    /// <para>Purpose: Counts the fortified cells that lost their fortification.</para>
    /// <para>When to use: Always set.</para>
    /// <para>Expected outcome: At most <see cref="FortificationsBefore"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int FortificationsDestroyed { get; init; }

    /// <summary>The air units lost with a destroyed airport.</summary>
    /// <remarks>
    /// <para>Purpose: The units of any owner that were at the target hex.</para>
    /// <para>When to use: Always set.</para>
    /// <para>Expected outcome: Empty when no airport was destroyed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<UnitId> DestroyedAirUnits { get; init; } = [];
}
