using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Board;

/// <summary>What the map writes on one hex besides its terrain.</summary>
/// <remarks>
/// <para>Purpose: Joins the status icons, the hex code and the production label of a hex, with the one fact that sizes them.</para>
/// <para>When to use: Made by <see cref="HexOverlays"/> and drawn by the inspection layer.</para>
/// <para>Expected outcome: An immutable value of a hex that has at least one of the three.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The hex.</param>
/// <param name="Icons">The status icons from left to right: the tech icon, then the weather icon.</param>
/// <param name="Code">The hex code, or null when T is not held.</param>
/// <param name="Label">The production label, or null.</param>
/// <param name="Crowded">Whether the hex has a unit or an airport or seaport glyph, which makes the text and the icons smaller.</param>
public sealed record HexOverlay(HexCell Cell, ImmutableArray<TipIcon> Icons, string? Code, ProductionLabel? Label, bool Crowded)
{
    /// <summary>The text height of a crowded hex, in pixels.</summary>
    public const double CrowdedTextPx = 10.0;

    /// <summary>The text height of a plain hex, in pixels.</summary>
    public const double PlainTextPx = 11.0;

    /// <summary>How much larger an icon is than the text beside it.</summary>
    public const double IconScale = 1.5;

    /// <summary>The space between two icons, in pixels.</summary>
    public const double IconGapPx = 2.0;

    /// <summary>The distance of a band from the hex's center, as a part of the hex's span.</summary>
    public const double BandOffset = 0.24;

    /// <summary>Gives the text height of the hex.</summary>
    /// <remarks>
    /// <para>Purpose: The reference draws 10 px text on a hex with units or infrastructure and 11 px on any other.</para>
    /// <para>When to use: When the label or the icons are sized.</para>
    /// <para>Expected outcome: 10 or 11.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double TextPx => Crowded ? CrowdedTextPx : PlainTextPx;

    /// <summary>How much larger than the hex text the production label is.</summary>
    public const double LabelScale = 1.5;

    /// <summary>Gives the size of the production label.</summary>
    /// <remarks>
    /// <para>Purpose: The production label reads at a glance where no build marker shows, at one and a half times the hex text's size, as the owner asked.</para>
    /// <para>When to use: When the label is drawn.</para>
    /// <para>Expected outcome: 15 or 16.5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double LabelPx => TextPx * LabelScale;

    /// <summary>Gives the side of a status icon.</summary>
    /// <remarks>
    /// <para>Purpose: Weather and tech icons are half again as large as the text.</para>
    /// <para>When to use: When the icons are drawn.</para>
    /// <para>Expected outcome: 15 or 16.5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double IconPx => TextPx * IconScale;

    /// <summary>Gives the horizontal centers of the icons, relative to the hex's center.</summary>
    /// <remarks>
    /// <para>Purpose: One icon is centered, and two sit side by side as a pair centered on the hex.</para>
    /// <para>When to use: When the icons are placed.</para>
    /// <para>Expected outcome: One offset in pixels for each icon, tech on the left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<double> IconCenters()
    {
        double step = IconPx + IconGapPx;
        double first = -((Icons.Length - 1) * step) / 2.0;
        return [.. Enumerable.Range(0, Icons.Length).Select(index => first + (index * step))];
    }
}
