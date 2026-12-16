using AgentWars.Core.Geometry;
using AgentWars.Presentation.Board;

namespace AgentWars.Presentation.Playback;

/// <summary>A lost unit's coin as it flashes, shrinks and sinks.</summary>
/// <remarks>
/// <para>Purpose: A lost unit stays drawn until its stage's loss time ends, so the pile's count and the order of stages follow the reference. The wreck starts at that moment as a separate coin and plays for <see cref="WreckMotion.Seconds"/>.</para>
/// <para>When to use: Given by <see cref="PlaybackMoment.Wrecks"/>.</para>
/// <para>Expected outcome: An immutable value for one frame.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The lost unit, as it stood just before it was lost.</param>
/// <param name="Cell">The hex where it stood.</param>
/// <param name="Progress">How far the effect has run, from 0 to 1.</param>
public sealed record PlaybackWreck(BoardUnit Unit, HexCell Cell, double Progress);
