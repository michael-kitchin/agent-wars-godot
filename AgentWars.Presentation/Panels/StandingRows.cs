using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Commanders;

namespace AgentWars.Presentation.Panels;

/// <summary>Builds the rows of the end-of-match standings.</summary>
/// <remarks>
/// <para>Purpose: Ports the row part of <c>buildStandings</c>: the order, the status, the commander line and the knockout credit.</para>
/// <para>When to use: By <see cref="MatchResults.Build"/> for a finished match.</para>
/// <para>Expected outcome: One row per seat, best place first.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class StandingRows
{
    /// <summary>Builds the rows.</summary>
    /// <remarks>
    /// <para>Purpose: Orders the seats by place with seat order breaking ties, and a seat with no place last.</para>
    /// <para>When to use: By <see cref="MatchResults.Build"/>.</para>
    /// <para>Expected outcome: The rows, or none when the view has no result.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The finished match's view.</param>
    /// <param name="viewer">The seat that this client played, or null.</param>
    /// <param name="commanders">What the client knows about each AI seat's commander.</param>
    public static ImmutableArray<StandingRow> Build(GameMap map, MatchView view, SeatId? viewer, ImmutableArray<StandingCommander> commanders)
    {
        if (view.Result is not { } result)
        {
            return [];
        }

        bool single = view.Seats.Count(seat => seat.Place == 1) == 1;
        return [.. view.Seats
            .OrderBy(seat => seat.Place ?? int.MaxValue)
            .ThenBy(seat => seat.Id.Number)
            .Select(seat => RowOf(map, view, seat, viewer, result, single, commanders))];
    }

    /// <summary>Builds one row.</summary>
    /// <remarks>
    /// <para>Purpose: The name, the status, the commander line and the knockout credit of one seat.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: A row. A human seat has no commander line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="viewer">The viewer's seat, or null.</param>
    /// <param name="result">The match's result.</param>
    /// <param name="single">Whether first place is one seat.</param>
    /// <param name="commanders">The commanders' facts.</param>
    private static StandingRow RowOf(GameMap map, MatchView view, SeatSummary seat, SeatId? viewer, MatchResult result, bool single, ImmutableArray<StandingCommander> commanders)
    {
        string name = SideNames.Of(map, seat) + (viewer == seat.Id ? " (you)" : string.Empty);
        StandingRow row = new(seat.Id, seat.Place, name, StatusOf(view, seat, result, single))
        {
            KnockedOutBy = KnockedOutBy(map, view, seat, viewer),
        };
        StandingCommander? commander = seat.Kind == SeatKind.Ai ? commanders.FirstOrDefault(candidate => candidate.Seat == seat.Id) : null;
        return commander is null
            ? row
            : row with
            {
                Summary = SummaryOf(commander, seat.RevealedDoctrine),
                Consultations = StandingTexts.Consultations(commander.Consultations),
                ThinkTime = StandingTexts.ThinkTime(commander.ThinkTime),
                Cost = StandingTexts.Dollars(commander.CostUsd),
            };
    }

    /// <summary>Writes a seat's status.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that is out shows its turn, the sole survivor of last side standing is the winner, and any other shows its city hexes.</para>
    /// <para>When to use: By <see cref="RowOf"/>.</para>
    /// <para>Expected outcome: "Out, turn N", "Winner" or the city hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="result">The match's result.</param>
    /// <param name="single">Whether first place is one seat.</param>
    private static string StatusOf(MatchView view, SeatSummary seat, MatchResult result, bool single)
    {
        if (seat.Knockout is { } knockout)
        {
            return string.Create(CultureInfo.InvariantCulture, $"Out, turn {knockout.Turn}");
        }

        return result.Reason == GameEndReason.LastSideStanding && single && seat.Place == 1
            ? "Winner"
            : StandingTexts.CityHexes(view.CityCounts?.FirstOrDefault(count => count.Seat == seat.Id)?.CityHexes ?? 0);
    }

    /// <summary>Writes the commander summary of an AI seat.</summary>
    /// <remarks>
    /// <para>Purpose: Reuses <see cref="CommanderTexts.Summary"/>. With no model it reads "Built-in commander" or the reference's no-model words, and with no revealed doctrine it leaves the doctrine out.</para>
    /// <para>When to use: By <see cref="RowOf"/>.</para>
    /// <para>Expected outcome: The summary.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="commander">The commander's facts.</param>
    /// <param name="revealed">The doctrine that the view reveals, or null.</param>
    private static string SummaryOf(StandingCommander commander, SeatDoctrine? revealed)
    {
        if (string.IsNullOrWhiteSpace(commander.ModelLabel))
        {
            return commander.BuiltIn ? CommanderTexts.BuiltInSummary : CommanderTexts.NoModelSummary;
        }

        return CommanderTexts.Summary(commander.ModelLabel, commander.Effort, revealed?.Choice, revealed?.Doctrine);
    }

    /// <summary>Writes the "Knocked out by" line.</summary>
    /// <remarks>
    /// <para>Purpose: "you" for the viewer's own seat, the side's run for a seat in the list, and "A side" for one that is not.</para>
    /// <para>When to use: By <see cref="RowOf"/>.</para>
    /// <para>Expected outcome: Empty when no seat is credited.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view.</param>
    /// <param name="seat">The knocked-out seat.</param>
    /// <param name="viewer">The viewer's seat, or null.</param>
    private static ImmutableArray<ResultRun> KnockedOutBy(GameMap map, MatchView view, SeatSummary seat, SeatId? viewer)
    {
        if (seat.Knockout?.By is not { } by)
        {
            return [];
        }

        if (viewer == by)
        {
            return [new("Knocked out by you")];
        }

        SeatSummary? credited = view.Seats.FirstOrDefault(candidate => candidate.Id == by);
        return credited is null
            ? [new("Knocked out by A side")]
            : [new("Knocked out by "), new(SideNames.Of(map, credited), credited.Id)];
    }
}
