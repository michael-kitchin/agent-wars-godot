using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Combat;

/// <summary>What one ferry did.</summary>
/// <remarks>
/// <para>Purpose: One row of the ferry list: the air unit, its owner, the hexes it left and reached, and the chain of airports it flew over.</para>
/// <para>When to use: In the combat ledger, filled by <see cref="TurnMovement"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The air unit.</param>
/// <param name="Owner">Its owner.</param>
/// <param name="From">The hex it left.</param>
/// <param name="To">The hex it reached.</param>
/// <param name="Path">The route, from the origin to the destination.</param>
public sealed record FerryMove(UnitId Unit, Owner Owner, HexCell From, HexCell To, ImmutableArray<HexCell> Path);
