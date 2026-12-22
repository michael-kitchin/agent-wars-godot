using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Players;

namespace AgentWars.Presentation.Tests.Panels;

/// <summary>Tests the rules for Save game and Load game.</summary>
/// <remarks>
/// <para>Purpose: Proves each row of the reference's order, with the two rules the port adds for a match between computers.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SaveLoadAvailabilityTests
{
    /// <summary>Makes a solo match that is running, and lets a test change what it needs.</summary>
    private static SaveLoadInput Running(Func<SaveLoadInput, SaveLoadInput>? change = null)
    {
        var input = new SaveLoadInput(true, false, false, false, LeaveKind.Solo, false);
        return change?.Invoke(input) ?? input;
    }

    /// <summary>Save follows the reference's order, and the first rule that applies wins.</summary>
    /// <remarks>
    /// <para>Purpose: Proves each sentence and which one wins when two apply.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The tip and the state of each row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SaveFollowsTheReferencesOrder()
    {
        Assert.Equal(new Availability(false, "There is no match to save."), SaveLoadAvailability.Save(Running(input => input with { MatchLoaded = false, Resolving = true })));
        Assert.Equal(new Availability(false, "Close the new-game screen to save the match under it."), SaveLoadAvailability.Save(Running(input => input with { NewGameScreenOver = true, Resolving = true })));
        Assert.Equal(new Availability(false, "Only the player who hosts this match can save it."), SaveLoadAvailability.Save(Running(input => input with { Kind = LeaveKind.Guest, Resolving = true })));
        Assert.Equal(new Availability(false, "Save game is available again once this turn or beat finishes resolving."), SaveLoadAvailability.Save(Running(input => input with { Resolving = true })));
        Assert.Equal(new Availability(true, "Save this match to a file."), SaveLoadAvailability.Save(Running()));
        Assert.Equal(new Availability(true, "Save this finished match to a file, to load and replay it later."), SaveLoadAvailability.Save(Running(input => input with { MatchOver = true })));
        Assert.True(SaveLoadAvailability.Save(Running(input => input with { Kind = LeaveKind.HostWithGuests })).Enabled);
    }

    /// <summary>A finished match under the new-game screen can still be saved, and replay never counts as resolving.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the finished and replay cases.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Save is enabled over a finished match with the screen open, and while replay is on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFinishedMatchStaysSavableUnderTheScreenAndDuringReplay()
    {
        Assert.True(SaveLoadAvailability.Save(Running(input => input with { MatchOver = true, NewGameScreenOver = true })).Enabled);
        Assert.True(SaveLoadAvailability.Save(Running(input => input with { MatchOver = true, Resolving = true, ReplayOn = true })).Enabled);
        Assert.True(SaveLoadAvailability.Load(Running(input => input with { Resolving = true, ReplayOn = true })).Enabled);
    }

    /// <summary>Load follows the reference's order, with the network rule first.</summary>
    /// <remarks>
    /// <para>Purpose: Proves each sentence of Load and when it must ask.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The tip and the state of each row, and a question only over a live match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LoadFollowsTheReferencesOrderAndAsksOnlyOverALiveMatch()
    {
        Assert.Equal(new Availability(false, "Only the player who hosts this match can load a saved match."), SaveLoadAvailability.Load(Running(input => input with { Kind = LeaveKind.Guest })));
        Assert.Equal(new Availability(false, "Load game is available again once this turn or beat finishes resolving."), SaveLoadAvailability.Load(Running(input => input with { Kind = LeaveKind.HostWithGuests, Resolving = true })));
        Assert.Equal(new Availability(false, "Load game is available again once this turn or beat finishes resolving."), SaveLoadAvailability.Load(Running(input => input with { Resolving = true })));
        Assert.Equal(new Availability(true, "Open a saved game from a file. The match in progress is replaced."), SaveLoadAvailability.Load(Running()));
        Assert.Equal(new Availability(true, "Open a saved game from a file."), SaveLoadAvailability.Load(Running(input => input with { MatchOver = true })));
        Assert.Equal(new Availability(true, "Open a saved game from a file."), SaveLoadAvailability.Load(Running(input => input with { MatchLoaded = false })));
        Assert.True(SaveLoadAvailability.Load(Running(input => input with { NewGameScreenOver = true })).Enabled);
        Assert.True(SaveLoadAvailability.NeedsConfirm(Running()));
        Assert.False(SaveLoadAvailability.NeedsConfirm(Running(input => input with { MatchOver = true })));
        Assert.False(SaveLoadAvailability.NeedsConfirm(Running(input => input with { MatchLoaded = false })));
    }

    /// <summary>The host of a match between computers may load, and the match ends for everyone.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the host's tip with and without guests, while resolving and after the end, and that a host is not asked the solo question.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Enabled with the hosted tip, and no solo question.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheHostMayLoadAndIsNotAskedTheSoloQuestion()
    {
        string hosted = "Open a saved game from a file. This match ends for everyone and the saved match opens in a new lobby.";
        Assert.Equal(new Availability(true, hosted), SaveLoadAvailability.Load(Running(input => input with { Hosted = true })));
        Assert.Equal(new Availability(true, hosted), SaveLoadAvailability.Load(Running(input => input with { Kind = LeaveKind.HostWithGuests, Hosted = true })));
        Assert.Equal(new Availability(false, "Load game is available again once this turn or beat finishes resolving."), SaveLoadAvailability.Load(Running(input => input with { Hosted = true, Resolving = true })));
        Assert.Equal(new Availability(true, "Open a saved game from a file."), SaveLoadAvailability.Load(Running(input => input with { Hosted = true, MatchOver = true })));
        Assert.False(SaveLoadAvailability.NeedsConfirm(Running(input => input with { Hosted = true })));
        Assert.False(SaveLoadAvailability.NeedsConfirm(Running(input => input with { Kind = LeaveKind.HostWithGuests })));
        Assert.True(SaveLoadAvailability.AsksHostedQuestion(Running(input => input with { Hosted = true })));
        Assert.False(SaveLoadAvailability.AsksHostedQuestion(Running(input => input with { Hosted = true, MatchOver = true })));
        Assert.False(SaveLoadAvailability.AsksHostedQuestion(Running()));
        Assert.True(SaveLoadAvailability.NeedsConfirm(Running()));
    }

    /// <summary>The game menu shows the entries from the facts it is given.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the model turns the rules into entries, and Playback is a checkbox that follows the replay.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Save, Load and Playback are enabled with the reference's tips, and Playback is checked while replay is on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheMenuTurnsTheFactsIntoEntries()
    {
        var state = new GameMenuState(false) { SaveLoad = Running(), Replay = new AgentWars.Presentation.Replay.ReplayInput(false, false, false, true) };

        var items = GameMenuModel.Create(state);

        Assert.True(items.First(item => item.Action == GameMenuAction.SaveGame).IsEnabled);
        Assert.Equal("Open a saved game from a file. The match in progress is replaced.", items.First(item => item.Action == GameMenuAction.LoadGame).Tip);
        GameMenuItem playback = items.First(item => item.Action == GameMenuAction.Playback);
        Assert.True(playback.IsEnabled);
        Assert.True(playback.IsChecked);
        Assert.Equal(AgentWars.Presentation.Replay.ReplayAvailability.PlaybackTip, playback.Tip);
    }
}
