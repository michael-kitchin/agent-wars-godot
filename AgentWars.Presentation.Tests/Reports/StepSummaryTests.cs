using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Reports;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Reports;

/// <summary>Tests which reports the update of a replayed turn is summed up from.</summary>
/// <remarks>
/// <para>Purpose: A player's step uses the player's own report, and a step of every side uses every seat's.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StepSummaryTests(MapFixture maps) : IClassFixture<MapFixture>
{
    private static readonly HexCell Here = HexCell.TryParse("831f9dfffffffff")!.Value;

    private static TurnReport Losing(int seat) => new(new SeatId(seat), new ProductionReport(new SeatId(seat), ImmutableSortedDictionary<UnitType, int>.Empty, [], 0, 0, []), 0, 0, 0, [], [], [])
    {
        Combat = new CombatReport { OwnLosses = [new UnitLoss(new UnitId(new SideCode(SeatKind.Ai, seat), UnitType.Infantry, 1), Owner.Of(new SeatId(seat)), Here, LossCause.Melee, null)] },
    };

    private static TurnSummaryContext Context(SeatId? viewer) => new(viewer, [new SeatId(1), new SeatId(2)], owner => owner.Seat is { } seat ? "Side " + seat.Number : "Neutral", id => "Unit", new Dictionary<HexCell, string> { [Here] = "AA" }, _ => null);

    private MatchView View(TurnReport? last)
    {
        GameMap map = maps.Map("western_europe");
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, SeatKind.Ai, SeatKind.Ai), 1);
        return view with { Own = view.Own with { LastTurn = last } };
    }

    private static string[] Titles(ReportText? text) => [.. text!.Sections.Select(section => section.Title)];

    /// <summary>A seat's step sums up its own report and ignores any others.</summary>
    [Fact]
    public void ASeatsViewUsesItsOwnReport() =>
        Assert.Equal(["Your Losses"], Titles(StepSummary.Build(View(Losing(1)), [Losing(2)], Context(new SeatId(1)))));

    /// <summary>A step of every side gives each side its title.</summary>
    [Fact]
    public void AnEverySideViewGivesEachSideItsTitle() =>
        Assert.Equal(["Side 1 Losses", "Side 2 Losses"], Titles(StepSummary.Build(View(null), [Losing(1), Losing(2)], Context(new SeatId(1)))));

    /// <summary>A step with no report has no update.</summary>
    [Fact]
    public void NoReportGivesNoSummary() => Assert.Null(StepSummary.Build(View(null), [], Context(null)));
}
