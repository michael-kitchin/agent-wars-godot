using AgentWars.Core.Seats;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Charts;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Charts;

/// <summary>The posture strip: which posture each AI commander held, turn by turn.</summary>
/// <remarks>
/// <para>Purpose: A declared posture is filled in its color, full when its lead activity ran and light when it did not. The default posture is an outline in the overland color, and a missing cell is a gray outline.</para>
/// <para>When to use: In the Posture block of the charts dialog.</para>
/// <para>Expected outcome: Shows <see cref="PostureStripData"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class PostureStripView : StripView
{
    /// <summary>The opacity of a declared posture's cell on a turn its lead activity did not run.</summary>
    private const float IdleOpacity = 0.45f;

    /// <summary>The posture rows and turns built from the snapshot.</summary>
    private PostureStripData _strip = new([], []);

    /// <summary>The snapshot the strip was built from, read for each side's knockout turn in the tooltip.</summary>
    private ChartsSnapshot _snapshot = new([], [], 1, []);

    /// <inheritdoc />
    protected override int RowCount => _strip.Rows.Length;

    /// <inheritdoc />
    protected override IReadOnlyList<int> Turns => _strip.Turns;

    /// <summary>Shows the postures of a snapshot.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces the data.</para>
    /// <para>When to use: When the dialog opens or refreshes.</para>
    /// <para>Expected outcome: Redrawn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="snapshot">The snapshot.</param>
    public void SetSnapshot(ChartsSnapshot snapshot)
    {
        _snapshot = snapshot;
        _strip = PostureStrips.Build(snapshot);
        Relayout();
    }

    /// <inheritdoc />
    protected override SeatId SeatOf(int row) => _strip.Rows[row].Seat;

    /// <inheritdoc />
    protected override void PaintCell(Rect2 cell, int row, int column)
    {
        PostureStripCell data = _strip.Rows[row].Cells[column];
        if (data.Posture is not { } posture)
        {
            Outline(cell, ChromeTheme.ToColor(ChromeColors.MutedText), 1f);
            return;
        }

        Color color = ChromeTheme.ToColor(ChartColors.PostureColor(posture));
        if (!data.Declared)
        {
            Outline(cell, ChromeTheme.ToColor(ChartColors.PostureColor(AgentWars.Core.Campaigns.Posture.Overland)), 2f);
            return;
        }

        DrawRect(new Rect2(cell.Position, cell.Size - new Vector2(0f, 1f)), data.Acting ? color : new Color(color, IdleOpacity));
    }

    /// <inheritdoc />
    protected override (string Heading, IEnumerable<string> Lines) TooltipAt(int row, int column) =>
        (
            string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Turn {_strip.Turns[column]}"),
            _strip.Rows.Select(row => PostureStrips.CellTooltip(NameOf(row.Seat), row.Cells[column], _snapshot.Seats.FirstOrDefault(seat => seat.Seat == row.Seat)?.OutTurn, _strip.Turns[column])));
}
