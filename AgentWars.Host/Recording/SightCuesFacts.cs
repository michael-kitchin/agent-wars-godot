using System.Collections.Immutable;
using AgentWars.Core.Recordings;

namespace AgentWars.Host.Recording;

/// <summary>The sight lines that one AI seat drew at the start of a turn.</summary>
/// <remarks>
/// <para>Purpose: The payload of a <c>sight_cues</c> event, kept whoever watches, so a replay of the port's own match can draw them.</para>
/// <para>When to use: Made by the turn cycle for each seat that has lines.</para>
/// <para>Expected outcome: The lines in the order they were worked out.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Beams">The seat's lines.</param>
public sealed record SightCuesFacts(ImmutableArray<SightBeam> Beams);
