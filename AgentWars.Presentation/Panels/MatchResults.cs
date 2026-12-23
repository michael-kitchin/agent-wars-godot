using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;

namespace AgentWars.Presentation.Panels;

/// <summary>Writes the Result section of a finished match.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>standings.ts</c>: the heading, the date line, the result line, one row for each seat and the model cost.</para>
/// <para>When to use: When a finished match's last view has been shown.</para>
/// <para>Expected outcome: A <see cref="MatchResultText"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MatchResults
{
    /// <summary>Builds the text.</summary>
    /// <remarks>
    /// <para>Purpose: One call gives everything the section shows. First place is the seats with place 1, in seat order, and city hexes come from the view's counts.</para>
    /// <para>When to use: When a view with a result is shown.</para>
    /// <para>Expected outcome: The heading and date line always, the result line when the match has a result that gives one, and the rows and the total only when the match has a result.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null map or view.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The finished match's view.</param>
    /// <param name="viewer">The seat that this client played, or null when it only watched.</param>
    /// <param name="commanders">What the client knows about each AI seat's commander.</param>
    public static MatchResultText Build(GameMap map, MatchView view, SeatId? viewer, ImmutableArray<StandingCommander> commanders)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(view);
        int turn = LastTurnPlayed.Of(view);
        string date = GameDateLabel.ForTurn(map.Profile.Id, turn, view.Settings.Bonuses.StartMonth).Trim();
        string dateLine = date.Length > 0 ? string.Create(CultureInfo.InvariantCulture, $"Turn {turn} · {date}") : string.Create(CultureInfo.InvariantCulture, $"Turn {turn}");
        double total = commanders.IsDefault || view.Result is null ? 0 : commanders.Where(commander => double.IsFinite(commander.CostUsd)).Sum(commander => commander.CostUsd);
        MatchOverText over = EndDialogs.MatchOver(map, view, viewer);
        return new MatchResultText(over.Heading, dateLine, LineOf(map, view))
        {
            WinnerSeat = over.Winner,
            Rows = StandingRows.Build(map, view, viewer, commanders.IsDefault ? [] : commanders),
            TotalCost = StandingTexts.Dollars(total),
        };
    }

    /// <summary>Writes the result line.</summary>
    /// <remarks>
    /// <para>Purpose: Checks in the reference's order: a shared first place under the turn limit or a mutual wipe, then the match the human ended, then no line when first place is not one seat, then the mutual wipe, the turn limit and last side standing.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: Runs, or none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view.</param>
    private static ImmutableArray<ResultRun> LineOf(GameMap map, MatchView view)
    {
        if (view.Result is not { } result)
        {
            return [];
        }

        SeatSummary[] first = [.. view.Seats.Where(seat => seat.Place == 1).OrderBy(seat => seat.Id.Number)];
        if (result.Reason is GameEndReason.TurnLimit or GameEndReason.MutualElimination && first.Length > 1)
        {
            return Share(map, view, first);
        }

        if (result.Reason == GameEndReason.EndedByHuman)
        {
            return [new(string.Create(CultureInfo.InvariantCulture, $"You ended the match on turn {LastTurnPlayed.Of(view)}."))];
        }

        if (first.Length != 1)
        {
            return [];
        }

        ResultRun winner = Side(map, first[0]);
        return result.Reason switch
        {
            GameEndReason.MutualElimination => [winner, new(" holds the most city hexes.")],
            GameEndReason.TurnLimit => [winner, new(string.Create(CultureInfo.InvariantCulture, $" holds the most city hexes at the end of turn {LastTurnPlayed.Of(view)}."))],
            _ => LastStanding(map, view, first[0], winner),
        };
    }

    /// <summary>Writes the last-side-standing line.</summary>
    /// <remarks>
    /// <para>Purpose: Names the side that the winner knocked out last, by the latest turn and then by seat order, and leaves the second sentence out when there is none.</para>
    /// <para>When to use: By <see cref="LineOf"/>.</para>
    /// <para>Expected outcome: One or two sentences as runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view.</param>
    /// <param name="winner">The winning seat.</param>
    /// <param name="named">The winner's run.</param>
    private static ImmutableArray<ResultRun> LastStanding(GameMap map, MatchView view, SeatSummary winner, ResultRun named)
    {
        SeatSummary? victim = view.Seats
            .Where(seat => seat.Knockout is { } knockout && knockout.By == winner.Id)
            .OrderByDescending(seat => seat.Knockout!.Turn)
            .ThenBy(seat => seat.Id.Number)
            .FirstOrDefault();
        return victim is null
            ? [named, new(" is the last side standing.")]
            : [named, new(" is the last side standing. It knocked out "), Side(map, victim), new(string.Create(CultureInfo.InvariantCulture, $" on turn {victim.Knockout!.Turn}."))];
    }

    /// <summary>Writes the shared-first-place line.</summary>
    /// <remarks>
    /// <para>Purpose: Two names use "and", three or more use commas and a last "and".</para>
    /// <para>When to use: By <see cref="LineOf"/>.</para>
    /// <para>Expected outcome: "{A} and {B} share first place with {n} city hexes each."</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view.</param>
    /// <param name="first">The sides in first place, in seat order.</param>
    private static ImmutableArray<ResultRun> Share(GameMap map, MatchView view, SeatSummary[] first)
    {
        List<ResultRun> runs = [];
        for (int at = 0; at < first.Length; at++)
        {
            if (at > 0)
            {
                runs.Add(new(first.Length == 2 ? " and " : at == first.Length - 1 ? ", and " : ", "));
            }

            runs.Add(Side(map, first[at]));
        }

        int hexes = view.CityCounts?.FirstOrDefault(count => count.Seat == first[0].Id)?.CityHexes ?? 0;
        runs.Add(new(" share first place with " + StandingTexts.CityHexes(hexes) + " each."));
        return [.. runs];
    }

    /// <summary>Makes the run of a side.</summary>
    /// <remarks>
    /// <para>Purpose: The side's name goes with its flag.</para>
    /// <para>When to use: By the line writers.</para>
    /// <para>Expected outcome: A run with a seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="seat">The side.</param>
    private static ResultRun Side(GameMap map, SeatSummary seat) => new(SideNames.Of(map, seat), seat.Id);
}
