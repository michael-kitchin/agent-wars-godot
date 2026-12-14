using AgentWars.Core.Seats;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The small colored chip beside a legend word.</summary>
/// <remarks>
/// <para>Purpose: An 18 by 12 px box with a 1 px pale edge, filled with the ground color of its kind. Rubble has a dark red crosshatch and Fortified has the full tick pattern on the urban fill, as the reference's chips do.</para>
/// <para>When to use: One in each row of <see cref="LegendPanel"/>.</para>
/// <para>Expected outcome: A chip that cannot disagree with the map, because it reads the same palette.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class LegendChip : Control
{
    /// <summary>The chip's width, in pixels.</summary>
    private const float ChipWidth = 18f;

    /// <summary>The chip's height, in pixels.</summary>
    private const float ChipHeight = 12f;

    /// <summary>The row that the chip draws.</summary>
    private readonly LegendRow _row;

    /// <summary>The color of the fortification ticks.</summary>
    private readonly RgbColor _tick;

    /// <summary>Makes the chip of one row.</summary>
    /// <remarks>
    /// <para>Purpose: Sizes the chip.</para>
    /// <para>When to use: When the legend is built.</para>
    /// <para>Expected outcome: A chip that draws itself.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="tick">The color of the fortification ticks.</param>
    public LegendChip(LegendRow row, RgbColor tick)
    {
        _row = row;
        _tick = tick;
        CustomMinimumSize = new Vector2(ChipWidth, ChipHeight);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>Draws the chip.</summary>
    /// <remarks>
    /// <para>Purpose: Fill, hatch or ticks, then the edge.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: The chip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Draw()
    {
        var box = new Rect2(0f, 0f, ChipWidth, ChipHeight);
        DrawRect(box, ChromeTheme.ToColor(TipIcons.SwatchColor(_row.Swatch)));
        if (_row.Swatch == TipIcon.SwatchRubble)
        {
            var hatch = new Color(110f / 255f, 22f / 255f, 18f / 255f);
            for (float offset = -ChipHeight; offset < ChipWidth; offset += 4f)
            {
                DrawLine(new Vector2(offset, ChipHeight), new Vector2(offset + ChipHeight, 0f), hatch, 1f);
                DrawLine(new Vector2(offset, 0f), new Vector2(offset + ChipHeight, ChipHeight), hatch, 1f);
            }
        }

        if (_row.Ticks)
        {
            PlanePoint[] ring = [.. Enumerable.Range(0, 6).Select(index => new PlanePoint(9.0 + (Math.Sin(index * Math.PI / 3.0) * 5.5), 6.0 - (Math.Cos(index * Math.PI / 3.0) * 5.5)))];
            Color color = ChromeTheme.ToColor(_tick);
            foreach (TickSegment segment in FortificationTicks.Segments(ring, 6, 4, 2.0))
            {
                DrawLine(new Vector2((float)segment.From.X, (float)segment.From.Y), new Vector2((float)segment.To.X, (float)segment.To.Y), color, 1f);
            }
        }

        DrawRect(box, new Color(0xd5 / 255f, 0xde / 255f, 0xea / 255f), false, 1f);
    }
}
