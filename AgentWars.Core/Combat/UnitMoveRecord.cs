using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Combat;

/// <summary>One unit's change of hex during the movement stage, recorded for the playback.</summary>
/// <remarks>
/// <para>Purpose: Catches marches, ferries and cargo that moved with its carrier, by comparing each unit's hex at the start and the end of the stage.</para>
/// <para>When to use: In the combat ledger, filled by <see cref="TurnMovement"/>.</para>
/// <para>Expected outcome: An immutable value. Only a ferry has a path.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The unit.</param>
/// <param name="Owner">Its owner.</param>
/// <param name="From">Where it started.</param>
/// <param name="To">Where it ended.</param>
/// <param name="Path">The ferry's route, or empty.</param>
internal sealed record UnitMoveRecord(UnitId Unit, Owner Owner, HexCell From, HexCell To, ImmutableArray<HexCell> Path);
