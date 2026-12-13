using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Turns;

/// <summary>One line of ranged fire that a seat may watch.</summary>
/// <remarks>
/// <para>Purpose: Draws a shot from the hex that fired to the hex that was hit.</para>
/// <para>When to use: In <see cref="TurnPlayback.Shots"/>.</para>
/// <para>Expected outcome: An immutable value. All shots from hexes this seat did not see before the turn, at one target, are one row with no origin and no owner, so their number is not told.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Owner">The firing owner, or null when hidden.</param>
/// <param name="From">The firing hex, or null when hidden.</param>
/// <param name="To">The hex that was hit. For return fire, the attacker's hex.</param>
/// <param name="FromAir">Whether only air units fired. Such a line is dashed.</param>
public sealed record PlaybackShot(Owner? Owner, HexCell? From, HexCell To, bool FromAir);
