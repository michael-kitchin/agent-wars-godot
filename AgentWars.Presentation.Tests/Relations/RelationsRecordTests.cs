using AgentWars.Core.Campaigns;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Relations;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Relations;

namespace AgentWars.Presentation.Tests.Relations;

/// <summary>Tests the client's store of agreements, stances and postures.</summary>
/// <remarks>
/// <para>Purpose: Checks that updates merge by key whatever their order, that a restart empties the store, and that the store answers what the charts ask.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RelationsRecordTests
{
    /// <summary>A history with every kind of record.</summary>
    /// <remarks>
    /// <para>Purpose: The records of the cases below.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: Two agreements, with versions, a verdict and an attack, three stances and three postures.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static RelationsHistory Sample() => new RelationsHistory
    {
        Stances = [new StanceEntry(new SeatId(2), new SeatId(1), 1, Stance.Wary, 1) { Trust = 1, Threat = 3 }, new StanceEntry(new SeatId(2), new SeatId(1), 3, Stance.Hostile, 3), new StanceEntry(new SeatId(3), new SeatId(2), 2, Stance.Friendly, 2)],
        Agreements = [new AgreementEntry(1, new SeatId(2), new SeatId(3), AgreementKind.NonAggression, 1), new AgreementEntry(2, new SeatId(3), new SeatId(4), AgreementKind.JointAction, 2) { Against = new SeatId(2) }],
        Versions = [new AgreementVersion(1, 1, AgreementStatus.Active, 7, new AgreementIntention(AgreementIntent.Keep, "Quiet.")) { Terms = "No strikes." }, new AgreementVersion(1, 4, AgreementStatus.BrokenByThem, 7, new AgreementIntention(AgreementIntent.PlanToBreak, "They struck.")), new AgreementVersion(2, 2, AgreementStatus.Proposed, 8, new AgreementIntention(AgreementIntent.Opportunistic, "A chance."))],
        Verdicts = [new AgreementVerdict(1, 4, AgreementDecision.Break, "They struck first.")],
        Attacks = [new AgreementAttack(1, 4, 3)],
        Postures = [new PostureEntry(new SeatId(2), 1, Posture.Overland, false, false), new PostureEntry(new SeatId(2), 2, Posture.Maritime, true, true), new PostureEntry(new SeatId(3), 2, Posture.Blitz, true, false)],
    }.Sorted();

    /// <summary>Two halves of a history, applied in either order, and one record changed.</summary>
    /// <remarks>
    /// <para>Purpose: Records replace earlier ones with the same key, so updates of different records can come in any order.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Both orders give the same agreements and versions, and the record that arrives last replaces an earlier one with its key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUpdateMergesByKeyAndTheLaterRecordWins()
    {
        RelationsHistory whole = Sample();
        RelationsHistory first = new() { Stances = whole.Stances, Versions = whole.Versions, Postures = whole.Postures };
        RelationsHistory second = new() { Agreements = whole.Agreements, Verdicts = whole.Verdicts, Attacks = whole.Attacks };
        var changed = new RelationsHistory { Postures = [new PostureEntry(new SeatId(2), 2, Posture.Strangle, true, false)] };

        RelationsRecord forward = RelationsRecord.Empty.Apply(true, first).Apply(false, second).Apply(false, changed);
        RelationsRecord backward = RelationsRecord.Empty.Apply(true, second).Apply(false, changed).Apply(false, first);

        Assert.Equal(forward.History.Agreements, backward.History.Agreements);
        Assert.Equal(forward.History.Versions, backward.History.Versions);
        Assert.Equal(forward.PosturesAt(2).Select(entry => (entry.Seat.Number, entry.Posture)), [(2, Posture.Strangle), (3, Posture.Blitz)]);
        Assert.Equal(backward.PosturesAt(2).Select(entry => (entry.Seat.Number, entry.Posture)), [(2, Posture.Maritime), (3, Posture.Blitz)]);
    }

    /// <summary>A whole history that follows another.</summary>
    /// <remarks>
    /// <para>Purpose: A client that reconnects is sent a whole history again.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Only the records of the restart remain.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARestartEmptiesTheStore()
    {
        RelationsRecord store = RelationsRecord.Empty.Apply(true, Sample());

        RelationsRecord restarted = store.Apply(true, new RelationsHistory { Attacks = [new AgreementAttack(9, 1, 1)] });

        Assert.Equal([9], restarted.History.Attacks.Select(attack => attack.Id));
        Assert.Empty(restarted.History.Stances);
        Assert.Equal(Sample().Count, store.History.Count);
    }

    /// <summary>The agreements with their versions, decisions and attacks.</summary>
    /// <remarks>
    /// <para>Purpose: The agreement strip draws each agreement with what happened to it.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Agreement 1 has two versions, a verdict and an attack. Agreement 2 has one version and nothing else.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheStoreAnswersWhatAnAgreementHistoryHolds()
    {
        RelationsRecord store = RelationsRecord.Empty.Apply(true, Sample());

        var agreements = store.Agreements();

        Assert.Equal([1, 2], agreements.Select(agreement => agreement.Entry.Id));
        Assert.Equal([1, 4], agreements[0].Versions.Select(version => version.TurnNumber));
        Assert.Equal([AgreementDecision.Break], agreements[0].Verdicts.Select(verdict => verdict.Decision));
        Assert.Equal([3], agreements[0].Attacks.Select(attack => attack.Units));
        Assert.Single(agreements[1].Versions);
        Assert.Empty(agreements[1].Verdicts);
        Assert.Empty(agreements[1].Attacks);
    }

    /// <summary>The stances as they stood at the end of a turn.</summary>
    /// <remarks>
    /// <para>Purpose: The relationship graph draws each pair of sides with its stance, trust and threat.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A pair keeps its latest stance at or before the turn, and a turn before any has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheStoreAnswersWhatARelationshipReportHolds()
    {
        RelationsRecord store = RelationsRecord.Empty.Apply(true, Sample());

        Assert.Empty(store.StancesAt(0));
        Assert.Equal([(2, 1, Stance.Wary, 1, 3)], store.StancesAt(1).Select(entry => (entry.Seat.Number, entry.Toward.Number, entry.Stance, entry.Trust ?? -1, entry.Threat ?? -1)));
        Assert.Equal([(2, 1, Stance.Hostile), (3, 2, Stance.Friendly)], store.StancesAt(3).Select(entry => (entry.Seat.Number, entry.Toward.Number, entry.Stance)));
    }
}
