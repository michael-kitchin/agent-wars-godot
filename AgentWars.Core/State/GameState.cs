using System.Collections.Immutable;

namespace AgentWars.Core.State;

/// <summary>The whole stub game's state. A stand-in for the real rules' state.</summary>
/// <remarks>
/// <para>Purpose: Holds everything only the host may see: every unit on the line and the last roll.</para>
/// <para>When to use: Only the host reads it. Clients get a seat view instead.</para>
/// <para>Expected outcome: An immutable value, replaced whole on each resolution.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TurnNumber">The turn being planned, counted from 1.</param>
/// <param name="CellCount">The length of the line in cells.</param>
/// <param name="Units">Every unit, in a fixed order.</param>
/// <param name="LastRoll">The last turn's die roll, or null before the first resolution.</param>
public sealed record GameState(int TurnNumber, int CellCount, ImmutableArray<GameUnit> Units, int? LastRoll);
