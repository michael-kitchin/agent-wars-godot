using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Turns;

namespace AgentWars.Core.Recordings;

/// <summary>What one recorded result gives the animation.</summary>
/// <remarks>
/// <para>Purpose: Groups the playback with the two lists that the host's playback type has no place for.</para>
/// <para>When to use: By <see cref="ResolutionPlaybacks.Read"/> and the recording.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Playback">The playback of the turn that was resolved.</param>
/// <param name="Sights">The sight lines.</param>
/// <param name="LostHexes">The hexes that a person lost without a fight.</param>
internal sealed record PlaybackBundle(TurnPlayback Playback, ImmutableArray<SightBeam> Sights, ImmutableArray<HexCell> LostHexes);
