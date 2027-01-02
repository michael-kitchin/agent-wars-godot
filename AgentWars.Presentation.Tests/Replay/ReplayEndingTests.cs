using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Presentation.Replay;
using AgentWars.Presentation.Reports;
using AgentWars.Presentation.Tests.Battles;

namespace AgentWars.Presentation.Tests.Replay;

/// <summary>Tests what playback says about a battle that ended before a step.</summary>
/// <remarks>
/// <para>Purpose: Proves that the last beat's losses and the result, which the live match showed, are on the step that follows.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReplayEndingTests
{
    private static readonly SeatId One = new(1);

    private static readonly SeatId[] Seats = [One, new SeatId(2)];

    private static readonly SubUnitId Own = BattleSamples.Sub(1, UnitType.Infantry, 1, 1);

    private static readonly SubUnitId Foe = BattleSamples.Sub(2, UnitType.Infantry, 1, 1);

    private static BattleEndFrame End(BattleEndReason reason, params SubUnitId[] lost) => new(
        BattleSamples.View(4, BattleSamples.Row(Own, BattleSamples.Cells[0]), BattleSamples.Row(Foe, BattleSamples.Cells[1])),
        new BeatPlayback { RangedRemoved = [.. lost.Select(id => BattleSamples.Unit(id, BattleSamples.Cells[0]))] },
        reason);

    private static ReportText? Update(BattleEndFrame? end, SeatId? viewer) =>
        ReplayEnding.Of(end, Seats, viewer, owner => owner == Owner.Of(One) ? "Blue" : "Red");

    private static string[] Lines(ReportSection section) => [.. section.Lines.Select(line => line.Text)];

    /// <summary>A party reads its own result, then the losses of the last beat under the battle's title.</summary>
    [Fact]
    public void APartyReadsTheResultAndTheLastBeatsLosses()
    {
        ReportText text = Update(End(BattleEndReason.Elimination, Foe), One)!;

        Assert.Equal(["You win!"], Lines(text.Sections[0]));
        Assert.True(text.Sections.Length > 1);
        Assert.All(text.Sections, section => Assert.StartsWith(ReplayEnding.Title, section.Title, StringComparison.Ordinal));
    }

    /// <summary>An observer reads the watcher's sentence, which names the winner.</summary>
    [Fact]
    public void AnObserverReadsWhoWon() =>
        Assert.Equal(["Blue wins the battle."], Lines(Update(End(BattleEndReason.Elimination, Foe), null)!.Sections[0]));

    /// <summary>The beat limit names the beats that were fought, which is the number of the last beat.</summary>
    [Fact]
    public void TheBeatLimitCountsTheLastBeat() =>
        Assert.Equal(["The battle reached its maximum of 4 beats."], Lines(Update(End(BattleEndReason.BeatLimit), null)!.Sections[0]));

    /// <summary>A step that no battle ended before adds nothing, and the step's own update stays as it is.</summary>
    [Fact]
    public void AStepWithNoEndedBattleKeepsItsOwnUpdate()
    {
        ReportText own = ReportText.Plain("Turn news");

        Assert.Null(Update(null, One));
        Assert.Same(own, ReplayEnding.Before(Update(null, One), own));
    }

    /// <summary>The ended battle's sections come before the step's own.</summary>
    [Fact]
    public void TheEndedBattleComesFirst()
    {
        ReportText ending = Update(End(BattleEndReason.Mutual, Own, Foe), One)!;
        ReportText own = ReportText.Plain("Turn news");

        ReportText joined = ReplayEnding.Before(ending, own)!;

        Assert.Equal([.. ending.Sections, .. own.Sections], joined.Sections);
        Assert.Same(ending, ReplayEnding.Before(ending, null));
    }
}
