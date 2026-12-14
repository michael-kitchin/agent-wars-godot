using System.Collections.Immutable;
using AgentWars.Core.Recordings;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;

namespace AgentWars.Presentation.Playback;

/// <summary>The look of one kind of sight line.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>SIGHT_CUE_STYLE</c> entries for an ongoing line and a new contact.</para>
/// <para>When to use: Through <see cref="SightLines.StyleOf"/>.</para>
/// <para>Expected outcome: An immutable value. The opacity runs from start to end along the line.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="StartOpacity">The opacity at the spotter end.</param>
/// <param name="EndOpacity">The opacity at the target end.</param>
/// <param name="WidthScale">The share of the order line width.</param>
public readonly record struct SightLineStyle(double StartOpacity, double EndOpacity, double WidthScale);

/// <summary>The sight lines and rings of one turn, in drawing order.</summary>
/// <remarks>
/// <para>Purpose: Ports the decisions of <c>sightCueDrawModel.ts</c> that need no canvas: which lines come first, which hexes get a ring, and the style numbers.</para>
/// <para>When to use: Built once for each recorded turn, and read by the layer that draws the lines.</para>
/// <para>Expected outcome: Ongoing lines first, then new contacts, and one ring for each pair of seat and spotted hex among the new contacts.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SightLines
{
    /// <summary>The look of a line that continues a contact.</summary>
    /// <remarks>
    /// <para>Purpose: Quieter than a new contact, so a crowded front stays readable.</para>
    /// <para>When to use: By <see cref="StyleOf"/>.</para>
    /// <para>Expected outcome: Opacity 0.45 to 0.05 and width 0.5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static SightLineStyle Ongoing { get; } = new(0.45, 0.05, 0.5);

    /// <summary>The look of a line to a hex that is newly seen.</summary>
    /// <remarks>
    /// <para>Purpose: Stronger than an ongoing line.</para>
    /// <para>When to use: By <see cref="StyleOf"/>.</para>
    /// <para>Expected outcome: Opacity 0.85 to 0.15 and width 0.8.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static SightLineStyle NewContact { get; } = new(0.85, 0.15, 0.8);

    /// <summary>How big a ring is at its start, in coin radii.</summary>
    /// <remarks>
    /// <para>Purpose: The ring starts as big as a coin.</para>
    /// <para>When to use: By the layer that draws rings.</para>
    /// <para>Expected outcome: 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double RingStartRadius = 1;

    /// <summary>How big a ring is at its end, in coin radii.</summary>
    /// <remarks>
    /// <para>Purpose: The ring grows to twice a coin.</para>
    /// <para>When to use: By the layer that draws rings.</para>
    /// <para>Expected outcome: 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double RingEndRadius = 2;

    /// <summary>A ring's opacity at its start.</summary>
    /// <remarks>
    /// <para>Purpose: Fades as it grows.</para>
    /// <para>When to use: By the layer that draws rings.</para>
    /// <para>Expected outcome: 0.85.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double RingStartOpacity = 0.85;

    /// <summary>A ring's opacity at its end.</summary>
    /// <remarks>
    /// <para>Purpose: Fades as it grows.</para>
    /// <para>When to use: By the layer that draws rings.</para>
    /// <para>Expected outcome: 0.15.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double RingEndOpacity = 0.15;

    /// <summary>The opacity of the white casing under each line.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a colored line readable on any terrain.</para>
    /// <para>When to use: By the layer that draws lines.</para>
    /// <para>Expected outcome: 0.8.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double CasingAlpha = 0.8;

    /// <summary>Lifts the opacity of a line's colored core for the lit map.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's core runs from 0.45 to 0.05 over a white casing on a pale flat map, and on the lit, colorful relief that leaves the lines gray. A floor keeps each seat's color readable all along the line, and a new contact still reads stronger than an ongoing line.</para>
    /// <para>When to use: For the colored core only, never for the casing, which keeps the reference's numbers.</para>
    /// <para>Expected outcome: 0.55 plus 0.45 of the reference's opacity, so 0 to 1 becomes 0.55 to 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="opacity">The reference's opacity at one point of the line.</param>
    public static double LitCoreOpacity(double opacity) => 0.55 + (0.45 * opacity);

    /// <summary>Creates the lines of a turn.</summary>
    /// <remarks>
    /// <para>Purpose: Orders the lines and picks the rings once.</para>
    /// <para>When to use: Through <see cref="Of"/>.</para>
    /// <para>Expected outcome: A value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lines">The lines in drawing order.</param>
    /// <param name="rings">The beams that carry a ring.</param>
    private SightLines(ImmutableArray<SightBeam> lines, ImmutableArray<SightBeam> rings)
    {
        Lines = lines;
        Rings = rings;
    }

    /// <summary>The lines in drawing order.</summary>
    /// <remarks>
    /// <para>Purpose: Ongoing lines come first, so new contacts are drawn over them.</para>
    /// <para>When to use: By the layer that draws lines.</para>
    /// <para>Expected outcome: Every beam once, each group in input order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<SightBeam> Lines { get; }

    /// <summary>The beams that carry a ring.</summary>
    /// <remarks>
    /// <para>Purpose: Several units in one hex share one ring. The first beam gives the spotter hex.</para>
    /// <para>When to use: By the layer that draws rings.</para>
    /// <para>Expected outcome: New contacts only, one for each pair of seat and spotted hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<SightBeam> Rings { get; }

    /// <summary>Tells whether there is nothing to draw.</summary>
    /// <remarks>
    /// <para>Purpose: A turn without sight lines has no stage.</para>
    /// <para>When to use: Before building meshes.</para>
    /// <para>Expected outcome: True for no lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsEmpty => Lines.IsEmpty;

    /// <summary>Orders the beams of a turn.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>sightCueRingTargets</c> and the drawing order of the painter.</para>
    /// <para>When to use: Once for each recorded turn.</para>
    /// <para>Expected outcome: The lines and the rings.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="beams">The beams of the turn, or default for none.</param>
    public static SightLines Of(ImmutableArray<SightBeam> beams)
    {
        if (beams.IsDefaultOrEmpty)
        {
            return new SightLines([], []);
        }

        HashSet<(AgentWars.Core.Seats.SeatId, AgentWars.Core.Geometry.HexCell)> seen = [];
        ImmutableArray<SightBeam> rings = [.. beams.Where(beam => beam.IsNewContact && seen.Add((beam.Seat, beam.To)))];
        return new SightLines([.. beams.Where(beam => !beam.IsNewContact), .. beams.Where(beam => beam.IsNewContact)], rings);
    }

    /// <summary>Gives the style of a line.</summary>
    /// <remarks>
    /// <para>Purpose: A new contact is stronger than an ongoing line.</para>
    /// <para>When to use: When drawing a line.</para>
    /// <para>Expected outcome: One of the two styles.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="beam">The beam.</param>
    public static SightLineStyle StyleOf(SightBeam beam)
    {
        ArgumentNullException.ThrowIfNull(beam);
        return beam.IsNewContact ? NewContact : Ongoing;
    }

    /// <summary>Gives the color of a line.</summary>
    /// <remarks>
    /// <para>Purpose: A line has the map color of the seat that sees.</para>
    /// <para>When to use: When drawing a line or a ring.</para>
    /// <para>Expected outcome: The seat's map color.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="beam">The beam.</param>
    public static RgbColor ColorOf(SightBeam beam)
    {
        ArgumentNullException.ThrowIfNull(beam);
        return SeatPalettes.Of(beam.Seat).Map;
    }
}
