using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Playback;

/// <summary>A hex that is marked at one moment.</summary>
/// <remarks>
/// <para>Purpose: The effect on a target hex, which is all that an unseen shot or flight leaves.</para>
/// <para>When to use: Read from <see cref="PlaybackMoment.Marks"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The hex.</param>
/// <param name="Kind">Combat or loss.</param>
public sealed record PlaybackMark(HexCell Cell, PlaybackMarkKind Kind);
