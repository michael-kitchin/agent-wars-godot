using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Relations;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Charts;
using AgentWars.Presentation.Relations;

namespace AgentWars.Presentation.Tests.Charts;

/// <summary>Tests the agreement strip rules and words.</summary>
/// <remarks>
/// <para>Purpose: Ported case by case from the reference's agreementStrip.test.ts and agreementStripText.test.ts. Seat 1 is the human, seats 2 to 4 are the AI sides, and seat 3 may be knocked out. The reference keeps attacks by pair of sides, and the port keeps them for each agreement, so an attack on another side is an attack on another agreement.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AgreementStripTests
{
    /// <summary>The human seat.</summary>
    /// <remarks>
    /// <para>Purpose: Seat 1, a counterpart that an AI side can agree with.</para>
    /// <para>When to use: By the cases that count agreements with a human.</para>
    /// <para>Expected outcome: Seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId Human = new(1);

    /// <summary>The first AI side, whose row most cases read.</summary>
    /// <remarks>
    /// <para>Purpose: Seat 2, the keeper of most agreements, as in the reference's tests.</para>
    /// <para>When to use: By the cases and as the default row of <see cref="ActiveCounts"/>.</para>
    /// <para>Expected outcome: Seat 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId Opponent = new(2);

    /// <summary>The second AI side, which some cases knock out.</summary>
    /// <remarks>
    /// <para>Purpose: Seat 3, the counterpart of most agreements.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: Seat 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId Opponent2 = new(3);

    /// <summary>The third AI side.</summary>
    /// <remarks>
    /// <para>Purpose: Seat 4, a second counterpart, and the counterpart of the tooltip items.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: Seat 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId Opponent3 = new(4);

    /// <summary>Makes one version of an agreement, kept with plain terms.</summary>
    /// <remarks>
    /// <para>Purpose: The cases vary only the turn, status and end turn of a version.</para>
    /// <para>When to use: Inside the versions of <see cref="Entry"/>.</para>
    /// <para>Expected outcome: A version with the intent keep and the terms hold the line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The agreement id.</param>
    /// <param name="turn">The turn of the version.</param>
    /// <param name="status">The status.</param>
    /// <param name="endTurn">The turn the agreement ends.</param>
    private static AgreementVersion Version(int id, int turn, AgreementStatus status, int endTurn) =>
        new(id, turn, status, endTurn, new AgreementIntention(AgreementIntent.Keep, string.Empty)) { Terms = "hold the line" };

    /// <summary>Makes an agreement with its versions and no verdicts or attacks.</summary>
    /// <remarks>
    /// <para>Purpose: Starts the agreement at the turn of its first version.</para>
    /// <para>When to use: For each agreement a case puts in a snapshot. A case adds verdicts or attacks with <c>with</c>.</para>
    /// <para>Expected outcome: The history entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The agreement id.</param>
    /// <param name="seat">The side that keeps the record.</param>
    /// <param name="counterpart">The other side.</param>
    /// <param name="versions">The versions, the first of which gives the start turn.</param>
    /// <param name="kind">The kind of agreement.</param>
    private static AgreementHistoryEntry Entry(int id, SeatId seat, SeatId counterpart, ImmutableArray<AgreementVersion> versions, AgreementKind kind = AgreementKind.NonAggression) =>
        new(new AgreementEntry(id, seat, counterpart, kind, versions[0].TurnNumber), versions, [], []);

    /// <summary>Makes a snapshot of six turns with one human and three AI sides and the given agreements.</summary>
    /// <remarks>
    /// <para>Purpose: The strip rules read only the seats, the turns and the agreements.</para>
    /// <para>When to use: By every strip case.</para>
    /// <para>Expected outcome: A snapshot whose last turn is 7.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="agreements">The agreements.</param>
    /// <param name="outTurnOfOpponent2">The turn seat 3 was knocked out, or null when it is still in.</param>
    private static ChartsSnapshot Snapshot(ImmutableArray<AgreementHistoryEntry> agreements, int? outTurnOfOpponent2 = null) => new(
        [.. ChartsTestData.Seats("HAAA").Select(seat => seat.Seat == Opponent2 ? seat with { OutTurn = outTurnOfOpponent2 } : seat)],
        [.. Enumerable.Range(1, 6).Select(turn => new ChartTurn(turn, [], [], [], false, []))],
        7,
        agreements);

    /// <summary>Reads the active count of each cell of one row of the strip.</summary>
    /// <remarks>
    /// <para>Purpose: Most reference cases compare these counts only.</para>
    /// <para>When to use: By the counting cases.</para>
    /// <para>Expected outcome: One count per turn of the snapshot.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="snapshot">The snapshot.</param>
    /// <param name="filter">The filter, or null for all agreements.</param>
    /// <param name="seat">The keeper of the row, or null for seat 2.</param>
    private static int[] ActiveCounts(ChartsSnapshot snapshot, AgreementStripFilter? filter = null, SeatId? seat = null) =>
        [.. AgreementStripRules.Build(snapshot, filter ?? AgreementStripFilter.All, text => text).Rows.First(row => row.Keeper == (seat ?? Opponent)).Cells.Select(cell => cell.ActiveCount)];

    /// <summary>Builds the strip with every agreement and reads one keeper's row.</summary>
    /// <remarks>
    /// <para>Purpose: The cases that check the breached and mismatched flags read whole cells.</para>
    /// <para>When to use: By those cases.</para>
    /// <para>Expected outcome: The keeper's row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="snapshot">The snapshot.</param>
    /// <param name="seat">The keeper of the row.</param>
    private static AgreementStripRow RowOf(ChartsSnapshot snapshot, SeatId seat) =>
        AgreementStripRules.Build(snapshot, AgreementStripFilter.All, text => text).Rows.First(row => row.Keeper == seat);

    /// <summary>Reference: an active agreement counts from its record turn to its end turn.</summary>
    /// <remarks>
    /// <para>Purpose: The span of an agreement.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: 0, 1, 1, 1, 0, 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnActiveAgreementCountsFromItsRecordTurnToItsEndTurn() =>
        Assert.Equal([0, 1, 1, 1, 0, 0], ActiveCounts(Snapshot([Entry(1, Opponent, Opponent2, [Version(1, 2, AgreementStatus.Active, 4)])])));

    /// <summary>Reference: a later version that breaks the agreement removes it from that turn on.</summary>
    /// <remarks>
    /// <para>Purpose: A broken agreement leaves the strip.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: 0, 1, 0, 0, 0, 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALaterVersionThatBreaksTheAgreementRemovesItFromThatTurnOn() =>
        Assert.Equal([0, 1, 0, 0, 0, 0], ActiveCounts(Snapshot([Entry(1, Opponent, Opponent2, [Version(1, 2, AgreementStatus.Active, 6), Version(1, 3, AgreementStatus.BrokenByMe, 6)])])));

    /// <summary>Reference: a proposal is counted apart and is never breached.</summary>
    /// <remarks>
    /// <para>Purpose: Proposals.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: One proposed, no breach, no mismatch.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AProposalIsCountedApartAndIsNeverBreached()
    {
        ChartsSnapshot snapshot = Snapshot([Entry(1, Opponent, Opponent2, [Version(1, 2, AgreementStatus.Proposed, 6)]) with { Attacks = [new AgreementAttack(1, 3, 2)] }]);

        AgreementCell cell = AgreementStripRules.Build(snapshot, AgreementStripFilter.All, text => text).Rows[0].Cells[2];

        Assert.Equal((0, 1, false, false), (cell.ActiveCount, cell.ProposedCount, cell.Breached, cell.Mismatched));
    }

    /// <summary>Reference: an agreement lapses after the turn its counterpart is knocked out.</summary>
    /// <remarks>
    /// <para>Purpose: A knocked-out counterpart.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: 1, 1, 1, 1, 0, 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAgreementLapsesAfterTheTurnItsCounterpartIsKnockedOut() =>
        Assert.Equal([1, 1, 1, 1, 0, 0], ActiveCounts(Snapshot([Entry(1, Opponent, Opponent2, [Version(1, 1, AgreementStatus.Active, 6)])], 4)));

    /// <summary>Reference: a knocked-out keeper shows nothing afterwards and its partner is not marked unmatched.</summary>
    /// <remarks>
    /// <para>Purpose: A knocked-out keeper.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: 1, 1, 1, 1, 0, 0 and no mismatch.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AKnockedOutKeeperShowsNoAgreementsAfterItsOutTurn()
    {
        ChartsSnapshot snapshot = Snapshot([Entry(1, Opponent2, Opponent3, [Version(1, 1, AgreementStatus.Active, 6)]), Entry(2, Opponent3, Opponent2, [Version(2, 1, AgreementStatus.Active, 6)])], 4);

        Assert.Equal([1, 1, 1, 1, 0, 0], ActiveCounts(snapshot, null, Opponent2));
        Assert.All(RowOf(snapshot, Opponent2).Cells, cell => Assert.False(cell.Mismatched));
    }

    /// <summary>Reference: an attack on the counterpart breaches that turn only, and an attack on another side does not.</summary>
    /// <remarks>
    /// <para>Purpose: Attack breaches.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A breach in turn 3 only, with 2 units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAttackOnTheCounterpartBreachesThatTurnOnly()
    {
        ChartsSnapshot snapshot = Snapshot(
        [
            Entry(1, Opponent, Opponent2, [Version(1, 1, AgreementStatus.Active, 6)]) with { Attacks = [new AgreementAttack(1, 3, 2)] },
            Entry(2, Opponent, Opponent3, [Version(2, 1, AgreementStatus.Active, 6)]),
        ]);

        AgreementCell[] cells = [.. RowOf(snapshot, Opponent).Cells];

        Assert.Equal([false, false, true, false, false, false], cells.Select(cell => cell.Breached));
        Assert.Equal(2, cells[2].Items[0].UnitsDestroyedByAttack);
    }

    /// <summary>Reference: a break decision breaches that turn, a keep does not, and the newest decision carries forward.</summary>
    /// <remarks>
    /// <para>Purpose: Decisions.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A breach in turn 3 only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABreakDecisionBreachesThatTurnAndTheNewestDecisionCarriesForward()
    {
        ChartsSnapshot snapshot = Snapshot([Entry(1, Opponent, Opponent2, [Version(1, 1, AgreementStatus.Active, 6)]) with { Verdicts = [new AgreementVerdict(1, 2, AgreementDecision.Keep, string.Empty), new AgreementVerdict(1, 3, AgreementDecision.Break, "betrayed")] }]);

        AgreementCell[] cells = [.. RowOf(snapshot, Opponent).Cells];

        Assert.Equal([false, false, true, false, false, false], cells.Select(cell => cell.Breached));
        Assert.Equal(3, cells[4].Items[0].LatestDecision!.TurnNumber);
        Assert.Equal(AgreementDecision.Keep, cells[1].Items[0].LatestDecision!.Decision);
    }

    /// <summary>Reference: the kind filter limits cells and the with filter limits cells and removes that row.</summary>
    /// <remarks>
    /// <para>Purpose: Filters.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The counts and rows of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheKindFilterLimitsCellsAndTheWithFilterLimitsCellsAndRemovesThatRow()
    {
        ChartsSnapshot snapshot = Snapshot(
        [
            Entry(1, Opponent, Opponent2, [Version(1, 1, AgreementStatus.Active, 6)]),
            Entry(2, Opponent, Opponent3, [Version(2, 1, AgreementStatus.Active, 6)], AgreementKind.CeasefireInPlace),
        ]);
        var withTwo = new AgreementStripFilter(null, Opponent2);

        Assert.Equal([2, 2, 2, 2, 2, 2], ActiveCounts(snapshot));
        Assert.Equal([1, 1, 1, 1, 1, 1], ActiveCounts(snapshot, new AgreementStripFilter(AgreementKind.CeasefireInPlace, null)));
        Assert.Equal([1, 1, 1, 1, 1, 1], ActiveCounts(snapshot, withTwo));
        Assert.Equal([Opponent, Opponent3], AgreementStripRules.Build(snapshot, withTwo, text => text).Rows.Select(row => row.Keeper));
    }

    /// <summary>Reference: the human seat never has a row.</summary>
    /// <remarks>
    /// <para>Purpose: Rows are AI sides.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Seats 2 to 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheHumanSeatNeverHasARow() =>
        Assert.Equal([Opponent, Opponent2, Opponent3], AgreementStripRules.Build(Snapshot([]), AgreementStripFilter.All, text => text).Rows.Select(row => row.Keeper));

    /// <summary>Reference: the counterpart record is a match, none, or not applicable.</summary>
    /// <remarks>
    /// <para>Purpose: The counterpart's record.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The records of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCounterpartRecordIsAMatchNoneOrNotApplicable()
    {
        ChartsSnapshot snapshot = Snapshot(
        [
            Entry(1, Opponent, Opponent2, [Version(1, 1, AgreementStatus.Active, 6)]),
            Entry(2, Opponent2, Opponent, [Version(2, 3, AgreementStatus.Proposed, 6)]),
            Entry(3, Opponent, Opponent3, [Version(3, 1, AgreementStatus.Active, 6)]),
            Entry(4, Opponent3, Opponent, [Version(4, 1, AgreementStatus.Active, 6)], AgreementKind.JointAction),
            Entry(5, Opponent, Human, [Version(5, 1, AgreementStatus.Active, 6)]),
        ]);
        AgreementCell[] cells = [.. RowOf(snapshot, Opponent).Cells];
        CounterpartRecord Record(int turnIndex, int id) => cells[turnIndex].Items.First(item => item.Id == id).CounterpartRecord;

        Assert.Equal(CounterpartRecordKind.None, Record(0, 1).Kind);
        Assert.Equal(new CounterpartRecord(CounterpartRecordKind.Match, 2, AgreementStanding.Proposed), Record(2, 1));
        Assert.Equal(CounterpartRecordKind.None, Record(2, 3).Kind);
        Assert.Equal(CounterpartRecordKind.NotApplicable, Record(2, 5).Kind);
    }

    /// <summary>Reference: only an active unmatched item marks a mismatch, and items list active before proposed.</summary>
    /// <remarks>
    /// <para>Purpose: Mismatch and order.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Items 2, 3, 1 and a mismatch only with an active unmatched one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyAnActiveUnmatchedItemMarksAMismatchAndItemsListActiveBeforeProposed()
    {
        ChartsSnapshot snapshot = Snapshot(
        [
            Entry(1, Opponent, Opponent2, [Version(1, 1, AgreementStatus.Proposed, 6)]),
            Entry(2, Opponent, Opponent3, [Version(2, 1, AgreementStatus.Active, 6)]),
            Entry(3, Opponent, Human, [Version(3, 1, AgreementStatus.Active, 6)]),
        ]);
        AgreementCell cell = RowOf(snapshot, Opponent).Cells[0];

        Assert.True(cell.Mismatched);
        Assert.Equal([2, 3, 1], cell.Items.Select(item => item.Id));
        Assert.False(RowOf(Snapshot([Entry(1, Opponent, Opponent2, [Version(1, 1, AgreementStatus.Proposed, 6)])]), Opponent).Cells[0].Mismatched);
    }

    /// <summary>Reference: labels show active, proposed and breach, and the short label drops the proposals.</summary>
    /// <remarks>
    /// <para>Purpose: Cell labels.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The labels of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LabelsShowActiveProposedAndBreachAndTheShortLabelDropsTheProposals()
    {
        Assert.Equal(string.Empty, AgreementStripText.CellLabel(Cell(0, 0, false)));
        Assert.Equal(string.Empty, AgreementStripText.CellShortLabel(Cell(0, 0, false)));
        Assert.Equal("2", AgreementStripText.CellLabel(Cell(2, 0, false)));
        Assert.Equal("2+1", AgreementStripText.CellLabel(Cell(2, 1, false)));
        Assert.Equal("2+1!", AgreementStripText.CellLabel(Cell(2, 1, true)));
        Assert.Equal("2!", AgreementStripText.CellShortLabel(Cell(2, 1, true)));
    }

    /// <summary>Makes a cell with the given counts and breach and no items.</summary>
    /// <remarks>
    /// <para>Purpose: The label cases need only the counts and the breach.</para>
    /// <para>When to use: By the cell label case.</para>
    /// <para>Expected outcome: A cell that is not mismatched.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="active">The active agreements.</param>
    /// <param name="proposed">The proposed agreements.</param>
    /// <param name="breached">Whether an agreement was breached.</param>
    private static AgreementCell Cell(int active, int proposed, bool breached) => new(active, proposed, breached, false, []);

    /// <summary>Makes an active, opportunistic non-aggression item with Opponent3 from turn 3 to 8.</summary>
    /// <remarks>
    /// <para>Purpose: The base item of the tooltip cases, with no zone, decision, breach or counterpart record. A case changes what it tests with <c>with</c>.</para>
    /// <para>When to use: Inside <see cref="Tip"/>.</para>
    /// <para>Expected outcome: The item.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The agreement id.</param>
    private static AgreementCellItem Item(int id = 7) => new()
    {
        Id = id,
        Counterpart = Opponent3,
        Against = null,
        Kind = AgreementKind.NonAggression,
        StartTurn = 3,
        EndTurn = 8,
        Standing = AgreementStanding.Active,
        Intent = AgreementIntent.Opportunistic,
        Terms = "no fire between GPT 6.2 Sol and us",
        ZoneCodes = [],
        LatestDecision = null,
        UnitsDestroyedByAttack = 0,
        DecidedBreakThisTurn = false,
        Breached = false,
        CounterpartRecord = new CounterpartRecord(CounterpartRecordKind.NotApplicable, null, null),
    };

    /// <summary>Names a seat as the tooltip cases of the reference do.</summary>
    /// <remarks>
    /// <para>Purpose: The tooltip wording is compared with the reference's, names included.</para>
    /// <para>When to use: As the name lookup of <see cref="Tip"/>.</para>
    /// <para>Expected outcome: Sonnet 5.5, DS 4.1 Flash, GPT 6.2 Sol, or side for any other seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    private static string Name(SeatId seat) => seat.Number switch { 2 => "Sonnet 5.5", 3 => "DS 4.1 Flash", 4 => "GPT 6.2 Sol", _ => "side" };

    /// <summary>Builds the tooltip of seat 2's cell at turn 7 with the given items.</summary>
    /// <remarks>
    /// <para>Purpose: The text lookup replaces the code a3 with GPT 6.2 Sol, as the reference's tests do, so a reason's codes are shown as names.</para>
    /// <para>When to use: By the tooltip cases.</para>
    /// <para>Expected outcome: The tooltip's heading and lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="items">The cell's items, all counted as active.</param>
    private static AgreementTooltip Tip(params AgreementCellItem[] items) =>
        AgreementStripText.Tooltip(Opponent, 7, new AgreementCell(items.Length, 0, false, false, [.. items]), Name, text => text.Replace("a3", "GPT 6.2 Sol", StringComparison.Ordinal));

    /// <summary>Reference: an empty cell has the heading and the no-match line.</summary>
    /// <remarks>
    /// <para>Purpose: The empty tooltip.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The heading and one plain line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEmptyCellHasTheHeadingAndTheNoMatchLine()
    {
        AgreementTooltip tip = Tip();

        Assert.Equal("Sonnet 5.5 (turn 7)", tip.Heading);
        Assert.Equal(new AgreementTooltipLine("No matching agreements.", null, false, false), Assert.Single(tip.Lines));
    }

    /// <summary>Reference: an item head has a lead-in and names kind, side, turns, standing and intent.</summary>
    /// <remarks>
    /// <para>Purpose: The head line.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The head and the terms bullet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnItemHeadHasALeadInAndNamesKindSideTurnsStandingAndIntent()
    {
        ImmutableArray<AgreementTooltipLine> lines = Tip(Item()).Lines;

        Assert.Equal("Agreement #7:", lines[0].Lead);
        Assert.Equal("Non-aggression with GPT 6.2 Sol, turns 3 to 8, active, intent: opportunistic", lines[0].Text);
        Assert.Equal([true, false], lines.Select(line => line.Emphasis));
        Assert.Equal("Terms: no fire between GPT 6.2 Sol and us", lines[1].Text);
    }

    /// <summary>Reference: every line under a head is a bullet, and the head and the no-match line are not.</summary>
    /// <remarks>
    /// <para>Purpose: Bullets.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: head, four bullets, head, bullet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryLineUnderAHeadIsABullet()
    {
        ImmutableArray<AgreementTooltipLine> lines = Tip(Item() with { ZoneCodes = ["CI"], LatestDecision = new AgreementVerdict(7, 5, AgreementDecision.Keep, string.Empty), CounterpartRecord = new CounterpartRecord(CounterpartRecordKind.None, null, null) }, Item(8)).Lines;

        Assert.Equal(["head", "bullet", "bullet", "bullet", "bullet", "head", "bullet"], lines.Select(line => line.Lead is not null ? "head" : line.Bullet ? "bullet" : "plain"));
    }

    /// <summary>Reference: a joint action names its target and a zone lists its codes.</summary>
    /// <remarks>
    /// <para>Purpose: Against and zone.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The head ends with the target, and the zone line lists the codes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AJointActionNamesItsTargetAndAZoneListsItsCodes()
    {
        ImmutableArray<AgreementTooltipLine> lines = Tip(Item() with { Kind = AgreementKind.JointAction, Against = Opponent2, ZoneCodes = ["CI", "CJ"] }).Lines;

        Assert.EndsWith(", against DS 4.1 Flash", lines[0].Text, StringComparison.Ordinal);
        Assert.Contains(lines, line => line.Text == "Zone: CI, CJ");
    }

    /// <summary>Reference: a decision line has a reason only when there is one.</summary>
    /// <remarks>
    /// <para>Purpose: The decision line.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The two lines of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADecisionLineHasAReasonOnlyWhenThereIsOne()
    {
        Assert.Contains(Tip(Item() with { LatestDecision = new AgreementVerdict(7, 5, AgreementDecision.Break, "a3 struck first") }).Lines, line => line.Text == "Decision on turn 5: break: GPT 6.2 Sol struck first");
        Assert.Contains(Tip(Item() with { LatestDecision = new AgreementVerdict(7, 5, AgreementDecision.Keep, string.Empty) }).Lines, line => line.Text == "Decision on turn 5: keep");
    }

    /// <summary>Reference: a breach line joins its parts and says unit or units.</summary>
    /// <remarks>
    /// <para>Purpose: The breach line.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The two lines of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABreachLineJoinsItsPartsAndSaysUnitOrUnits()
    {
        Assert.Contains(Tip(Item() with { Breached = true, UnitsDestroyedByAttack = 2, DecidedBreakThisTurn = true }).Lines, line => line.Text == "Breach this turn: destroyed 2 units of GPT 6.2 Sol by attack and decided to break it");
        Assert.Contains(Tip(Item() with { Breached = true, UnitsDestroyedByAttack = 1 }).Lines, line => line.Text == "Breach this turn: destroyed 1 unit of GPT 6.2 Sol by attack");
    }

    /// <summary>Reference: the counterpart line says match or none, and a human counterpart adds none.</summary>
    /// <remarks>
    /// <para>Purpose: The counterpart line.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The lines of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCounterpartLineSaysMatchOrNoneAndAHumanAddsNone()
    {
        Assert.Contains(Tip(Item() with { CounterpartRecord = new CounterpartRecord(CounterpartRecordKind.Match, 4, AgreementStanding.Proposed) }).Lines, line => line.Text == "GPT 6.2 Sol records it as #4 (proposed)");
        Assert.Contains(Tip(Item() with { CounterpartRecord = new CounterpartRecord(CounterpartRecordKind.None, null, null) }).Lines, line => line.Text == "GPT 6.2 Sol records no matching agreement");
        Assert.Equal(2, Tip(Item()).Lines.Length);
    }
}
