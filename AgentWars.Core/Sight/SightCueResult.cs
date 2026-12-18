using System.Collections.Immutable;
using AgentWars.Core.Recordings;
using AgentWars.Core.Seats;
using AgentWars.Core.Units;

namespace AgentWars.Core.Sight;

/// <summary>The lines to draw and the memory to keep for the next turn.</summary>
/// <remarks>
/// <para>Purpose: What <see cref="SightCues.Compute"/> returns, as the reference's <c>computeSightCueBeams</c> does.</para>
/// <para>When to use: After computing the sight of the active AI seats at planning time.</para>
/// <para>Expected outcome: Lines sorted by seat, then origin, then target. Each seat's list of seen units is sorted and holds every other owner's unit inside its vision, its own hex included.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Beams">The lines to draw.</param>
/// <param name="Memory">The units that each spotter seat saw, by seat.</param>
public sealed record SightCueResult(ImmutableArray<SightBeam> Beams, ImmutableSortedDictionary<SeatId, ImmutableSortedSet<UnitId>> Memory);
