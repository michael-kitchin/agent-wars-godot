using AgentWars.Presentation.Panels;

namespace AgentWars.Presentation.Replay;

/// <summary>Decides whether the replay of the port's own match may be turned on, and what the tip of Playback says.</summary>
/// <remarks>
/// <para>Purpose: Keeps every refusal sentence of the replay in one place, for the P key and the game menu alike.</para>
/// <para>When to use: When the replay is asked for, and each time the game menu opens.</para>
/// <para>Expected outcome: A refusal sentence, or null when the replay may start. Turning it off is always allowed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ReplayAvailability
{
    /// <summary>The tip of Playback when it can be used.</summary>
    public const string PlaybackTip = "Check to step through the turns already played. Uncheck to return to the live match. Same as the P key.";

    /// <summary>The refusal while a turn resolves.</summary>
    public const string WhileResolving = "Replay is available once this turn finishes resolving.";

    /// <summary>The refusal inside a battle.</summary>
    public const string InsideBattle = "Replay shows the turns of the world map. It is available again once this battle ends.";

    /// <summary>The refusal for a guest after the match has ended.</summary>
    public const string GuestAfterEnd = "The replay of a finished match is available on the computer that hosted it.";

    /// <summary>The sentence for a match with no turn to replay.</summary>
    public const string NoTurns = "This match has no recorded turns to replay yet.";

    /// <summary>The sentence for a replay that closes because the match ended under it.</summary>
    public const string EndedUnderReplay = "The match is over, so the replay was closed. Press P to replay the finished match.";

    /// <summary>The sentence for a step that could not be read.</summary>
    public const string StepFailed = "That turn could not be loaded.";

    /// <summary>The sentence for a battle with no recorded beat to replay.</summary>
    public const string NoBeats = "This battle has no recorded beats to replay yet.";

    /// <summary>The sentence for a beat that could not be read.</summary>
    public const string BeatFailed = "That beat could not be loaded.";

    /// <summary>The sentence for a beat replay that closes because the battle ended under it.</summary>
    /// <remarks>The host's refusal for a battle that is not open uses the same text, as <c>ReplayRequests.BattleNotOpen</c>. The two libraries do not reference each other, so each keeps its own constant.</remarks>
    public const string BattleEnded = "The battle is over, so the replay was closed.";

    /// <summary>Gives the refusal that stops the replay from starting.</summary>
    /// <remarks>
    /// <para>Purpose: One answer for the P key and the menu.</para>
    /// <para>When to use: Before the replay turns on.</para>
    /// <para>Expected outcome: Inside a battle, the battle sentence when the client does not show it, the busy sentence while it is busy, else null. Outside one, the guest sentence, then the busy sentence, or null. Whether there are turns or beats is known only from the host's answer.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null input.</para>
    /// </remarks>
    /// <param name="input">The facts.</param>
    public static string? Refusal(ReplayInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.InBattle)
        {
            return !input.ShowsBattle ? InsideBattle : input.BeatBusy ? WhileResolving : null;
        }

        if (input.GuestAfterEnd)
        {
            return GuestAfterEnd;
        }

        return input.Resolving ? WhileResolving : null;
    }

    /// <summary>Decides the menu entry Playback.</summary>
    /// <remarks>
    /// <para>Purpose: The entry is enabled while replay may start, and also while it is on, so it can be turned off.</para>
    /// <para>When to use: By the game menu.</para>
    /// <para>Expected outcome: The reference's tip when enabled, and the refusal when not.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null input.</para>
    /// </remarks>
    /// <param name="input">The facts.</param>
    public static Availability Playback(ReplayInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        string? refusal = input.ReplayOn ? null : Refusal(input);
        return new Availability(refusal is null, refusal ?? PlaybackTip);
    }
}
