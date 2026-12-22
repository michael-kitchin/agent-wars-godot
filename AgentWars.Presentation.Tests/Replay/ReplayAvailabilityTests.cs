using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Replay;

namespace AgentWars.Presentation.Tests.Replay;

/// <summary>Tests when the replay of the port's own match may start.</summary>
/// <remarks>
/// <para>Purpose: Proves the refusals, their order and the tip of Playback.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReplayAvailabilityTests
{
    /// <summary>The replay may start when nothing stops it.</summary>
    [Fact]
    public void ItMayStartWhenNothingStopsIt()
    {
        var input = new ReplayInput(false, false, false, false);

        Assert.Null(ReplayAvailability.Refusal(input));
        Assert.Equal(new Availability(true, ReplayAvailability.PlaybackTip), ReplayAvailability.Playback(input));
    }

    /// <summary>A battle, a guest after the end and a resolving turn each refuse, in that order.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the sentences and which one wins when two apply.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The battle sentence wins over the guest's, which wins over the busy sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RefusalsComeInTheDocumentedOrder()
    {
        Assert.Equal("Replay shows the turns of the world map. It is available again once this battle ends.", ReplayAvailability.Refusal(new ReplayInput(true, true, true, false)));
        Assert.Equal("The replay of a finished match is available on the computer that hosted it.", ReplayAvailability.Refusal(new ReplayInput(false, true, true, false)));
        Assert.Equal("Replay is available once this turn finishes resolving.", ReplayAvailability.Refusal(new ReplayInput(false, true, false, false)));
        Assert.False(ReplayAvailability.Playback(new ReplayInput(false, true, false, false)).Enabled);
        Assert.Equal("Replay is available once this turn finishes resolving.", ReplayAvailability.Playback(new ReplayInput(false, true, false, false)).Tip);
    }

    /// <summary>While replay is on, the entry stays enabled so that it can be turned off.</summary>
    [Fact]
    public void WhileOnTheEntryCanAlwaysBeTurnedOff()
    {
        Assert.True(ReplayAvailability.Playback(new ReplayInput(false, true, false, true)).Enabled);
        Assert.Equal(ReplayAvailability.PlaybackTip, ReplayAvailability.Playback(new ReplayInput(true, false, false, true)).Tip);
    }

    /// <summary>A finished match may be replayed by the computer that holds its file, and not by a guest.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the guest sentence is the only refusal after the end, and a guest can still turn an open replay off.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The host's computer may start, a guest is refused with its sentence and may leave.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFinishedMatchIsReplayedWhereTheFileIs()
    {
        Assert.Null(ReplayAvailability.Refusal(new ReplayInput(false, false, false, false)));
        Assert.Equal(ReplayAvailability.GuestAfterEnd, ReplayAvailability.Playback(new ReplayInput(false, false, true, false)).Tip);
        Assert.False(ReplayAvailability.Playback(new ReplayInput(false, false, true, false)).Enabled);
        Assert.True(ReplayAvailability.Playback(new ReplayInput(false, false, true, true)).Enabled);
    }

    /// <summary>Inside a battle that is not shown, the replay is refused with the battle sentence.</summary>
    [Fact]
    public void InsideABattleThatIsNotShownReplayIsRefused() =>
        Assert.Equal(ReplayAvailability.InsideBattle, ReplayAvailability.Refusal(new ReplayInput(true, false, false, false) { BeatBusy = false }));

    /// <summary>A shown battle that is busy gives the busy sentence.</summary>
    [Fact]
    public void ABusyShownBattleIsRefusedAsResolving() =>
        Assert.Equal(ReplayAvailability.WhileResolving, ReplayAvailability.Refusal(new ReplayInput(true, false, false, false) { ShowsBattle = true, BeatBusy = true }));

    /// <summary>An observer's battle has no battle input, but it still counts as a battle that is open.</summary>
    [Fact]
    public void ABattleThatOnlyTheScreenHoldsStillCountsAsOpen()
    {
        Assert.True(ReplayInput.BattleIsOpen(false, true));
        Assert.True(ReplayInput.BattleIsOpen(true, false));
        Assert.False(ReplayInput.BattleIsOpen(false, false));
    }

    /// <summary>A shown battle that is idle may be replayed, and the menu entry shows the tip.</summary>
    [Fact]
    public void AnIdleShownBattleMayBeReplayed()
    {
        var input = new ReplayInput(true, false, false, false) { ShowsBattle = true };

        Assert.Null(ReplayAvailability.Refusal(input));
        Assert.True(ReplayAvailability.Playback(input).Enabled);
        Assert.Equal(ReplayAvailability.PlaybackTip, ReplayAvailability.Playback(input).Tip);
    }
}
