using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Combat;

/// <summary>One unit's change of hex during the movement stage, recorded for the playback.</summary>
/// <remarks>
/// <para>Purpose: Catches marches, ferries, units that went ashore and cargo that moved with its carrier, by comparing each unit's hex at the start and the end of the stage.</para>
/// <para>When to use: In the combat ledger, filled by <see cref="TurnMovement"/>.</para>
/// <para>Expected outcome: An immutable value. Only a ferry and its cargo have a path.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The unit.</param>
/// <param name="Owner">Its owner.</param>
/// <param name="From">Where it started.</param>
/// <param name="To">Where it ended.</param>
/// <param name="Path">The route of the ferry, or of the ferry that carried the unit, or empty.</param>
internal sealed record UnitMoveRecord(UnitId Unit, Owner Owner, HexCell From, HexCell To, ImmutableArray<HexCell> Path)
{
    /// <summary>The ship or air unit that the unit rode on, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Tells cargo that followed its carrier from a unit that moved by itself.</para>
    /// <para>When to use: By the playback builder, which sends it only to the owner and to observers of every side.</para>
    /// <para>Expected outcome: The carrier at the end of the stage. Null for a unit that went ashore by its move.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public UnitId? Carrier { get; init; }
}
