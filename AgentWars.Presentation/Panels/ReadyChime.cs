namespace AgentWars.Presentation.Panels;

/// <summary>Decides when a chime plays.</summary>
/// <remarks>
/// <para>Purpose: The single chime plays when Ready goes from not usable to usable for this seat, and the double chime once when the match ends. The decision lives here so a test can prove every quiet case.</para>
/// <para>When to use: Make one for each match or replay and feed it the ready state after every change, and the result of each view when it is shown.</para>
/// <para>Expected outcome: A chime, or null for silence. The first state after connecting only sets the baseline. An observer's Next turn, a state while playback runs, taking Ready back and a replay never chime.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReadyChime
{
    /// <summary>Whether the view is a replay, which stays quiet.</summary>
    private readonly bool _isReplay;
    /// <summary>The mode of the last state.</summary>
    private ReadyMode? _previous;
    /// <summary>Whether the match-over chime has played.</summary>
    private bool _overChimed;

    /// <summary>Makes a decider.</summary>
    /// <remarks>
    /// <para>Purpose: A replay never chimes, so it is told here.</para>
    /// <para>When to use: When a match or replay opens.</para>
    /// <para>Expected outcome: A decider with no history.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="isReplay">Whether the chrome sits over a replay.</param>
    public ReadyChime(bool isReplay) => _isReplay = isReplay;

    /// <summary>Takes the Ready button's state after a change.</summary>
    /// <remarks>
    /// <para>Purpose: Chimes when the button becomes usable from Resolving, playback or AI thinking, and stays quiet when it becomes usable because the player took Ready back, for the first state, and for an observer.</para>
    /// <para>When to use: After each redraw of the Ready button.</para>
    /// <para>Expected outcome: <see cref="ChimeKind.Ready"/> or null.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null state.</para>
    /// </remarks>
    /// <param name="state">The button's state.</param>
    /// <param name="awaitingCommanders">Whether a seat that plays itself has not committed yet. Ready can be pressed then, but the chime waits for the last of them, so that it plays once a turn.</param>
    public ChimeKind? OnReady(ReadyState state, bool awaitingCommanders = false)
    {
        ArgumentNullException.ThrowIfNull(state);
        ReadyMode? before = _previous;
        bool usable = state.Mode == ReadyMode.Ready && state.IsEnabled;
        if (usable && awaitingCommanders)
        {
            // Kept as the AI wait, so that the last commit chimes, except after the player's own Ready or Un-ready.
            _previous = before is ReadyMode.Ready or ReadyMode.Unready ? before : ReadyMode.AiThinking;
            return null;
        }

        _previous = state.Mode;
        bool wasQuiet = before is null or ReadyMode.Ready or ReadyMode.Unready or ReadyMode.NextTurn;
        return usable && !wasQuiet && !_isReplay ? ChimeKind.Ready : null;
    }

    /// <summary>Takes the news that a view is shown.</summary>
    /// <remarks>
    /// <para>Purpose: The double chime plays once, also for an observer.</para>
    /// <para>When to use: Each time a view is shown for good.</para>
    /// <para>Expected outcome: <see cref="ChimeKind.MatchOver"/> the first time the view holds a result, otherwise null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hasResult">Whether the view holds the match's result.</param>
    public ChimeKind? OnViewShown(bool hasResult)
    {
        if (!hasResult || _overChimed || _isReplay)
        {
            return null;
        }

        _overChimed = true;
        return ChimeKind.MatchOver;
    }
}
