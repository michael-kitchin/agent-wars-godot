using System.Collections.Immutable;
using AgentWars.Core.Briefings;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Geometry;
using AgentWars.Core.Units;

namespace AgentWars.Core.Operations;

/// <summary>What the list of sea operation candidates needs.</summary>
/// <remarks>
/// <para>Purpose: Ports the argument object of <c>listSeaOperationCandidates</c>.</para>
/// <para>When to use: Built for each consultation that lists operations.</para>
/// <para>Expected outcome: A value that is never changed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record SeaCandidateInput
{
    /// <summary>The commander's view</summary>
    /// <remarks>
    /// <para>Purpose: Holds the map, the match and the seat.</para>
    /// <para>When to use: Read when the list is built.</para>
    /// <para>Expected outcome: The view of the consultation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required CommanderView View { get; init; }

    /// <summary>The terrain of the lift</summary>
    /// <remarks>
    /// <para>Purpose: Answers where units board and how long a ship sails.</para>
    /// <para>When to use: Read when the list is built.</para>
    /// <para>Expected outcome: The terrain of the same view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required LiftTerrain Terrain { get; init; }

    /// <summary>The operations that run now</summary>
    /// <remarks>
    /// <para>Purpose: Their units and ships are not free.</para>
    /// <para>When to use: Read when the list is built.</para>
    /// <para>Expected outcome: The seat's stored operations.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<Operation> Active { get; init; }

    /// <summary>The units that a lift must leave alone</summary>
    /// <remarks>
    /// <para>Purpose: Home defenders and units in contact stay where they are.</para>
    /// <para>When to use: Read when the list is built.</para>
    /// <para>Expected outcome: Ids of the seat's units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlySet<UnitId> ProtectedUnitIds { get; init; }

    /// <summary>Whether the seat has a campaign plan</summary>
    /// <remarks>
    /// <para>Purpose: Sets the share of ground units that lifts may use.</para>
    /// <para>When to use: Read when the force is built.</para>
    /// <para>Expected outcome: True when a campaign plan exists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HasCampaignPlan { get; init; }

    /// <summary>The only city to list, if the caller names one</summary>
    /// <remarks>
    /// <para>Purpose: A reply that names a city asks for that city alone.</para>
    /// <para>When to use: Read when the cities are chosen.</para>
    /// <para>Expected outcome: Null for the whole menu.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HexCell? OnlyObjective { get; init; }

    /// <summary>The seat's posture settings, if any</summary>
    /// <remarks>
    /// <para>Purpose: Gives the lift share of the posture.</para>
    /// <para>When to use: Read when the force is built.</para>
    /// <para>Expected outcome: Null when the seat has no posture.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public PostureSettings? Settings { get; init; }

    /// <summary>Whether raids leave room for a campaign lift</summary>
    /// <remarks>
    /// <para>Purpose: Limits a raid while campaign units are stranded.</para>
    /// <para>When to use: Read when the force is built.</para>
    /// <para>Expected outcome: False for a campaign lift.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ReserveForCampaignLift { get; init; }
}
