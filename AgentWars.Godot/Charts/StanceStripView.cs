using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Seats;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Charts;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Charts;

/// <summary>The stance strip: how each commander sees one side, turn by turn.</summary>
/// <remarks>
/// <para>Purpose: A fresh report is a solid cell in the stance's color, a carried stance is the same color at 45% opacity, and no report is an outline, with the stance's first letter when the cell is wide enough.</para>
/// <para>When to use: In the Stance block of the charts dialog.</para>
/// <para>Expected outcome: Shows <see cref="StanceStrip"/> for the chosen subject.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class StanceStripView : StripView
{
    /// <summary>The narrowest cell, in pixels, that shows the stance's first letter.</summary>
    private const float LetterMinimumCellWidth = 14f;

    /// <summary>The stance strip of the chosen subject, empty until the dialog sets one.</summary>
    private StanceStrip _strip = new([], []);

    /// <inheritdoc />
    protected override int RowCount => _strip.Rows.Length;

    /// <inheritdoc />
    protected override IReadOnlyList<int> Turns => _strip.Turns;

    /// <summary>Shows a strip.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces the data.</para>
    /// <para>When to use: When the dialog opens, refreshes, or the subject changes.</para>
    /// <para>Expected outcome: Redrawn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="strip">The strip.</param>
    public void SetStrip(StanceStrip strip)
    {
        _strip = strip;
        Relayout();
    }

    /// <inheritdoc />
    protected override SeatId SeatOf(int row) => _strip.Rows[row].Reporter;

    /// <inheritdoc />
    protected override void PaintCell(Rect2 cell, int row, int column)
    {
        StanceStripCell data = _strip.Rows[row].Cells[column];
        if (data.Stance is not { } stance)
        {
            Outline(cell, ChromeTheme.ToColor(ChromeColors.MutedText), 1f);
            return;
        }

        Color color = ChromeTheme.ToColor(ChartColors.StanceColor(stance));
        DrawRect(new Rect2(cell.Position, cell.Size - new Vector2(0f, 1f)), data.ReportedThisTurn ? color : new Color(color, 0.45f));
        if (cell.Size.X >= LetterMinimumCellWidth)
        {
            DrawString(GetThemeDefaultFont(), cell.Position + new Vector2(0f, cell.Size.Y / 2f + 4f), StanceNames.Of(stance)[..1].ToUpperInvariant(), HorizontalAlignment.Center, cell.Size.X, 11, new Color(0.063f, 0.086f, 0.114f));
        }
    }

    /// <inheritdoc />
    protected override (string Heading, IEnumerable<string> Lines) TooltipAt(int row, int column)
    {
        (string heading, ImmutableArray<string> lines) = ChartsText.StanceTooltip(_strip, column, NameOf);
        return (heading, lines);
    }
}
