using System.Collections.Immutable;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Host.Recording;

/// <summary>The facts of a resolved strategic turn.</summary>
/// <remarks>
/// <para>Purpose: The payload of <c>strategic_resolution</c>: the full playback with its dice, every report and the missiles that were spent.</para>
/// <para>When to use: Written with the turn.</para>
/// <para>Expected outcome: Facts of every side, so the row is only for an observer of all sides.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Playback">The full playback.</param>
/// <param name="Reports">Every seat's report.</param>
/// <param name="SpentMissiles">The missiles that were used up.</param>
public sealed record StrategicResolutionFacts(TurnPlayback? Playback, ImmutableArray<TurnReport> Reports, ImmutableArray<UnitId> SpentMissiles);
