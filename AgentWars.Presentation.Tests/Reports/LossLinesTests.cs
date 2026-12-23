using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Losses;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Text;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Presentation.Reports;

namespace AgentWars.Presentation.Tests.Reports;

/// <summary>Checks the loss, strike and fortification lines of a turn report.</summary>
/// <remarks>
/// <para>Purpose: The lines port the reference summaries and sections of a turn.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Sentences, order and grouping read as the reference reads them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LossLinesTests
{
    /// <summary>A hex for the tests.</summary>
    private static readonly HexCell Here = HexCell.TryParse("831f9dfffffffff")!.Value;

    /// <summary>Another hex for the tests.</summary>
    private static readonly HexCell There = HexCell.TryParse("831f8dfffffffff")!.Value;

    /// <summary>Makes a loss.</summary>
    /// <remarks>
    /// <para>Purpose: Every test needs losses.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A loss of a unit of a side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The side, or 0 for Neutral.</param>
    /// <param name="type">The unit type.</param>
    /// <param name="number">The unit number.</param>
    /// <param name="cause">The cause.</param>
    private static UnitLoss Loss(int seat, UnitType type, int number, LossCause cause) =>
        new(new UnitId(new SideCode(SeatKind.Ai, Math.Max(1, seat)), type, number), seat == 0 ? Owner.Neutral : Owner.Of(new SeatId(seat)), Here, cause, null);

    /// <summary>Gives a unit a name.</summary>
    /// <remarks>
    /// <para>Purpose: The tests name units by number.</para>
    /// <para>When to use: As the name lookup.</para>
    /// <para>Expected outcome: A name such as Unit 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The unit.</param>
    private static string Name(UnitId id) => "Unit " + id.ToString();

    /// <summary>Each loss cause lands in the reference bucket.</summary>
    /// <remarks>
    /// <para>Purpose: Anti-air fire is return fire, and follow-on losses are other losses.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The buckets match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CausesFollowTheReferenceBuckets()
    {
        Assert.Equal(LossBucket.Ranged, LossLines.Bucket(LossCause.RangedAttack));
        Assert.Equal(LossBucket.ReturnFire, LossLines.Bucket(LossCause.AntiAir));
        Assert.Equal(LossBucket.ReturnFire, LossLines.Bucket(LossCause.ReturnFire));
        Assert.Equal(LossBucket.MissileStrike, LossLines.Bucket(LossCause.Missile));
        Assert.Equal(LossBucket.AirStrike, LossLines.Bucket(LossCause.AirStrike));
        Assert.Equal(LossBucket.Melee, LossLines.Bucket(LossCause.Melee));
        Assert.Equal(LossBucket.Other, LossLines.Bucket(LossCause.CarrierLost));
        Assert.Equal(LossBucket.Other, LossLines.Bucket(LossCause.FerryFailed));
    }

    /// <summary>One lost unit reads as one cause line.</summary>
    /// <remarks>
    /// <para>Purpose: The reference writes the cause label, a colon and the unit name.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A line with a unit run.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OneUnitReadsAsItsNameUnderItsCause()
    {
        UnitLoss loss = Loss(1, UnitType.Infantry, 1, LossCause.RangedAttack);
        PlayerLossSummary summary = LossLines.Summaries([loss], Name)[Owner.Of(new SeatId(1))];
        ReportLine line = Assert.Single(LossLines.CauseLines(summary));
        Assert.Equal("Ranged attack: " + Name(loss.Unit), line.Text);
        Assert.Contains(line.Runs, run => run.Kind == ReportRunKind.Unit && run.Unit == loss.Unit);
    }

    /// <summary>More than three losses of a type collapse into a group.</summary>
    /// <remarks>
    /// <para>Purpose: The reference lists up to three by name and then counts.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Four infantry read as 4x Infantry, and two armor stay named.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MoreThanThreeOfATypeCollapseIntoAGroup()
    {
        UnitLoss[] losses = [.. Enumerable.Range(1, 4).Select(number => Loss(1, UnitType.Infantry, number, LossCause.Melee)), Loss(1, UnitType.Armor, 1, LossCause.Melee), Loss(1, UnitType.Armor, 2, LossCause.Melee)];
        PlayerLossSummary summary = LossLines.Summaries(losses, Name)[Owner.Of(new SeatId(1))];
        ReportLine line = Assert.Single(LossLines.CauseLines(summary));
        Assert.EndsWith(", 4x Infantry", line.Text, StringComparison.Ordinal);
        Assert.StartsWith("Melee attack: " + Name(losses[4].Unit) + ", " + Name(losses[5].Unit), line.Text, StringComparison.Ordinal);
        Assert.Contains(line.Runs, run => run.Kind == ReportRunKind.Group && run.Type == UnitType.Infantry);
    }

    /// <summary>Several causes make one line each, in the reference order.</summary>
    /// <remarks>
    /// <para>Purpose: Ranged, melee, return fire, air strike, missile strike, then other.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The labels come in that order, and a unit counts once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SeveralCausesMakeSeveralLinesInTheReferenceOrder()
    {
        UnitLoss[] losses =
        [
         Loss(1, UnitType.Infantry, 1, LossCause.Missile),
         Loss(1, UnitType.Armor, 1, LossCause.RangedAttack),
         Loss(1, UnitType.Air, 1, LossCause.AntiAir),
         Loss(1, UnitType.Armor, 1, LossCause.Melee),
         Loss(1, UnitType.Naval, 1, LossCause.CarrierLost),
        ];
        PlayerLossSummary summary = LossLines.Summaries(losses, Name)[Owner.Of(new SeatId(1))];
        string[] labels = [.. LossLines.CauseLines(summary).Select(line => line.Text[..line.Text.IndexOf(':')])];
        Assert.Equal(["Ranged attack", "Return fire", "Missile strike", "Other losses"], labels);
    }

    /// <summary>Sections put the viewer first, other sides in seat order, and Neutral last.</summary>
    /// <remarks>
    /// <para>Purpose: The reference titles them Your Losses, the side name and Neutral Losses.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Six sides and Neutral come out in order with the right titles.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SectionsPutTheViewerFirstAndNeutralLast()
    {
        List<UnitLoss> losses = [Loss(0, UnitType.Infantry, 9, LossCause.Melee)];
        losses.AddRange(Enumerable.Range(1, 6).Reverse().Select(seat => Loss(seat, UnitType.Infantry, seat, LossCause.Melee)));
        ImmutableArray<SeatId> order = [.. Enumerable.Range(1, 6).Select(seat => new SeatId(seat))];
        ImmutableArray<ReportSection> sections = TurnLossSections.Build(LossLines.Summaries(losses, Name), new SeatId(3), order, owner => "Side " + owner.Seat!.Value.Number, ImmutableDictionary<Owner, ImmutableArray<ReportLine>>.Empty);
        Assert.Equal(["Your Losses", "Side 1 Losses", "Side 2 Losses", "Side 4 Losses", "Side 5 Losses", "Side 6 Losses", "Neutral Losses"], sections.Select(section => section.Title));
    }

    /// <summary>An observer sees every side under its own name.</summary>
    /// <remarks>
    /// <para>Purpose: There is no viewer to call you.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No section is titled Your Losses.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnObserverHasNoYourLossesSection()
    {
        ImmutableArray<ReportSection> sections = TurnLossSections.Build(LossLines.Summaries([Loss(1, UnitType.Infantry, 1, LossCause.Melee)], Name), null, [new SeatId(1)], _ => "Red", ImmutableDictionary<Owner, ImmutableArray<ReportLine>>.Empty);
        Assert.Equal("Red Losses", Assert.Single(sections).Title);
    }

    /// <summary>A side with only strike lines still gets a section, after its cause lines.</summary>
    /// <remarks>
    /// <para>Purpose: The reference opens a section for any side with a line.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The extra line is last.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ExtraLinesFollowTheCauseLinesAndKeepASectionAlive()
    {
        Owner red = Owner.Of(new SeatId(1));
        var extra = new Dictionary<Owner, ImmutableArray<ReportLine>> { [red] = [ReportLine.Of("Fortifications in AA absorbed 1 hit.")] };
        ImmutableArray<ReportSection> sections = TurnLossSections.Build(LossLines.Summaries([], Name), new SeatId(1), [new SeatId(1)], _ => "Red", extra);
        Assert.Equal("Fortifications in AA absorbed 1 hit.", Assert.Single(Assert.Single(sections).Lines).Text);
    }

    /// <summary>A missile sentence adds up what the strikes destroyed.</summary>
    /// <remarks>
    /// <para>Purpose: The reference counts city cells, airports, seaports and fortifications, and the squadrons lost.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The sentence reads as the reference writes it, in the singular and the plural.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMissileStrikeSentenceAddsUpWhatWasDestroyed()
    {
        var codes = new Dictionary<HexCell, string> { [Here] = "BB", [There] = "AA" };
        Owner red = Owner.Of(new SeatId(1));
        var one = new MissileStrikeReport(Owner.Of(new SeatId(2)), Here, 1, 1, 0, 0);
        (Owner? who, ReportLine line) = Assert.Single(StrikeLines.Missiles([one], [Loss(1, UnitType.Air, 1, LossCause.Missile)], _ => red, codes));
        Assert.Equal(red, who);
        Assert.Equal("Missile strike in BB destroyed 1 city cell and 1 airport; 1 squadron lost.", line.Text);
        var two = new MissileStrikeReport(Owner.Of(new SeatId(2)), There, 2, 0, 0, 3);
        (_, ReportLine both) = Assert.Single(StrikeLines.Missiles([one, two], [], _ => red, codes));
        Assert.Equal("Missile strikes in AA and BB destroyed 3 city cells, 1 airport, and 3 fortifications.", both.Text);
        (_, ReportLine none) = Assert.Single(StrikeLines.Missiles([new MissileStrikeReport(red, Here, 0, 0, 0, 0)], [], _ => red, new Dictionary<HexCell, string>()));
        Assert.Equal("Missile strike in an unidentified hex destroyed nothing.", none.Text);
    }

    /// <summary>Strikes on different sides hexes make separate sentences.</summary>
    /// <remarks>
    /// <para>Purpose: The reference groups by the controller of the target.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: One line for each controller.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MissileSentencesAreGroupedByWhoHeldTheTarget()
    {
        var codes = new Dictionary<HexCell, string> { [Here] = "BB", [There] = "AA" };
        Owner red = Owner.Of(new SeatId(1));
        Owner blue = Owner.Of(new SeatId(2));
        var one = new MissileStrikeReport(Owner.Of(new SeatId(3)), Here, 1, 0, 0, 0);
        var two = new MissileStrikeReport(Owner.Of(new SeatId(3)), There, 1, 0, 0, 0);
        ImmutableArray<(Owner? Controller, ReportLine Line)> lines = StrikeLines.Missiles([one, two], [], cell => cell == Here ? red : blue, codes);
        Assert.Equal([red, blue], lines.Select(entry => entry.Controller));
    }

    /// <summary>Fortification hits are summed for each controller.</summary>
    /// <remarks>
    /// <para>Purpose: The reference writes Fortifications in the hexes absorbed N hits, and skips hexes with none.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: One sentence with the hit total in the right number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FortificationHitsAreSummedForEachController()
    {
        var codes = new Dictionary<HexCell, string> { [Here] = "BB", [There] = "AA" };
        Owner red = Owner.Of(new SeatId(1));
        ImmutableArray<(Owner? Controller, ReportLine Line)> lines = StrikeLines.Fortifications([new FortificationReport(Here, red, 1, 2), new FortificationReport(There, red, 0, 4)], codes);
        Assert.Equal("Fortifications in BB absorbed 1 hit.", Assert.Single(lines).Line.Text);
        lines = StrikeLines.Fortifications([new FortificationReport(Here, red, 1, 2), new FortificationReport(There, red, 2, 4)], codes);
        Assert.Equal("Fortifications in AA and BB absorbed 3 hits.", Assert.Single(lines).Line.Text);
        Assert.Empty(StrikeLines.Fortifications([new FortificationReport(Here, red, 0, 2)], codes));
    }

    /// <summary>Hex lists sort the codes and put an unknown hex last.</summary>
    /// <remarks>
    /// <para>Purpose: The reference sorts by code unit and adds an unidentified hex.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Codes sorted once each, then the unknown phrase.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HexListsAreSortedAndNameTheUnknownLast()
    {
        Assert.Equal("AA, BB, and an unidentified hex", ProseList.Hexes(["BB", "AA", "BB", null]));
        Assert.Equal("AA", ProseList.Hexes(["AA"]));
        Assert.Equal(string.Empty, ProseList.Hexes([]));
        Assert.Equal("A, B, and C", ProseList.WithSerialComma(["A", "B", "C"]));
    }
}
