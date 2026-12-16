using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Board;

namespace AgentWars.Presentation.Playback;

/// <summary>One coin to draw at one moment of a playback.</summary>
/// <remarks>
/// <para>Purpose: A unit that rests in a hex is drawn in a pile. A unit that glides or fades is drawn alone.</para>
/// <para>When to use: Read from <see cref="PlaybackMoment.Movers"/>, and built into piles for the units at rest.</para>
/// <para>Expected outcome: The unit already carries the hex and owner to draw, which can differ from the board's.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The unit, with the owner and hex to draw.</param>
/// <param name="Path">The hexes to travel along. One hex means the unit stands still.</param>
/// <param name="Along">How far along the path it is, from 0 to 1, with equal time for every step.</param>
/// <param name="Opacity">1 for a solid coin, less while it fades in or out.</param>
public sealed record PlaybackUnit(BoardUnit Unit, ImmutableArray<HexCell> Path, double Along, double Opacity)
{
    /// <summary>Tells whether the coin flies along its path.</summary>
    /// <remarks>
    /// <para>Purpose: An air unit on its outbound or return leg, and a missile in flight, rise in the arc of their lines. A march or a sea move stays on the ground.</para>
    /// <para>When to use: Read by <see cref="MoverGroups"/> and by the unit layer.</para>
    /// <para>Expected outcome: False unless the track set it for a flight.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Flies { get; init; }

    /// <summary>Tells whether the coin stands solid in one hex.</summary>
    /// <remarks>
    /// <para>Purpose: Such a unit joins the pile of its hex.</para>
    /// <para>When to use: By the script when it splits units into piles and movers.</para>
    /// <para>Expected outcome: True for one hex and full opacity.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsResting => Path.Length == 1 && Opacity >= 1;
}
