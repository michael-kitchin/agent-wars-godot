using AgentWars.Core.Seats;

namespace AgentWars.Core.Statistics;

/// <summary>One side's numbers at one turn boundary.</summary>
/// <remarks>
/// <para>Purpose: Feeds the line charts. It holds the side's units, hexes, production, treasury, upkeep, losses and model cost, with no fog of war applied.</para>
/// <para>When to use: Recorded by <see cref="StatisticsRecorder"/> at the match start and after each turn resolves.</para>
/// <para>Expected outcome: An immutable value. Stances, trust, threat and postures are not here, because the relations history holds them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record SideStatistics
{
    /// <summary>The side.</summary>
    /// <remarks>
    /// <para>Purpose: Names the side the numbers belong to.</para>
    /// <para>When to use: Read by the charts.</para>
    /// <para>Expected outcome: A seat of the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required SeatId Seat { get; init; }

    /// <summary>The turn of the frame that the record describes.</summary>
    /// <remarks>
    /// <para>Purpose: Turn 1 at the match start, and turn N+1 after turn N resolves, as the reference's side statistics event is keyed.</para>
    /// <para>When to use: Read by the charts.</para>
    /// <para>Expected outcome: A turn number from 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int TurnNumber { get; init; }

    /// <summary>The units the side built or started with.</summary>
    /// <remarks>
    /// <para>Purpose: The "Built units" chart.</para>
    /// <para>When to use: Read by the charts.</para>
    /// <para>Expected outcome: A count of every type, mercenaries left out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required UnitTally BuiltUnits { get; init; }

    /// <summary>The mercenaries the side holds.</summary>
    /// <remarks>
    /// <para>Purpose: The "Mercenary units" chart.</para>
    /// <para>When to use: Read by the charts.</para>
    /// <para>Expected outcome: A count of every type, with no missiles.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required UnitTally MercenaryUnits { get; init; }

    /// <summary>The hexes the side controls.</summary>
    /// <remarks>
    /// <para>Purpose: The "Hexes held" chart.</para>
    /// <para>When to use: Read by the charts.</para>
    /// <para>Expected outcome: A count, 0 or more.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Hexes { get; init; }

    /// <summary>The production capacity of the side's hexes.</summary>
    /// <remarks>
    /// <para>Purpose: The "Production per turn" chart. It counts the urban cells of the controlled hexes, leaving out neutral-border hexes, as the top bar does.</para>
    /// <para>When to use: Read by the charts.</para>
    /// <para>Expected outcome: A count, 0 or more.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int ProductionPerTurn { get; init; }

    /// <summary>The production points that the side has stored and not spent.</summary>
    /// <remarks>
    /// <para>Purpose: The "Stored production points" chart.</para>
    /// <para>When to use: Read by the charts.</para>
    /// <para>Expected outcome: The sum over the controlled hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int StoredPoints { get; init; }

    /// <summary>The side's credits.</summary>
    /// <remarks>
    /// <para>Purpose: The "Credits" chart.</para>
    /// <para>When to use: Read by the charts.</para>
    /// <para>Expected outcome: The seat's credits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Treasury { get; init; }

    /// <summary>What the side's mercenaries cost each turn.</summary>
    /// <remarks>
    /// <para>Purpose: The "Upkeep per turn" chart.</para>
    /// <para>When to use: Read by the charts.</para>
    /// <para>Expected outcome: The upkeep that <see cref="Mercenaries.HireFees.Upkeep"/> gives.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int UpkeepPerTurn { get; init; }

    /// <summary>The units the side lost in the turn that just ended.</summary>
    /// <remarks>
    /// <para>Purpose: The "Units lost per turn" chart.</para>
    /// <para>When to use: Read by the charts.</para>
    /// <para>Expected outcome: Null when the earlier state is not known, as at the match start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? UnitsLost { get; init; }

    /// <summary>What the side's model has cost so far, in US dollars.</summary>
    /// <remarks>
    /// <para>Purpose: The "Model cost so far" chart.</para>
    /// <para>When to use: Read by the charts.</para>
    /// <para>Expected outcome: 0 for a side with no model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double CostUsd { get; init; }

    /// <summary>Whether the side was out of the match.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the charts end a side's line.</para>
    /// <para>When to use: Read by the charts.</para>
    /// <para>Expected outcome: True when the seat had a knockout.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool IsOut { get; init; }
}
