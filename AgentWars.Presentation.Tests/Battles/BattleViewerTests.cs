using AgentWars.Core.Seats;
using AgentWars.Presentation.Battles;

namespace AgentWars.Presentation.Tests.Battles;

/// <summary>Tests who only watches a battle, and what that disables.</summary>
/// <remarks>
/// <para>Purpose: A person whose seat is no party to a battle between two AI sides sees it play by itself, so Ready and Exit Battle must be disabled.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleViewerTests
{
    /// <summary>Only a seated viewer outside the battle watches.</summary>
    /// <remarks>
    /// <para>Purpose: An observer and a party are not watchers, and neither is a missing battle.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: True for seat 3, false for seats 1 and 2, for an observer and for no battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyASeatedViewerOutsideTheBattleWatches()
    {
        var battle = BattleSamples.View(1);
        Assert.True(BattleViewer.Watches(false, new SeatId(3), battle));
        Assert.False(BattleViewer.Watches(false, new SeatId(1), battle));
        Assert.False(BattleViewer.Watches(false, new SeatId(2), battle));
        Assert.False(BattleViewer.Watches(true, new SeatId(3), battle));
        Assert.False(BattleViewer.Watches(false, null, battle));
        Assert.False(BattleViewer.Watches(false, new SeatId(3), null));
    }

    /// <summary>A watcher cannot press Ready or leave, but a party can.</summary>
    /// <remarks>
    /// <para>Purpose: The host refuses both from a seat that is no party.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A disabled Ready with no press and a disabled Exit while planning for a watcher, and both enabled for a party.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AWatcherCannotPressReadyAndItsExitOnlyGoesBackToTheMap()
    {
        var watcher = new BattleReadyInput(BattleStage.Planning, 0, false, 0) { Watching = true };
        var party = new BattleReadyInput(BattleStage.Planning, 0, false, 0);

        Assert.False(BattleReady.Of(watcher).IsEnabled);
        Assert.Equal(AgentWars.Presentation.Panels.ReadyPress.None, BattleReady.Of(watcher).Press);
        Assert.True(BattleReady.Of(party).IsEnabled);
        Assert.True(BattleExit.IsEnabled(BattleStage.Playing, watching: true));
        Assert.False(BattleExit.IsEnabled(BattleStage.Result, watching: true));
        Assert.True(BattleExit.IsEnabled(BattleStage.Planning));
        Assert.False(BattleAutoAdvance.ShouldPress(BattleReady.Of(watcher), true, false, "tb-1", 1, null));
    }

    /// <summary>A change of a party within a beat is a handover, and nothing else is.</summary>
    /// <remarks>
    /// <para>Purpose: The host takes back the beat's plans at a handover only, so the buttons come back only then.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: True for another lead or shape on the same beat. False for the first view, the same parties, a new beat and another battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyAChangedPartyOfTheSameBeatIsAHandover()
    {
        var shown = BattleSamples.View(1);
        var swapped = shown with { Lead = shown.Opposing, Opposing = shown.Lead };

        Assert.True(BattleViewer.ChangedHands(shown, swapped));
        Assert.True(BattleViewer.ChangedHands(shown, shown with { Shape = shown.Shape == AgentWars.Core.Battles.BattleShape.TwoParty ? AgentWars.Core.Battles.BattleShape.WithHuman : AgentWars.Core.Battles.BattleShape.TwoParty }));
        Assert.False(BattleViewer.ChangedHands(null, shown));
        Assert.False(BattleViewer.ChangedHands(shown, shown with { Units = [] }));
        Assert.False(BattleViewer.ChangedHands(shown, swapped with { Beat = 2 }));
        Assert.False(BattleViewer.ChangedHands(shown, swapped with { Id = "another" }));
    }
}
