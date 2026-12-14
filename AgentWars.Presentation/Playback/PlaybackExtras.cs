using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Recordings;

namespace AgentWars.Presentation.Playback;

/// <summary>What a recorded turn adds to its playback.</summary>
/// <remarks>
/// <para>Purpose: The Electron game opens a turn with sight lines and marks the hexes that a person lost without a fight. The host's playback type has no place for either, so they travel beside it.</para>
/// <para>When to use: As the optional last argument of <see cref="PlaybackScript.Create"/> and <see cref="PlaybackPhase"/>. A live match passes none.</para>
/// <para>Expected outcome: An immutable value. Either list may be empty or default.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Sights">The sight lines of the turn.</param>
/// <param name="LostHexes">The hexes that were lost without a fight, which are marked in the melee combat stage.</param>
public sealed record PlaybackExtras(ImmutableArray<SightBeam> Sights, ImmutableArray<HexCell> LostHexes)
{
    /// <summary>Extras with nothing in them.</summary>
    /// <remarks>
    /// <para>Purpose: What a live match passes.</para>
    /// <para>When to use: In place of null.</para>
    /// <para>Expected outcome: Two empty lists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static PlaybackExtras None { get; } = new([], []);
}
