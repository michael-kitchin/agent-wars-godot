using System.Collections.Immutable;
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
/// <para>Purpose: An 18 by 12 px box with a 1 px pale edge, filled with the ground color of its kind. Rubble has a dark red crosshatch and Fortified has a level 4 wall seen from above, with a sliver of stone side under its colored tops, on the urban fill, where the reference's chip has ticks.</para>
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

    /// <summary>The color of the wall.</summary>
    private readonly RgbColor _wall;

    /// <summary>Makes the chip of one row.</summary>
    /// <remarks>
    /// <para>Purpose: Sizes the chip.</para>
    /// <para>When to use: When the legend is built.</para>
    /// <para>Expected outcome: A chip that draws itself.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="wall">The color of the wall.</param>
    public LegendChip(LegendRow row, RgbColor wall)
    {
        _row = row;
        _wall = wall;
        CustomMinimumSize = new Vector2(ChipWidth, ChipHeight);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>Draws the chip.</summary>
    /// <remarks>
    /// <para>Purpose: Fill, hatch or wall, then the edge.</para>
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
            foreach (PlaneSegment line in LegendHatch.Lines(ChipWidth, ChipHeight, 4.0))
            {
                DrawLine(new Vector2((float)line.From.X, (float)line.From.Y), new Vector2((float)line.To.X, (float)line.To.Y), hatch, 1f);
            }
        }

        if (_row.Wall)
        {
            // The box is shorter by the drop, so that the stone under the lowest pieces stays inside the chip.
            ImmutableArray<ImmutableArray<PlanePoint>> pieces = LegendWall.Pieces(ChipWidth, ChipHeight - LegendWall.SideDrop);
            DrawWall(pieces, (float)LegendWall.SideDrop, ChromeTheme.ToColor(WallDimensions.SideColor));
            DrawWall(pieces, 0f, ChromeTheme.ToColor(_wall));
        }

        DrawRect(box, new Color(0xd5 / 255f, 0xde / 255f, 0xea / 255f), false, 1f);
    }

    /// <summary>Fills the pieces of the wall, moved down.</summary>
    /// <param name="pieces">The pieces.</param>
    /// <param name="drop">How far down, in pixels.</param>
    /// <param name="color">The fill.</param>
    private void DrawWall(ImmutableArray<ImmutableArray<PlanePoint>> pieces, float drop, Color color)
    {
        foreach (ImmutableArray<PlanePoint> piece in pieces)
        {
            DrawColoredPolygon([.. piece.Select(point => new Vector2((float)point.X, (float)point.Y + drop))], color);
        }
    }
}
