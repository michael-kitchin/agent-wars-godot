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
    /// <summary>The seat that fights and, in some tests, looks.</summary>
    /// <remarks>
    /// <para>Purpose: The sentences depend on who looks.</para>
    /// <para>When to use: By every test.</para>
    /// <para>Expected outcome: Seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId One = new(1);

    /// <summary>The seats of the match.</summary>
    /// <remarks>
    /// <para>Purpose: The update has one section for each seat with losses.</para>
    /// <para>When to use: By every test.</para>
    /// <para>Expected outcome: Seats 1 and 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId[] Seats = [One, new SeatId(2)];

    /// <summary>A unit of seat 1.</summary>
    /// <remarks>
    /// <para>Purpose: Stands for the viewer's loss.</para>
    /// <para>When to use: As a lost unit.</para>
    /// <para>Expected outcome: The unit's id.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SubUnitId Own = BattleSamples.Sub(1, UnitType.Infantry, 1, 1);

    /// <summary>A unit of seat 2.</summary>
    /// <remarks>
    /// <para>Purpose: Stands for the other side's loss.</para>
    /// <para>When to use: As a lost unit.</para>
    /// <para>Expected outcome: The unit's id.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SubUnitId Foe = BattleSamples.Sub(2, UnitType.Infantry, 1, 1);

    /// <summary>Makes the end of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Sets only the reason and the losses, which the update reads.</para>
    /// <para>When to use: At the start of a test.</para>
    /// <para>Expected outcome: A battle of seats 1 and 2 whose last beat destroyed the units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static BattleEndFrame End(BattleEndReason reason, params SubUnitId[] lost) => new(
        BattleSamples.View(4, BattleSamples.Row(Own, BattleSamples.Cells[0]), BattleSamples.Row(Foe, BattleSamples.Cells[1])),
        new BeatPlayback { RangedRemoved = [.. lost.Select(id => BattleSamples.Unit(id, BattleSamples.Cells[0]))] },
        reason);

    /// <summary>Asks for the update of a battle's end.</summary>
    /// <remarks>
    /// <para>Purpose: Fixes the seats and the side names.</para>
    /// <para>When to use: In every test.</para>
    /// <para>Expected outcome: The update, or null when there is nothing to say.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ReportText? Update(BattleEndFrame? end, SeatId? viewer) =>
        ReplayEnding.Of(end, Seats, viewer, owner => owner == Owner.Of(One) ? "Blue" : "Red");

    /// <summary>Gives the texts of a section.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the comparisons short.</para>
    /// <para>When to use: In the asserts.</para>
    /// <para>Expected outcome: The lines in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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
        Assert.Same(own, ReplayEnding.Joined(Update(null, One), own));
    }

    /// <summary>The ended battle's sections come before the step's own.</summary>
    [Fact]
    public void TheEndedBattleComesFirst()
    {
        ReportText ending = Update(End(BattleEndReason.Mutual, Own, Foe), One)!;
        ReportText own = ReportText.Plain("Turn news");

        ReportText joined = ReplayEnding.Joined(ending, own)!;

        Assert.Equal([.. ending.Sections, .. own.Sections], joined.Sections);
        Assert.Same(ending, ReplayEnding.Joined(ending, null));
    }
}
