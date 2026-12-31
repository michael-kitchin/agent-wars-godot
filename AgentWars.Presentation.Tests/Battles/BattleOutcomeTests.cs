using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Air;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Battles;

namespace AgentWars.Presentation.Tests.Battles;

/// <summary>Tests the view after the beat that ended a battle.</summary>
/// <remarks>
/// <para>Purpose: The host sends no final view, so the client's own result must remove the lost, carry their cargo and move the marchers.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleOutcomeTests
{
    private static readonly SubUnitId Foot = BattleSamples.Sub(1, UnitType.Infantry, 1, 1);

    private static readonly SubUnitId Foe = BattleSamples.Sub(2, UnitType.Infantry, 1, 1);

    /// <summary>The lost are removed with what they carried, and the beat and reason are set.</summary>
    [Fact]
    public void TheLostAreRemovedWithTheirCargo()
    {
        SubUnitId ship = BattleSamples.Sub(2, UnitType.Naval, 1, 1);
        SubUnitId rider = BattleSamples.Sub(2, UnitType.Infantry, 3, 1);
        BattleView before = BattleSamples.View(
            5, BattleSamples.Row(Foot, BattleSamples.Cells[0]), BattleSamples.Row(ship, BattleSamples.Cells[1]), BattleSamples.Row(rider, BattleSamples.Cells[1], ship.ToString()));
        var playback = new BeatPlayback { RangedRemoved = [BattleSamples.Unit(ship, BattleSamples.Cells[1])] };

        BattleView after = BattleOutcome.After(before, playback, BattleEndReason.Elimination);

        Assert.Equal([Foot.ToString()], after.Units.Select(unit => unit.Id));
        Assert.Equal(6, after.Beat);
        Assert.Equal(BattleEndReason.Elimination, after.EndReason);
    }

    /// <summary>The worked-out view shows the steps that a sub-unit lost.</summary>
    [Fact]
    public void ADamagedSubUnitShowsItsLostSteps()
    {
        BattleView before = BattleSamples.View(5, BattleSamples.Row(Foot, BattleSamples.Cells[0]), BattleSamples.Row(Foe, BattleSamples.Cells[1]));
        var playback = new BeatPlayback { Damaged = [new(Foe, BattleSamples.Lead, BattleSamples.Cells[1])] };

        BattleView after = BattleOutcome.After(before, playback);

        Assert.Equal([0, 1], after.Units.Select(unit => unit.StepsLost));
    }

    /// <summary>The host's view wins and takes the notice's reason, and a missing one gives the worked-out view.</summary>
    [Fact]
    public void TheSentViewIsUsedWhenThereIsOne()
    {
        BattleView before = BattleSamples.View(5, BattleSamples.Row(Foot, BattleSamples.Cells[0]), BattleSamples.Row(Foe, BattleSamples.Cells[1]));
        BattleView sent = BattleSamples.View(6, BattleSamples.Row(Foot, BattleSamples.Cells[2]));
        var playback = new BeatPlayback();

        BattleView chosen = BattleOutcome.Choose(sent, before, playback, BattleEndReason.Elimination);

        Assert.Equal([Foot.ToString()], chosen.Units.Select(unit => unit.Id));
        Assert.Equal(BattleEndReason.Elimination, chosen.EndReason);
        Assert.Equal(6, BattleOutcome.Choose(null, before, playback).Beat);
    }

    /// <summary>Marchers and their cargo move to where the march ended, and a strike that returns stays home.</summary>
    [Fact]
    public void MarchersAndCargoMove()
    {
        SubUnitId ship = BattleSamples.Sub(1, UnitType.Naval, 1, 1);
        SubUnitId rider = BattleSamples.Sub(1, UnitType.Infantry, 3, 1);
        SubUnitId jet = BattleSamples.Sub(1, UnitType.Air, 1, 1);
        BattleView before = BattleSamples.View(
            2, BattleSamples.Row(ship, BattleSamples.Cells[0]), BattleSamples.Row(rider, BattleSamples.Cells[0], ship.ToString()), BattleSamples.Row(jet, BattleSamples.Cells[1]), BattleSamples.Row(Foe, BattleSamples.Cells[4]));
        var playback = new BeatPlayback
        {
            LeadMoves = [new PlaybackMarch(ship, BattleSamples.Cells[0], BattleSamples.Cells[2], null)],
            StrikeMoves = [new AirStrikeMove(jet, BattleSamples.Lead, UnitType.Air, BattleSamples.Cells[1], BattleSamples.Cells[4], true)],
        };

        BattleView after = BattleOutcome.After(before, playback);

        Assert.Equal(BattleSamples.Cells[2], after.Units.Single(unit => unit.Id == ship.ToString()).Cell);
        Assert.Equal(BattleSamples.Cells[2], after.Units.Single(unit => unit.Id == rider.ToString()).Cell);
        Assert.Equal(BattleSamples.Cells[1], after.Units.Single(unit => unit.Id == jet.ToString()).Cell);
        Assert.Equal(BattleSamples.Cells[4], after.Units.Single(unit => unit.Id == Foe.ToString()).Cell);
        Assert.Null(after.EndReason);
    }

    /// <summary>Dropped infantry ends on the target cell.</summary>
    [Fact]
    public void DroppedInfantryEndsOnTheTarget()
    {
        SubUnitId plane = BattleSamples.Sub(1, UnitType.Air, 2, 1);
        BattleView before = BattleSamples.View(1, BattleSamples.Row(plane, BattleSamples.Cells[0]), BattleSamples.Row(Foot, BattleSamples.Cells[0], plane.ToString()));
        var playback = new BeatPlayback { DropMoves = [new AirDropMove(plane, BattleSamples.Lead, BattleSamples.Cells[0], BattleSamples.Cells[3], true, [Foot])] };

        BattleView after = BattleOutcome.After(before, playback);

        Assert.Equal(BattleSamples.Cells[3], after.Units.Single(unit => unit.Id == Foot.ToString()).Cell);
        Assert.Equal(BattleSamples.Cells[0], after.Units.Single(unit => unit.Id == plane.ToString()).Cell);
    }
}
