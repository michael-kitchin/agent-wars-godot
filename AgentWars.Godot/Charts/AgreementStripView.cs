using AgentWars.Core.Seats;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Charts;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Charts;

/// <summary>The agreement strip: how many agreements each AI commander keeps, turn by turn.</summary>
/// <remarks>
/// <para>Purpose: A cell is filled by the number of active agreements, outlined with a dashed edge for a proposal, hatched in red for a breach, and has an amber corner when the other side does not record it. The count is the label.</para>
/// <para>When to use: In the Agreements block of the charts dialog.</para>
/// <para>Expected outcome: Shows <see cref="AgreementStripData"/> for the chosen filter.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class AgreementStripView : StripView
{
    /// <summary>The distance, in pixels, between the red hatch lines of a breached cell.</summary>
    private const float HatchSpacing = 6f;

    /// <summary>The length, in pixels, of each leg of the amber corner on a cell the other side does not record.</summary>
    private const float CornerLeg = 7f;

    /// <summary>The cell width, in pixels, below which a cell shows its short label.</summary>
    private const float NarrowCellWidth = 22f;

    /// <summary>The agreement rows and turns for the chosen filter.</summary>
    private AgreementStripData _strip = new([], []);

    /// <summary>Replaces side codes in a text with names.</summary>
    /// <remarks>
    /// <para>Purpose: The terms and reasons in the tooltip.</para>
    /// <para>When to use: Set once by the dialog.</para>
    /// <para>Expected outcome: Returns the text unchanged by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<string, string> DisplayText { get; set; } = text => text;

    /// <inheritdoc />
    protected override int RowCount => _strip.Rows.Length;

    /// <inheritdoc />
    protected override IReadOnlyList<int> Turns => _strip.Turns;

    /// <summary>Shows a strip.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces the data.</para>
    /// <para>When to use: When the dialog opens, refreshes, or a filter changes.</para>
    /// <para>Expected outcome: Redrawn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="strip">The strip.</param>
    public void SetStrip(AgreementStripData strip)
    {
        _strip = strip;
        Relayout();
    }

    /// <inheritdoc />
    protected override SeatId SeatOf(int row) => _strip.Rows[row].Keeper;

    /// <inheritdoc />
    protected override void PaintCell(Rect2 cell, int row, int column)
    {
        AgreementCell data = _strip.Rows[row].Cells[column];
        Color red = ChromeTheme.ToColor(ChromeColors.ErrorText);
        if (data.ActiveCount > 0)
        {
            DrawRect(new Rect2(cell.Position, cell.Size - new Vector2(0f, 1f)), ChromeTheme.ToColor(ChartColors.AgreementColor(data.ActiveCount)));
        }
        else if (data.ProposedCount == 0)
        {
            Outline(cell, ChromeTheme.ToColor(ChromeColors.MutedText), 1f);
        }

        if (data.ProposedCount > 0)
        {
            DashedOutline(cell, ChromeTheme.ToColor(ChromeColors.Accent));
        }

        if (data.Breached)
        {
            for (float offset = -cell.Size.Y; offset < cell.Size.X; offset += HatchSpacing)
            {
                float x0 = Math.Max(0f, offset);
                float x1 = Math.Min(cell.Size.X, offset + cell.Size.Y);
                DrawLine(cell.Position + new Vector2(x0, cell.Size.Y - (x0 - offset)), cell.Position + new Vector2(x1, cell.Size.Y - (x1 - offset)), red, 1f);
            }
        }

        if (data.Mismatched)
        {
            DrawColoredPolygon([cell.Position, cell.Position + new Vector2(CornerLeg, 0f), cell.Position + new Vector2(0f, CornerLeg)], ChromeTheme.ToColor(ChartColors.StanceColor(AgentWars.Core.Diplomacy.Stance.Wary)));
        }

        string label = cell.Size.X < NarrowCellWidth ? AgreementStripText.CellShortLabel(data) : AgreementStripText.CellLabel(data);
        if (label.Length > 0)
        {
            Color ink = data.ActiveCount >= 2 ? new Color(0.063f, 0.086f, 0.114f) : ChromeTheme.ToColor(ChromeColors.Text);
            DrawString(GetThemeDefaultFont(), cell.Position + new Vector2(0f, cell.Size.Y / 2f + 4f), label, HorizontalAlignment.Center, cell.Size.X, 11, ink);
        }
    }

    /// <inheritdoc />
    protected override (string Heading, IEnumerable<string> Lines) TooltipAt(int row, int column)
    {
        AgreementTooltip tip = AgreementStripText.Tooltip(_strip.Rows[row].Keeper, _strip.Turns[column], _strip.Rows[row].Cells[column], NameOf, DisplayText);
        return (tip.Heading, tip.Lines.Select(line => (line.Lead is null ? string.Empty : line.Lead + " ") + (line.Bullet ? "• " : string.Empty) + line.Text));
    }

    /// <summary>Draws a dashed outline around a cell.</summary>
    /// <remarks>
    /// <para>Purpose: Marks a cell that holds a proposal, as the reference's dashed edge does.</para>
    /// <para>When to use: From <see cref="PaintCell"/> when the cell has a proposal.</para>
    /// <para>Expected outcome: Four dashed one-pixel lines along the cell's edges, one pixel short at the bottom.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    /// <param name="color">The line color.</param>
    private void DashedOutline(Rect2 cell, Color color)
    {
        Vector2 a = cell.Position;
        Vector2 b = cell.Position + new Vector2(cell.Size.X, 0f);
        Vector2 c = cell.Position + cell.Size - new Vector2(0f, 1f);
        Vector2 d = cell.Position + new Vector2(0f, cell.Size.Y - 1f);
        foreach ((Vector2 from, Vector2 to) in new[] { (a, b), (b, c), (c, d), (d, a) })
        {
            DrawDashedLine(from, to, color, 1f, 3f);
        }
    }
}
