using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Orders;

/// <summary>What the player did, for the planner.</summary>
/// <remarks>
/// <para>Purpose: Bundles the selection, the aim and the clicked hex, so the planner's method takes few parameters.</para>
/// <para>When to use: Built by the order input for each double-click, or for a hover preview.</para>
/// <para>Expected outcome: An immutable request.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record PlanRequest
{
    /// <summary>The selected units.</summary>
    /// <remarks>
    /// <para>Purpose: The units that get the order.</para>
    /// <para>When to use: Always set.</para>
    /// <para>Expected outcome: The viewer's own units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<UnitId> Selection { get; init; }

    /// <summary>The hex that was double-clicked.</summary>
    /// <remarks>
    /// <para>Purpose: The destination or the target.</para>
    /// <para>When to use: Always set.</para>
    /// <para>Expected outcome: A hex of the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell Target { get; init; }

    /// <summary>The aim that is on.</summary>
    /// <remarks>
    /// <para>Purpose: Chooses between a march or ferry and the aimed orders.</para>
    /// <para>When to use: Set from the aim buttons.</para>
    /// <para>Expected outcome: <see cref="AimMode.None"/> by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public AimMode Mode { get; init; } = AimMode.None;

    /// <summary>The target type of an air strike.</summary>
    /// <remarks>
    /// <para>Purpose: Enemy units, production, airports or seaports.</para>
    /// <para>When to use: Read in the strike aim.</para>
    /// <para>Expected outcome: Units by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public StrikeTarget StrikeTarget { get; init; } = StrikeTarget.Units;

    /// <summary>Whether the pointer was over a drawn coin.</summary>
    /// <remarks>
    /// <para>Purpose: A double-click on a coin keeps the selection when nothing can be planned, and one on empty ground clears it.</para>
    /// <para>When to use: Set from the pointer hit.</para>
    /// <para>Expected outcome: False by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool OnPiece { get; init; }
}
