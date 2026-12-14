using System.Collections.Immutable;
using AgentWars.Core.Briefings;
using AgentWars.Core.Units;

namespace AgentWars.Core.Operations;

/// <summary>What the choice of a sea lift force needs.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>SeaLiftForceArgs</c>. The units that the force is picked from are the seat's own, taken from the match itself.</para>
/// <para>When to use: Built by the sea flow and the sea candidate list.</para>
/// <para>Expected outcome: A value that is never changed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record SeaLiftForceInput
{
    /// <summary>The commander's view</summary>
    /// <remarks>
    /// <para>Purpose: Holds the map, the match and the seat.</para>
    /// <para>When to use: Read when the force is built.</para>
    /// <para>Expected outcome: The view of the consultation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required CommanderView View { get; init; }

    /// <summary>The terrain of the lift</summary>
    /// <remarks>
    /// <para>Purpose: Answers where units board and how long a ship sails.</para>
    /// <para>When to use: Read when the force is built.</para>
    /// <para>Expected outcome: The terrain of the same view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required LiftTerrain Terrain { get; init; }

    /// <summary>The operations that run now</summary>
    /// <remarks>
    /// <para>Purpose: Their units and ships are not free.</para>
    /// <para>When to use: Read when the force is built.</para>
    /// <para>Expected outcome: The seat's stored operations.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<Operation> Active { get; init; }

    /// <summary>The units that a lift must leave alone</summary>
    /// <remarks>
    /// <para>Purpose: Home defenders and units in contact stay where they are.</para>
    /// <para>When to use: Read when the force is built.</para>
    /// <para>Expected outcome: Ids of the seat's units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlySet<UnitId> ProtectedUnitIds { get; init; }

    /// <summary>The share of ground units the lift may use</summary>
    /// <remarks>
    /// <para>Purpose: Caps the force.</para>
    /// <para>When to use: Read when the force is built.</para>
    /// <para>Expected outcome: The share of the posture.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required SeaLiftGroundShare GroundShare { get; init; }

    /// <summary>The ground units a caller allows, if it limits them</summary>
    /// <remarks>
    /// <para>Purpose: A campaign lift picks only the units that cannot walk to the campaign.</para>
    /// <para>When to use: Read when the force is built.</para>
    /// <para>Expected outcome: Null when every free ground unit may sail.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlySet<UnitId>? EligibleUnitIds { get; init; }
}
