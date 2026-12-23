using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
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

/// <summary>Checks the hex sentences, the Updates lines, the whole turn summary and the knockout notices.</summary>
/// <remarks>
/// <para>Purpose: These port the reference turn report lines and its knockout notice.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Each sentence reads as the reference writes it, an empty turn gives no report, and a notice comes once.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class TurnSummaryTests
{
    /// <summary>A hex for the tests.</summary>
    private static readonly HexCell Here = HexCell.TryParse("831f9dfffffffff")!.Value;

    /// <summary>The loaded maps.</summary>
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <remarks>
    /// <para>Purpose: Loading a map is slow, so the tests share it.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: A test object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The shared maps.</param>
    public TurnSummaryTests(MapFixture maps) => _maps = maps;

    /// <summary>Makes an empty production report.</summary>
    /// <remarks>
    /// <para>Purpose: A turn that built nothing.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A report with nothing in it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ProductionReport NoProduction() => new(new SeatId(1), ImmutableSortedDictionary<UnitType, int>.Empty, [], 0, 0, []);

    /// <summary>Makes a turn report for seat 1.</summary>
    /// <remarks>
    /// <para>Purpose: Every summary test needs one.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A report that changed nothing, until a test changes it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static TurnReport Quiet() => new(new SeatId(1), NoProduction(), 0, 0, 0, [], [], []);

    /// <summary>Makes the context for seat 1.</summary>
    /// <remarks>
    /// <para>Purpose: Names and codes for the summary tests.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A context where Here is AA and held by seat 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static TurnSummaryContext Context() => new(new SeatId(1), [new SeatId(1), new SeatId(2), new SeatId(3)], owner => owner.Seat is { } seat ? "Side " + seat.Number : "Neutral", id => "Unit " + id, new Dictionary<HexCell, string> { [Here] = "AA" }, _ => Owner.Of(new SeatId(2)));

    /// <summary>Makes a view where seat 2 is out.</summary>
    /// <remarks>
    /// <para>Purpose: Knockout notices compare two views.</para>
    /// <para>When to use: By the knockout tests.</para>
    /// <para>Expected outcome: The map, the view before, and the view after.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reasons">The reasons seat 2 is out.</param>
    private (GameMap Map, MatchView Before, MatchView After) Views(params SeatOutReason[] reasons)
    {
        GameMap map = _maps.Map("western_europe");
        MatchView before = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai, SeatKind.Ai), 1);
        MatchView after = before with { Seats = [.. before.Seats.Select(seat => seat.Id.Number == 2 ? seat with { Knockout = new SeatKnockout(3, new SeatId(3), [.. reasons]) } : seat)] };
        return (map, before, after);
    }

    /// <summary>A side that lost hexes reads who took them, with you for the viewer.</summary>
    /// <remarks>
    /// <para>Purpose: The reference writes You lost 3 hexes to you and Blue, with the viewer first in the list.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The subject and the list use the right forms and the right plural.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HexSentencesNameWhoTookTheHexes()
    {
        Owner one = Owner.Of(new SeatId(1));
        Owner two = Owner.Of(new SeatId(2));
        Owner three = Owner.Of(new SeatId(3));
        ImmutableDictionary<Owner, ImmutableArray<ReportLine>> lines = HexChangeLines.Of([new(two, one), new(two, three), new(two, three), new(one, null), new(one, one)], new SeatId(1), [new SeatId(1), new SeatId(2), new SeatId(3)], owner => "Side " + owner.Seat!.Value.Number);
        Assert.Equal("Side 2 lost 3 hexes to you and Side 3.", Assert.Single(lines[two]).Text);
        Assert.False(lines.ContainsKey(one));
        lines = HexChangeLines.Of([new(one, two)], new SeatId(1), [new SeatId(1), new SeatId(2)], _ => "Side 2");
        Assert.Equal("You lost 1 hex to Side 2.", Assert.Single(lines[one]).Text);
    }

    /// <summary>A hex sentence marks the other sides as Side runs with their seats.</summary>
    /// <remarks>
    /// <para>Purpose: The reference puts a numbered flag before an opponent's name in a hex sentence, and none before you.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The loser and the other taker are Side runs, and you is plain.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HexSentencesCarryTheSeatsOfOtherSides()
    {
        Owner one = Owner.Of(new SeatId(1));
        Owner two = Owner.Of(new SeatId(2));
        Owner three = Owner.Of(new SeatId(3));
        ImmutableDictionary<Owner, ImmutableArray<ReportLine>> lines = HexChangeLines.Of([new(two, one), new(two, three)], new SeatId(1), [new SeatId(1), new SeatId(2), new SeatId(3)], owner => "Side " + owner.Seat!.Value.Number);
        ReportRun[] sides = [.. Assert.Single(lines[two]).Runs.Where(run => run.Kind == ReportRunKind.Side)];
        Assert.Equal([new SeatId(2), new SeatId(3)], sides.Select(run => run.Seat!.Value));
        Assert.DoesNotContain(Assert.Single(lines[two]).Runs, run => run.Text == "you" && run.Kind == ReportRunKind.Side);
    }

    /// <summary>The Updates lines list deployments, fortifications, credits, hires, deserters and unfilled hires in order.</summary>
    /// <remarks>
    /// <para>Purpose: The reference words each in the singular for one and the plural for more.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Each line reads as written, and nothing is listed for zero.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void UpdatesListWhatTheTurnDid()
    {
        ProductionReport production = new(new SeatId(1), ImmutableSortedDictionary<UnitType, int>.Empty.Add(UnitType.Armor, 1).Add(UnitType.Infantry, 2), [UnitType.Naval, UnitType.Infantry], 1, 20, []);
        TurnReport report = Quiet() with { Production = production, Hired = 3, HiresUnfilled = 1, Deserted = [new UnitId(new SideCode(SeatKind.Ai, 1), UnitType.Infantry, 1)] };
        string[] lines = [.. UpdateLines.Primary(report, true).Select(line => line.Text)];
        Assert.Equal(["1 armor and 2 infantry units deployed", "1 city cell fortified.", "20 credits added to the treasury.", "3 mercenaries hired.", "1 unit deserted for lack of pay.", "1 hire order could not be filled, so it was not charged.", "Maximum human infantry and naval units deployed."], lines);
        Assert.DoesNotContain(UpdateLines.Primary(report, false), line => line.Text.StartsWith("Maximum", StringComparison.Ordinal));
    }

    /// <summary>Paused queues make one sentence for each set of reasons.</summary>
    /// <remarks>
    /// <para>Purpose: The reference writes Queues paused at AA and BB for several and Queue paused at for one.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The nouns and the reason lists read as written.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PausedQueuesAreGroupedByTheirReasons()
    {
        var codes = new Dictionary<HexCell, string> { [Here] = "AA" };
        ImmutableArray<ReportLine> one = UpdateLines.Pauses([new QueuePause(Here, [QueuePauseReason.Occupation, QueuePauseReason.UnitCap])], codes);
        Assert.Equal("Queue paused at AA: occupying units or fortifications required and unit cap reached.", Assert.Single(one).Text);
        ImmutableArray<ReportLine> unknown = UpdateLines.Pauses([new QueuePause(Here, [QueuePauseReason.UnitCap]), new QueuePause(HexCell.TryParse("831f8dfffffffff")!.Value, [QueuePauseReason.UnitCap])], codes);
        Assert.Equal("Queues paused at AA and an unidentified hex: unit cap reached.", Assert.Single(unknown).Text);
    }

    /// <summary>A turn that changed nothing has no summary.</summary>
    /// <remarks>
    /// <para>Purpose: The reference shows no toast for a quiet turn.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATurnThatChangedNothingGivesNoReport()
    {
        Assert.Null(TurnSummary.Build(Quiet(), Context()));
    }

    /// <summary>A turn with only production has one section, Updates.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing was lost, so there are no side sections.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: One section titled Updates with the deployed line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATurnWithOnlyUpdatesGivesJustUpdates()
    {
        TurnReport report = Quiet() with { Production = NoProduction() with { CreditsAdded = 1 } };
        ReportText summary = TurnSummary.Build(report, Context())!;
        ReportSection section = Assert.Single(summary.Sections);
        Assert.Equal("Updates", section.Title);
        Assert.Equal("1 credit added to the treasury.", Assert.Single(section.Lines).Text);
    }

    /// <summary>A summary puts a side cause lines, then its strike, fortification and hex sentences, then Updates.</summary>
    /// <remarks>
    /// <para>Purpose: The order of the reference Reports tab.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The viewer section holds the cause line, then the hex line, and Updates ends with the unseen battles sentence and the strike on a hex nobody holds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASummaryOrdersLossesStrikesHexesThenUpdates()
    {
        UnitLoss loss = new(new UnitId(new SideCode(SeatKind.Ai, 1), UnitType.Infantry, 1), Owner.Of(new SeatId(1)), Here, LossCause.Melee, null);
        TurnReport report = Quiet() with
        {
         Lost = [new LostHex(Here, Owner.Of(new SeatId(2)))],
         Combat = new CombatReport
         {
          OwnLosses = [loss],
          Fortifications = [new FortificationReport(Here, Owner.Of(new SeatId(1)), 2, 0)],
          MissileStrikes = [new MissileStrikeReport(Owner.Of(new SeatId(3)), Here, 0, 0, 0, 1)],
         },
        };
        TurnSummaryContext context = Context() with { UnseenBattles = "Combat took place outside your vision." };
        ReportText summary = TurnSummary.Build(report, context with { ControllerOf = _ => null })!;
        ReportSection mine = summary.Sections[0];
        Assert.Equal("Your Losses", mine.Title);
        Assert.Equal(["Melee attack: Unit " + loss.Unit, "Fortifications in AA absorbed 2 hits.", "You lost 1 hex to Side 2."], mine.Lines.Select(line => line.Text));
        ReportSection updates = summary.Sections[^1];
        Assert.Equal("Updates", updates.Title);
        Assert.Equal(["Missile strike in AA destroyed 1 fortification.", "Combat took place outside your vision."], updates.Lines.Select(line => line.Text));
    }

    /// <summary>A knockout notice names the side, the reason, and what happens to its land and units.</summary>
    /// <remarks>
    /// <para>Purpose: The reference writes the home control reason with the share and who holds the most.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The sentences come in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AKnockoutNoticeReadsAsTheReferenceWritesIt()
    {
        (GameMap map, MatchView before, MatchView after) = Views(SeatOutReason.NoCityHexes, SeatOutReason.HomeControl);
        string notice = Assert.Single(KnockoutNotices.Between(map, before, after, _ => 4));
        string name = AgentWars.Presentation.Board.SideNames.Of(map, after.Seats.First(seat => seat.Id.Number == 2));
        string by = AgentWars.Presentation.Board.SideNames.Of(map, after.Seats.First(seat => seat.Id.Number == 3));
        Assert.Equal($"{name} is out of the match. Other sides and Neutral hold {Math.Round(map.Profile.HomeLossShare * 100, MidpointRounding.AwayFromZero)}% of its home's cities, {by} the most. It holds no city hexes. Its land is now neutral and its cities stop building. Its last 4 units hold their hexes as neutral garrisons and fire on any unit in range.", notice);
    }

    /// <summary>A notice comes once, and the first view announces nothing.</summary>
    /// <remarks>
    /// <para>Purpose: A side that was out in the previous view is not announced again.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No notice for a repeated view or a first view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANoticeComesOnceAndNotWithoutAPreviousView()
    {
        (GameMap map, MatchView before, MatchView after) = Views(SeatOutReason.HomeCitiesDestroyed);
        Assert.Single(KnockoutNotices.Between(map, before, after, _ => 0));
        Assert.Empty(KnockoutNotices.Between(map, after, after, _ => 0));
        Assert.Empty(KnockoutNotices.Between(map, null, after, _ => 0));
        string notice = KnockoutNotices.Between(map, before, after, _ => 0)[0];
        Assert.EndsWith("Its home has no cities left. Its land is now neutral and its cities stop building.", notice, StringComparison.Ordinal);
    }

    /// <summary>Two seats out in one turn get two notices, in seat order.</summary>
    /// <remarks>
    /// <para>Purpose: Each knockout is announced.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Two notices.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TwoSeatsOutInOneTurnGetTwoNotices()
    {
        (GameMap map, MatchView before, MatchView after) = Views(SeatOutReason.NoCityHexes);
        after = after with { Seats = [.. after.Seats.Select(seat => seat.Id.Number == 3 ? seat with { Knockout = new SeatKnockout(3, null, [SeatOutReason.NoCityHexes]) } : seat)] };
        ImmutableArray<string> notices = KnockoutNotices.Between(map, before, after, _ => 0);
        Assert.Equal(2, notices.Length);
        Assert.All(notices, notice => Assert.Contains("is out of the match.", notice, StringComparison.Ordinal));
    }

    /// <summary>Another human's knockout names that side, and only the viewer's own reads "You".</summary>
    /// <remarks>
    /// <para>Purpose: With several humans, the reference's test of the victim's kind would tell seat 1 that it is out when seat 2 is.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Seat 1 reads seat 2's name, and seat 2 reads "You are out of the match."</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyTheViewersOwnKnockoutReadsYou()
    {
        GameMap map = _maps.Map("western_europe");
        MatchState start = OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Human, SeatKind.Ai);
        foreach (int viewer in new[] { 1, 2 })
        {
            MatchView before = OpeningMatch.ViewOf(map, start, viewer);
            MatchView after = before with { Seats = [.. before.Seats.Select(seat => seat.Id.Number == 2 ? seat with { Knockout = new SeatKnockout(3, null, [SeatOutReason.NoCityHexes]) } : seat)] };
            string notice = Assert.Single(KnockoutNotices.Between(map, before, after, _ => 0));
            string name = AgentWars.Presentation.Board.SideNames.Of(map, after.Seats.First(seat => seat.Id.Number == 2));
            Assert.StartsWith(viewer == 2 ? "You are out of the match." : $"{name} is out of the match.", notice, StringComparison.Ordinal);
        }
    }

    /// <summary>The units a battle destroyed read in their owner's section, and a report with only that line still shows.</summary>
    [Fact]
    public void UnitsDestroyedInABattleReadInTheirOwnersSectionAndAloneStillShow()
    {
        TurnSummaryContext context = Context() with { DestroyedInBattle = [(Owner.Of(new SeatId(1)), "Unit A destroyed in battle."), (Owner.Of(new SeatId(2)), "Unit B destroyed in battle.")] };

        ReportText summary = TurnSummary.Build(Quiet(), context)!;

        Assert.Equal(["Your Losses", "Side 2 Losses"], summary.Sections.Select(section => section.Title));
        Assert.Equal("Unit A destroyed in battle.", Assert.Single(summary.Sections[0].Lines).Text);
        Assert.Null(TurnSummary.Build(Quiet(), Context()));
    }
}
