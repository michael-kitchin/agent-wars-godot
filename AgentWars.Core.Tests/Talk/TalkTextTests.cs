using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Geometry;
using AgentWars.Core.Losses;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Talk;
using AgentWars.Core.Tests.Diplomacy;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Talk;

/// <summary>Ports the text tests of the reference's agreement lines, limit text, hold fire text, pact contact lines and agreement evidence.</summary>
/// <remarks>
/// <para>Purpose: Pins the words and the layout of the parts of the diplomacy prompts that other tests only see inside a whole prompt.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every case passes. The shot counts of a battle's last beat are not ported, because the port has no tactical battles.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TalkTextTests
{
    /// <summary>The agreement that most cases change.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>view</c> helper.</para>
    /// <para>When to use: By the agreement line cases.</para>
    /// <para>Expected outcome: An active non-aggression agreement from turn 3 to 8, with a decision and evidence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static AgreementView View() => new(7, new SeatId(4), "a4", "Southern France", AgreementKind.NonAggression, "No strikes or crossings on the Alpine frontier.")
    {
        StartTurn = 3,
        EndTurn = 8,
        Standing = AgreementStanding.Active,
        Intent = AgreementIntent.Opportunistic,
        Decision = AgreementDecision.Keep,
        DecisionTurn = 5,
        DecisionReason = "Still useful.",
        Evidence = "Record, turns 3 to 5: no losses either way.",
    };

    /// <summary>No views print None.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case "no views print None".</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The text "- None.".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoViewsPrintNone() => Assert.Equal("- None.", AgreementLines.Format([]));

    /// <summary>An active agreement prints exactly as the prompt documents show it.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The line and the evidence line, equal as text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnActiveAgreementPrintsAsDocumented() =>
        Assert.Equal(
            "- Agreement 7 with Southern France (a4): non_aggression, turns 3 to 8, active. Your intent: opportunistic. Terms: \"No strikes or crossings on the Alpine frontier.\" Your decision on turn 5: keep, \"Still useful.\"\n  Record, turns 3 to 5: no losses either way.",
            AgreementLines.Format([View()]));

    /// <summary>Each standing prints its text, and a closed agreement names the turn it closed.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the two cases about standings.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The text of every standing, with and without a closing turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachStandingPrintsItsText()
    {
        (AgreementStanding Standing, string Text)[] plain =
        [
            (AgreementStanding.Proposed, "turns 3 to 8, proposed."),
            (AgreementStanding.Expired, "turns 3 to 8, expired after turn 8."),
            (AgreementStanding.Lapsed, "turns 3 to 8, lapsed because a4 is out of the match."),
            (AgreementStanding.Ended, "turns 3 to 8, ended."),
            (AgreementStanding.BrokenByThem, "turns 3 to 8, broken by a4."),
            (AgreementStanding.BrokenByMe, "turns 3 to 8, broken by you."),
        ];
        Assert.All(plain, row => Assert.Contains(row.Text, AgreementLines.Format([View() with { Standing = row.Standing, Evidence = null }]), StringComparison.Ordinal));
        (AgreementStanding Standing, string Text)[] closed =
        [
            (AgreementStanding.Ended, "turns 3 to 8, ended on turn 4."),
            (AgreementStanding.BrokenByThem, "turns 3 to 8, broken by a4 on turn 4."),
            (AgreementStanding.BrokenByMe, "turns 3 to 8, broken by you on turn 4."),
        ];
        Assert.All(closed, row => Assert.Contains(row.Text, AgreementLines.Format([View() with { Standing = row.Standing, ClosedTurn = 4, Evidence = null }]), StringComparison.Ordinal));
    }

    /// <summary>The zone and the third side print in order, quotes are softened, and a missing reason ends the decision.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The sentence of the reference, in one line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ZoneAndAgainstPrintInOrder()
    {
        string line = AgreementLines.Format([View() with { Terms = "Keep \"out\" of D4.", ZoneCodes = ["D4", "DO"], AgainstCode = "a2", AgainstLabel = "Northern France", Decision = AgreementDecision.Break, DecisionTurn = 6, DecisionReason = string.Empty, Evidence = null }]);
        Assert.Contains("Terms: \"Keep 'out' of D4.\" Zone: D4, DO. Against: Northern France (a2). Your decision on turn 6: break.", line, StringComparison.Ordinal);
        Assert.DoesNotContain('\n', line);
    }

    /// <summary>An agreement that the game ended says why.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One sentence for each cause.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAgreementTheGameEndedSaysWhy()
    {
        Assert.Contains("ended by the game on turn 9 because the match no longer allows it.", AgreementLines.Format([View() with { Standing = AgreementStanding.Ended, ClosedTurn = 9, GameCloseCause = AgreementCloseCause.NotAllowed, Evidence = null }]), StringComparison.Ordinal);
        Assert.Contains("ended by the game on turn 9 because a newer agreement with this side replaced it.", AgreementLines.Format([View() with { Standing = AgreementStanding.Ended, ClosedTurn = 9, GameCloseCause = AgreementCloseCause.Replaced, Evidence = null }]), StringComparison.Ordinal);
    }

    /// <summary>The seats and sides of the limit cases.</summary>
    private static readonly SeatId First = new(1);

    /// <summary>The second seat of the limit cases.</summary>
    private static readonly SeatId South = new(2);

    /// <summary>The third seat of the limit cases.</summary>
    private static readonly SeatId North = new(3);

    /// <summary>The three sides that the limit cases name.</summary>
    private static readonly AgreementLimitSide[] Sides = [new(First, "France", "h1"), new(South, "Southern France", "a2"), new(North, "British Isles", "a3")];

    /// <summary>The note that the limit cases use.</summary>
    private static readonly AgreementLimitNote Note = new(North, 12, [new NotRecordedAgreement(NotRecordedCause.OverLimit, AgreementKind.NonAggression, First, 1), new NotRecordedAgreement(NotRecordedCause.KindUnavailable, AgreementKind.CeasefireInPlace, North, 0)]);

    /// <summary>Builds the two limit rows of the cases.</summary>
    /// <remarks>
    /// <para>Purpose: Each case changes only whether a kind keeps one agreement per side.</para>
    /// <para>When to use: By the limit cases.</para>
    /// <para>Expected outcome: A full non-aggression row held with the second seat, and an unused joint action row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="onePerSidePacts">Whether non-aggression keeps one agreement per side.</param>
    private static AgreementLimitRow[] Rows(bool onePerSidePacts = false) =>
    [
        new(AgreementKind.NonAggression, 1, [South], 0, onePerSidePacts),
        new(AgreementKind.JointAction, 3, [], 3, false),
    ];

    /// <summary>The limit text counts the other sides and lists one row for each kind.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first two limit cases: the count in the plural and the singular, the table, the closing sentence, and a partner outside the list.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The sentences and rows of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheLimitTextCountsTheOtherSides()
    {
        string text = AgreementLimitText.Format(Rows(), Sides, null);
        Assert.StartsWith("### Agreement limits\nYou have 3 other sides in this match: France (h1), Southern France (a2), British Isles (a3).\n", text, StringComparison.Ordinal);
        Assert.Contains("| Kind | Sides allowed at one time | Sides you hold it with now | More sides you may add |", text, StringComparison.Ordinal);
        Assert.Contains("| non_aggression | 1 | a2 | 0 |\n| joint_action | 3 | none | 3 |", text, StringComparison.Ordinal);
        Assert.EndsWith("These are the only kinds of agreement you can record. With any one side you may hold at most 5 proposed or active agreements of all kinds together.", text, StringComparison.Ordinal);
        Assert.DoesNotContain("### Not recorded", text, StringComparison.Ordinal);
        string one = AgreementLimitText.Format(Rows(), [Sides[0]], null);
        Assert.Contains("You have 1 other side in this match: France (h1).", one, StringComparison.Ordinal);
        Assert.Contains("| non_aggression | 1 | none | 0 |", one, StringComparison.Ordinal);
    }

    /// <summary>Each dropped entry gets a bullet, and an unavailable kind is not named.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third and fourth limit cases: the two bullets, the plural cap and an entry for a side that left.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The bullets of the reference, and none for a side that is not listed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachDroppedEntryGetsABullet()
    {
        string[] bullets = AgreementLimitText.Format(Rows(), Sides, Note).Split("### Not recorded in your last diplomacy step\n")[1].Split('\n');
        Assert.Equal(
            [
                "- Turn 12: non_aggression with France (h1) was not recorded. You may hold non_aggression with at most 1 side at one time.",
                "- Turn 12: an agreement with British Isles (a3) was not recorded, because its kind cannot be used in this match.",
            ],
            bullets);
        var plural = new AgreementLimitNote(First, 4, [new NotRecordedAgreement(NotRecordedCause.OverLimit, AgreementKind.JointAction, South, 2)]);
        Assert.Contains("You may hold joint_action with at most 2 sides at one time.", AgreementLimitText.Format(Rows(), Sides, plural), StringComparison.Ordinal);
        Assert.DoesNotContain("### Not recorded", AgreementLimitText.Format(Rows(), [Sides[0]], plural), StringComparison.Ordinal);
    }

    /// <summary>The one agreement per side paragraph and the at-limit paragraph sit where the reference puts them.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fifth to seventh limit cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The per-side paragraph names only the kinds that keep one agreement and comes before the dropped list. The at-limit lines come after the table and before the closing sentence. Rows with room add no such paragraph.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheParagraphsSitWhereTheReferencePutsThem()
    {
        Assert.DoesNotContain("One agreement per side", AgreementLimitText.Format(Rows(), Sides, Note), StringComparison.Ordinal);
        string[] lines = AgreementLimitText.Format(Rows(true), Sides, Note).Split('\n');
        int paragraph = Array.IndexOf(lines, "One agreement per side applies to non_aggression: when you record a newer one with a side, the game ends the older one.");
        Assert.NotEqual(-1, paragraph);
        Assert.Equal(string.Empty, lines[paragraph - 1]);
        Assert.True(paragraph < Array.IndexOf(lines, "### Not recorded in your last diplomacy step"));

        string[] plain = AgreementLimitText.Format(Rows(), Sides, null).Split('\n');
        int heading = Array.IndexOf(plain, "At their limit now:");
        Assert.NotEqual(-1, heading);
        Assert.Equal("- non_aggression: you hold it with as many sides as allowed. To make it with another side, end one you hold in the same reply.", plain[heading + 1]);
        Assert.DoesNotContain(plain, line => line.StartsWith("- joint_action", StringComparison.Ordinal));
        Assert.Equal(string.Empty, plain[heading - 1]);
        Assert.Equal(string.Empty, plain[heading + 2]);
        Assert.StartsWith("These are the only kinds", plain[heading + 3], StringComparison.Ordinal);
        Assert.True(Array.LastIndexOf(plain, "| joint_action | 3 | none | 3 |") < heading);
        AgreementLimitRow[] open = [new(AgreementKind.JointAction, 3, [], 3, false)];
        Assert.DoesNotContain("At their limit now", AgreementLimitText.Format(open, Sides, null), StringComparison.Ordinal);
    }

    /// <summary>The layout has one blank line around each part and short lines.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the last limit case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A blank line before the table, after its last row and before the dropped list. No blank line at either end, no three newlines in a row and no line longer than 400 characters.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheLimitLayoutHasOneBlankLineAroundEachPart()
    {
        string text = AgreementLimitText.Format(Rows(true), Sides, Note);
        string[] lines = text.Split('\n');
        Assert.Equal("### Agreement limits", lines[0]);
        Assert.StartsWith("You have", lines[1], StringComparison.Ordinal);
        int header = Array.FindIndex(lines, line => line.StartsWith("| Kind |", StringComparison.Ordinal));
        Assert.Equal(string.Empty, lines[header - 1]);
        int lastRow = Array.FindLastIndex(lines, line => line.StartsWith('|'));
        Assert.Equal(string.Empty, lines[lastRow + 1]);
        int dropped = Array.IndexOf(lines, "### Not recorded in your last diplomacy step");
        Assert.Equal(string.Empty, lines[dropped - 1]);
        Assert.StartsWith("- Turn", lines[dropped + 1], StringComparison.Ordinal);
        Assert.False(text.StartsWith('\n') || text.EndsWith('\n'));
        Assert.DoesNotContain("\n\n\n", text, StringComparison.Ordinal);
        Assert.All(lines, line => Assert.True(line.Length <= 400, line));
    }

    /// <summary>The hold fire text follows the cases of the reference.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the five cases of the hold fire text, except the line of shots counted in a battle's last beat.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An empty list has no text. One side prints one line. Two sides keep their order. An attack since the listing adds a line with no trailing newline.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheHoldFireTextFollowsTheReference()
    {
        const string Tail = "They still return fire, and an attack you order against a listed side still fires. Change the list with \"holdAutomaticFireAgainst\" in your orders reply.";
        var iberia = new HoldFireSide("Iberia", "a2", null);
        Assert.Null(HoldFireText.Build([]));
        Assert.Equal($"Holding automatic fire: your units do not fire on their own at Iberia (a2). {Tail}", HoldFireText.Build([iberia]));
        Assert.Equal($"Holding automatic fire: your units do not fire on their own at France (h1), Iberia (a2). {Tail}", HoldFireText.Build([new HoldFireSide("France", "h1", null), iberia]));
        string text = HoldFireText.Build([new HoldFireSide("France", "h1", 7), iberia]) ?? string.Empty;
        Assert.Equal(["France (h1) is on this list, and the game's record shows its ranged, air, or missile attacks destroyed units of yours since you listed it, last on turn 7."], text.Split('\n').Skip(1));
        Assert.False(text.EndsWith('\n'));
    }

    /// <summary>Gives the units of a match of three seats, with the units of the other seats moved onto the hexes of the first seat.</summary>
    /// <remarks>
    /// <para>Purpose: Builds shared hexes without writing out a unit.</para>
    /// <para>When to use: By the pact contact cases.</para>
    /// <para>Expected outcome: The first two units of seat 1, and one unit each of seats 2 and 3 on the first of those hexes. A second unit of seat 2 stands on the second hex, aboard a carrier when asked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="embarked">Whether the second unit of seat 2 is aboard a carrier.</param>
    private static (MatchUnit[] Units, HexCell[] Cells) Shared(bool embarked)
    {
        MatchState state = DiplomacyMatches.Match(SeatKind.Ai, SeatKind.Ai, SeatKind.Ai);
        MatchUnit[] own = [.. state.Units.Where(unit => unit.Owner.Seat == new SeatId(1)).GroupBy(unit => unit.Cell).Select(group => group.First()).Take(2)];
        MatchUnit[] partner = [.. state.Units.Where(unit => unit.Owner.Seat == new SeatId(2)).Take(2)];
        MatchUnit stranger = state.Units.First(unit => unit.Owner.Seat == new SeatId(3));
        MatchUnit second = partner[1] with { Cell = own[1].Cell, Carrier = embarked ? own[0].Id : null };
        MatchUnit[] units = [.. own, partner[0] with { Cell = own[0].Cell }, second, stranger with { Cell = own[0].Cell }];
        return (units, [.. own.Select(unit => unit.Cell).OrderBy(cell => cell.ToString(), StringComparer.Ordinal)]);
    }

    /// <summary>A hex with a unit of the seat and a unit of a partner is reported, in string order.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first three pact contact cases: the order of the hexes, a stranger and an embarked unit.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Only the partner's shared hexes show, sorted by their H3 text. A carried unit shares nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASharedHexIsReportedForThePartnerInStringOrder()
    {
        SeatId partner = new(2);
        (MatchUnit[] units, HexCell[] cells) = Shared(false);
        var result = PactContactLines.SharedHexes(new SeatId(1), [partner], units);
        Assert.Equal(partner, Assert.Single(result).Partner);
        Assert.Equal(cells, result[0].Hexes);
        Assert.Empty(PactContactLines.SharedHexes(new SeatId(1), [new SeatId(4)], units));
        (MatchUnit[] carried, _) = Shared(true);
        var narrower = PactContactLines.SharedHexes(new SeatId(1), [partner], carried);
        Assert.Single(Assert.Single(narrower).Hexes);
        Assert.Equal(new SeatId(3), Assert.Single(PactContactLines.SharedHexes(new SeatId(1), [new SeatId(3)], units)).Partner);
    }

    /// <summary>Nothing shared gives no text, and one partner prints the heading and one line.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fourth and fifth pact contact cases: no shared hex, a hex with no code and the layout of one partner.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Null for nothing or a hex with no code alone. Otherwise the heading and a line that leaves out the hex with no code.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnePartnerPrintsTheHeadingAndOneLine()
    {
        HexCell[] cells = [.. StoredStates.Map("western_europe").Hexes.Keys.Order().Take(3)];
        string? Code(HexCell cell) => cell == cells[1] ? null : cell == cells[0] ? "H1" : "H2";
        SeatId partner = new(2);
        Assert.Null(PactContactLines.Format([], _ => "Iberia (a2)", Code));
        Assert.Null(PactContactLines.Format([(partner, [cells[1]])], _ => "Iberia (a2)", Code));
        Assert.Equal(
            "Contact with sides you have an active agreement with:\n- Iberia (a2): your units and theirs are both in H1, H2. Units in the same hex fight at the end of every turn until one side leaves.",
            PactContactLines.Format([(partner, [cells[0], cells[1], cells[2]])], _ => "Iberia (a2)", Code));
    }

    /// <summary>A long list stops at six codes and counts the rest.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the last pact contact case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Six codes and "and 2 more" for eight hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALongListStopsAtSixCodes()
    {
        HexCell[] cells = [.. StoredStates.Map("western_europe").Hexes.Keys.Order().Take(8)];
        string? text = PactContactLines.Format([(new SeatId(2), cells)], _ => "Iberia (a2)", cell => $"H{Array.IndexOf(cells, cell) + 1}");
        Assert.Contains("both in H1, H2, H3, H4, H5, H6 and 2 more.", text, StringComparison.Ordinal);
    }

    /// <summary>With no turn at or after the start, the evidence is the no-turn sentence, and a loss before the start is not counted.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the two agreement evidence cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The sentence for no turn, or for only an earlier turn. A loss after the start shows as one unit destroyed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheEvidenceCountsOnlyTurnsFromTheStart()
    {
        MatchState state = DiplomacyMatches.Match(SeatKind.Ai, SeatKind.Ai);
        MatchSeat own = state.Seats[0];
        MatchSeat other = state.Seats[1];
        LostUnit Lost(string id) => new(UnitType.Infantry, id, null, new LossAttribution(Owner.Of(own.Id), null, [Owner.Of(other.Id)], []));
        CombatRecordTurn Turn(int number, params LostUnit[] ranged) => new(number, PlayerLossSummary.Empty with { Ranged = [.. ranged] }, PlayerLossSummary.Empty, []);
        const string Empty = "No turn has resolved since this agreement began.";
        Assert.Equal(Empty, AgreementEvidence.Format(own, other, 5, []));
        Assert.Equal(Empty, AgreementEvidence.Format(own, other, 5, [Turn(4, Lost("a"))]));
        string text = AgreementEvidence.Format(own, other, 5, [Turn(4, Lost("old"), Lost("old2")), Turn(6, Lost("new"))]);
        Assert.StartsWith("Record, turn", text, StringComparison.Ordinal);
        Assert.Contains("destroyed 1 of your units", text, StringComparison.Ordinal);
    }
}
