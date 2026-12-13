using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Turns;

/// <summary>One move that a seat may watch.</summary>
/// <remarks>
/// <para>Purpose: Draws a unit gliding from its start to its end, appearing from the fog, or fading into it.</para>
/// <para>When to use: In <see cref="TurnPlayback.Moves"/>.</para>
/// <para>Expected outcome: An immutable value. A null end is an end this seat may not know. The path is sent only when both ends are known and every hex on it is seen.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The unit.</param>
/// <param name="Owner">Its owner at the time of the move.</param>
/// <param name="From">The start hex, or null when unknown.</param>
/// <param name="To">The end hex, or null when unknown.</param>
/// <param name="Path">The route of a ferry, or empty.</param>
public sealed record PlaybackMove(UnitId Unit, Owner Owner, HexCell? From, HexCell? To, ImmutableArray<HexCell> Path);
