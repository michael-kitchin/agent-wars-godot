using AgentWars.Presentation.Panels;

namespace AgentWars.Presentation.Tests.Panels;

/// <summary>Tests when the chimes play.</summary>
/// <remarks>
/// <para>Purpose: Each rule of the single and the double chime is proved, quiet cases included.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReadyChimeTests
{
    /// <summary>Makes a state of the given mode.</summary>
    /// <remarks>
    /// <para>Purpose: Only the mode and the enabled flag matter to the decider.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mode">The mode.</param>
    private static ReadyState State(ReadyMode mode) => new(mode, "Ready", null, mode is ReadyMode.Ready or ReadyMode.Unready or ReadyMode.NextTurn, ReadyPress.None);

    /// <summary>Ready chimes when it becomes usable after playback.</summary>
    /// <remarks>
    /// <para>Purpose: The main rule, with the wait until playback ends.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Silence while it runs, one chime when it ends, none for the next redraw.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ChimesOnceWhenReadyBecomesUsable()
    {
        var chime = new ReadyChime(false);
        Assert.Null(chime.OnReady(State(ReadyMode.Ready)));
        Assert.Null(chime.OnReady(State(ReadyMode.Unready)));
        Assert.Null(chime.OnReady(State(ReadyMode.Resolving)));
        Assert.Null(chime.OnReady(State(ReadyMode.Playback)));
        Assert.Null(chime.OnReady(State(ReadyMode.Playback)));
        Assert.Equal(ChimeKind.Ready, chime.OnReady(State(ReadyMode.Ready)));
        Assert.Null(chime.OnReady(State(ReadyMode.Ready)));
    }

    /// <summary>The first state after connecting is quiet.</summary>
    /// <remarks>
    /// <para>Purpose: Opening a match must not chime.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No chime.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FirstStateIsQuiet() => Assert.Null(new ReadyChime(false).OnReady(State(ReadyMode.Ready)));

    /// <summary>Taking Ready back is quiet.</summary>
    /// <remarks>
    /// <para>Purpose: Un-ready then Ready again is the player's own act.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No chime.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TakingReadyBackIsQuiet()
    {
        var chime = new ReadyChime(false);
        chime.OnReady(State(ReadyMode.Ready));
        chime.OnReady(State(ReadyMode.Unready));
        Assert.Null(chime.OnReady(State(ReadyMode.Ready)));
    }

    /// <summary>An observer's Next turn never chimes.</summary>
    /// <remarks>
    /// <para>Purpose: Observers have no Ready.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No chime.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ObserverIsQuiet()
    {
        var chime = new ReadyChime(false);
        chime.OnReady(State(ReadyMode.AiThinking));
        Assert.Null(chime.OnReady(State(ReadyMode.NextTurn)));
    }

    /// <summary>The AI wait ending chimes.</summary>
    /// <remarks>
    /// <para>Purpose: Ready is usable again when the AI seats have answered.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: One chime.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AiWaitEndingChimes()
    {
        var chime = new ReadyChime(false);
        chime.OnReady(State(ReadyMode.Ready));
        chime.OnReady(State(ReadyMode.AiThinking));
        Assert.Equal(ChimeKind.Ready, chime.OnReady(State(ReadyMode.Ready)));
    }

    /// <summary>The double chime plays once.</summary>
    /// <remarks>
    /// <para>Purpose: When the result is first shown, and never again.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Silence without a result, one double chime with it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MatchOverChimesOnce()
    {
        var chime = new ReadyChime(false);
        Assert.Null(chime.OnViewShown(false));
        Assert.Equal(ChimeKind.MatchOver, chime.OnViewShown(true));
        Assert.Null(chime.OnViewShown(true));
    }

    /// <summary>A replay never chimes.</summary>
    /// <remarks>
    /// <para>Purpose: Neither chime plays over a recording.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No chime.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ReplayIsQuiet()
    {
        var chime = new ReadyChime(true);
        chime.OnReady(State(ReadyMode.Playback));
        Assert.Null(chime.OnReady(State(ReadyMode.Ready)));
        Assert.Null(chime.OnViewShown(true));
    }
}
