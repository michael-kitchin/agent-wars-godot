using System.Collections.Immutable;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Relations;
using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Charts;

/// <summary>One cell of the posture strip.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's PostureStripCell.</para>
/// <para>When to use: In <see cref="PostureStripRow.Cells"/>.</para>
/// <para>Expected outcome: A turn with no posture list is not recorded, and a recorded turn with no entry for the side is no report.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Recorded">Whether the turn has a posture list at all.</param>
/// <param name="Posture">The posture, or null.</param>
/// <param name="Declared">Whether the commander declared it, and did not leave the default.</param>
/// <param name="Acting">Whether the commander acted on it this turn.</param>
public sealed record PostureStripCell(bool Recorded, Posture? Posture, bool Declared, bool Acting);

/// <summary>One AI commander's row of the posture strip.</summary>
/// <remarks>
/// <para>Purpose: A commander and one cell for each recorded turn.</para>
/// <para>When to use: In <see cref="PostureStripData.Rows"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The commander.</param>
/// <param name="Cells">The cells, in turn order.</param>
public sealed record PostureStripRow(SeatId Seat, ImmutableArray<PostureStripCell> Cells);

/// <summary>The posture strip.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's PostureStrip.</para>
/// <para>When to use: Built by <see cref="PostureStrips.Build"/>.</para>
/// <para>Expected outcome: A row for each AI side.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Turns">The recorded turns.</param>
/// <param name="Rows">The rows in side order.</param>
public sealed record PostureStripData(ImmutableArray<int> Turns, ImmutableArray<PostureStripRow> Rows);

/// <summary>The rules and words of the posture strip.</summary>
/// <remarks>
/// <para>Purpose: Ports postureStrip and postureCellTooltipText of the reference.</para>
/// <para>When to use: By the charts dialog.</para>
/// <para>Expected outcome: Pure functions.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PostureStrips
{
    /// <summary>Builds the strip.</summary>
    /// <remarks>
    /// <para>Purpose: A row for each AI commander, in side order.</para>
    /// <para>When to use: When the strip draws.</para>
    /// <para>Expected outcome: One cell for each turn.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null snapshot.</para>
    /// </remarks>
    /// <param name="snapshot">The snapshot.</param>
    /// <returns>The strip.</returns>
    public static PostureStripData Build(ChartsSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return new PostureStripData(
            [.. snapshot.Turns.Select(turn => turn.TurnNumber)],
            [
                .. snapshot.Seats
                    .Where(seat => seat.IsAi)
                    .OrderBy(seat => seat.Seat.Number)
                    .Select(seat => new PostureStripRow(seat.Seat, [.. snapshot.Turns.Select(turn => CellOf(turn, seat.Seat))])),
            ]);
    }

    /// <summary>The tooltip sentence of a cell.</summary>
    /// <remarks>
    /// <para>Purpose: "not recorded", "out of the match", "no report", or the posture with whether the commander acted, and "overland by default" for an undeclared one.</para>
    /// <para>When to use: When the pointer is over a cell.</para>
    /// <para>Expected outcome: One sentence that starts with the name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The side's name.</param>
    /// <param name="cell">The cell.</param>
    /// <param name="outTurn">The turn the side was knocked out, or null.</param>
    /// <param name="turnNumber">The cell's turn.</param>
    /// <returns>The sentence.</returns>
    public static string CellTooltip(string name, PostureStripCell cell, int? outTurn, int turnNumber)
    {
        ArgumentNullException.ThrowIfNull(cell);
        if (!cell.Recorded)
        {
            return name + ": not recorded";
        }

        if (cell.Posture is not { } posture)
        {
            return outTurn is { } left && turnNumber >= left ? name + ": out of the match" : name + ": no report";
        }

        string activity = cell.Acting ? "acting" : "idle";
        return cell.Declared ? $"{name}: {Postures.Name(posture)}, {activity}" : $"{name}: overland by default, {activity}";
    }

    /// <summary>Builds one cell.</summary>
    /// <remarks>
    /// <para>Purpose: Reads a side's entry from a turn's posture list.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: Not recorded without a list, and no report without an entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static PostureStripCell CellOf(ChartTurn turn, SeatId seat)
    {
        if (turn.Postures is not { } list)
        {
            return new PostureStripCell(false, null, false, false);
        }

        PostureEntry? entry = list.FirstOrDefault(candidate => candidate.Seat == seat);
        return entry is null ? new PostureStripCell(true, null, false, false) : new PostureStripCell(true, entry.Posture, entry.Declared, entry.Acting);
    }
}
