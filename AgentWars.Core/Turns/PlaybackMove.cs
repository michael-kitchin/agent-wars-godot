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
/// <param name="Path">The route of a ferry or of its cargo, or empty.</param>
public sealed record PlaybackMove(UnitId Unit, Owner Owner, HexCell? From, HexCell? To, ImmutableArray<HexCell> Path)
{
    /// <summary>The ship or air unit that the unit rode on, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Cargo has no coin of its own while it travels, and a unit that boarded or went ashore this turn cannot be told from the views before and after it.</para>
    /// <para>When to use: By the timeline, to draw only units that travel by themselves.</para>
    /// <para>Expected outcome: The carrier, for the seat's own units and for an observer of every side. Null for a unit that moved by itself, and always null for another side's unit, because no view tells a seat who is aboard.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public UnitId? Carrier { get; init; }
}
