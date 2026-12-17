using System.Collections.Immutable;
using AgentWars.Presentation.Board;

namespace AgentWars.Presentation.Playback;

/// <summary>Everything the map draws at one time of a playback.</summary>
/// <remarks>
/// <para>Purpose: The layers copy a moment onto the screen and decide nothing.</para>
/// <para>When to use: Returned by <see cref="PlaybackScript.At"/> for each frame.</para>
/// <para>Expected outcome: An immutable value. Units at rest are in piles and the others in movers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Piles">The units that stand still, as piles.</param>
/// <param name="Movers">The units that glide, fly or fade.</param>
/// <param name="Lines">The flights, shots and launches.</param>
/// <param name="Marks">The marked hexes.</param>
/// <param name="Chips">The dice chips that are showing.</param>
/// <param name="IsFinished">Whether the playback has run its whole length.</param>
public sealed record PlaybackMoment(
    ImmutableArray<UnitPile> Piles,
    ImmutableArray<PlaybackUnit> Movers,
    ImmutableArray<PlaybackLine> Lines,
    ImmutableArray<PlaybackMark> Marks,
    ImmutableArray<DiceChipMoment> Chips,
    bool IsFinished)
{
    /// <summary>The time inside the sight line stage.</summary>
    /// <remarks>
    /// <para>Purpose: The layer that draws sight lines feeds it to <see cref="SightFrame.At"/>.</para>
    /// <para>When to use: Read for each frame.</para>
    /// <para>Expected outcome: Milliseconds since the stage began, or null outside it and for a live match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double? SightMs { get; init; }

    /// <summary>The lost coins that flash, shrink and sink in this moment.</summary>
    /// <remarks>
    /// <para>Purpose: A lost unit leaves the piles at the end of its stage's loss time and plays on as a wreck for <see cref="WreckMotion.Seconds"/>.</para>
    /// <para>When to use: Read for each frame.</para>
    /// <para>Expected outcome: Empty for most frames, and always for a finished moment.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<PlaybackWreck> Wrecks { get; init; } = [];
}
