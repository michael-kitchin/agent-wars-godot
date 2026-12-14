using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Turns;

/// <summary>One missile launch that a seat may watch.</summary>
/// <remarks>
/// <para>Purpose: Draws the launch on its way to the target.</para>
/// <para>When to use: In <see cref="TurnPlayback.Launches"/>.</para>
/// <para>Expected outcome: An immutable value. The origin of another owner's launch is always null, because the origin of a foreign missile is never told.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Owner">The launching owner.</param>
/// <param name="From">The launch hex, or null when this seat may not know it.</param>
/// <param name="Target">The target hex.</param>
public sealed record PlaybackLaunch(Owner Owner, HexCell? From, HexCell Target);
