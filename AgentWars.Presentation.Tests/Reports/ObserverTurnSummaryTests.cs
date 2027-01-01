using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Presentation.Reports;

namespace AgentWars.Presentation.Tests.Reports;

/// <summary>Checks the turn summary of an observer of every side and the sentence about unseen battles.</summary>
/// <remarks>
/// <para>Purpose: Electron sums up a whole turn for an all-AI match, and tells a player where it did not see a fight.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: A loss that two reports list counts once, and the sentence is Electron s.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ObserverTurnSummaryTests
{
    /// <summary>A hex that the sample reports take place on.</summary>
    private static readonly HexCell Here = HexCell.TryParse("831f9dfffffffff")!.Value;

    /// <summary>Makes a turn report with nothing in it.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the tests a seat that did and suffered nothing.</para>
    /// <para>When to use: By the tests here.</para>
    /// <para>Expected outcome: A report for the seat with empty production and combat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat number.</param>
    private static TurnReport Quiet(int seat) => new(new SeatId(seat), new ProductionReport(new SeatId(seat), ImmutableSortedDictionary<UnitType, int>.Empty, [], 0, 0, []), 0, 0, 0, [], [], []);

    /// <summary>Makes the context of a two-seat match.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the summary the seats and the names it needs.</para>
    /// <para>When to use: By the tests here.</para>
    /// <para>Expected outcome: A context for seats 1 and 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static TurnSummaryContext Context() => new(null, [new SeatId(1), new SeatId(2)], owner => owner.Seat is { } seat ? "Side " + seat.Number : "Neutral", id => "Unit " + id, new Dictionary<HexCell, string> { [Here] = "AA" }, _ => null);

    /// <summary>Makes the loss of one unit.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the tests a unit that was destroyed.</para>
    /// <para>When to use: By the tests here.</para>
    /// <para>Expected outcome: A loss of the numbered unit of the seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat number.</param>
    /// <param name="number">The unit's number.</param>
    private static UnitLoss Loss(int seat, int number) => new(new UnitId(new SideCode(SeatKind.Ai, seat), UnitType.Infantry, number), Owner.Of(new SeatId(seat)), Here, LossCause.Melee, null);

    /// <summary>The loser lists a loss as its own and the other seats list it as an enemy loss.</summary>
    /// <remarks>
    /// <para>Purpose: The merged summary must not say that one unit died twice.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: One loss line, and a missile that two reports both list stays one line too.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ALossInTwoReportsCountsOnce()
    {
        UnitLoss loss = Loss(1, 1);
        var strike = new MissileStrikeReport(Owner.Of(new SeatId(2)), Here, 0, 0, 0, 1);
        TurnReport first = Quiet(1) with { Combat = new CombatReport { OwnLosses = [loss], MissileStrikes = [strike] } };
        TurnReport second = Quiet(2) with { Combat = new CombatReport { EnemyLosses = [loss], MissileStrikes = [strike] } };

        ReportText summary = ObserverTurnSummary.Build([first, second], Context())!;

        Assert.Single(summary.Sections.SelectMany(section => section.Lines), line => line.Text.StartsWith("Melee attack", StringComparison.Ordinal));
        Assert.Single(summary.Sections.SelectMany(section => section.Lines), line => line.Text.StartsWith("Missile strike", StringComparison.Ordinal));
        await Task.CompletedTask;
    }

    /// <summary>Units that several seats deployed are added up in one line.</summary>
    /// <remarks>
    /// <para>Purpose: Electron sums the whole map.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Three units deployed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ABuildOfEverySideIsAddedUp()
    {
        ProductionReport one = Quiet(1).Production with { Built = ImmutableSortedDictionary<UnitType, int>.Empty.Add(UnitType.Infantry, 2) };
        ProductionReport two = Quiet(2).Production with { Built = ImmutableSortedDictionary<UnitType, int>.Empty.Add(UnitType.Infantry, 1) };

        ReportText summary = ObserverTurnSummary.Build([Quiet(1) with { Production = one }, Quiet(2) with { Production = two }], Context())!;

        Assert.Equal("3 infantry units deployed", Assert.Single(Assert.Single(summary.Sections).Lines).Text);
        await Task.CompletedTask;
    }

    /// <summary>An empty list of reports gives no summary.</summary>
    /// <remarks>
    /// <para>Purpose: There is nothing to say before the first turn.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task NoReportsGiveNoSummary()
    {
        Assert.Null(ObserverTurnSummary.Build([], Context()));
        await Task.CompletedTask;
    }

    /// <summary>Several continents are sorted and joined.</summary>
    /// <remarks>
    /// <para>Purpose: It is Electron s sentence.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Unknown battle observed in Africa, Europe.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheUnseenBattleSentenceNamesTheContinentsSorted()
    {
        Assert.Equal("Unknown battle observed in Africa, Europe.", UnknownBattleSentence.Of(["Europe", "Africa", " Europe "]));
        await Task.CompletedTask;
    }

    /// <summary>A fight on a hex with no continent has the other sentence.</summary>
    /// <remarks>
    /// <para>Purpose: Electron says an unidentified continent.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The unidentified-continent sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnEmptyNameReadsAsAnUnidentifiedContinent()
    {
        Assert.Equal("Unknown battle observed in an unidentified continent.", UnknownBattleSentence.Of([""]));
        await Task.CompletedTask;
    }

    /// <summary>An empty list gives no sentence.</summary>
    /// <remarks>
    /// <para>Purpose: A turn with no unseen fight says nothing.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task NoUnseenFightGivesNoSentence()
    {
        Assert.Null(UnknownBattleSentence.Of([]));
        await Task.CompletedTask;
    }

    /// <summary>The unseen battle line closes the Updates section of a player summary.</summary>
    /// <remarks>
    /// <para>Purpose: Electron puts it after the deployments and caps.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The last line of Updates.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheSentenceIsTheLastUpdateLine()
    {
        TurnReport report = Quiet(1) with { Production = Quiet(1).Production with { CreditsAdded = 1 } };
        TurnSummaryContext context = Context() with { Viewer = new SeatId(1), UnseenBattles = UnknownBattleSentence.Of(["Asia"]) };

        ReportText summary = TurnSummary.Build(report, context)!;

        Assert.Equal("Unknown battle observed in Asia.", summary.Sections[^1].Lines[^1].Text);
        await Task.CompletedTask;
    }

    /// <summary>Each side's damage lands under its own title, once, although both reports hold both rows.</summary>
    [Fact]
    public void TwoSidesDamageLandsUnderTwoTitles()
    {
        UnitDamage first = Hit(1, 1);
        UnitDamage second = Hit(2, 2);
        TurnReport one = Quiet(1) with { Combat = new CombatReport { OwnDamage = [first], EnemyDamage = [second] } };
        TurnReport two = Quiet(2) with { Combat = new CombatReport { OwnDamage = [second], EnemyDamage = [first] } };

        ReportText summary = ObserverTurnSummary.Build([one, two], Context())!;

        Assert.Equal(["Side 1 Losses", "Side 2 Losses"], summary.Sections.Select(section => section.Title));
        Assert.All(summary.Sections, section => Assert.Single(section.Lines, line => line.Text.StartsWith("Damaged: ", StringComparison.Ordinal)));
    }

    /// <summary>Makes a hit on one unit.</summary>
    private static UnitDamage Hit(int seat, int number) => new(new UnitId(new SideCode(SeatKind.Ai, seat), UnitType.Armor, number), Owner.Of(new SeatId(seat)), Here, LossCause.Melee, null);
}
