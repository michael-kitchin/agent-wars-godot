namespace AgentWars.Presentation.Chat;

/// <summary>The conditions that decide whether the chat panel shows.</summary>
/// <remarks>
/// <para>Purpose: Ports the input of <c>chatPanelShouldShow</c>.</para>
/// <para>When to use: Built each frame by the match's chat.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record ChatVisibilityInput
{
    /// <summary>Whether a match is on screen.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing shows without a match.</para>
    /// <para>When to use: By <see cref="ChatVisibility.ShouldShow"/>.</para>
    /// <para>Expected outcome: Set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool MatchOnScreen { get; init; }

    /// <summary>Whether a turn is played back or waits to be.</summary>
    /// <remarks>
    /// <para>Purpose: Playback hides the panel.</para>
    /// <para>When to use: By <see cref="ChatVisibility.ShouldShow"/>.</para>
    /// <para>Expected outcome: Set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool PlaybackRunning { get; init; }

    /// <summary>Whether the map toast shows.</summary>
    /// <remarks>
    /// <para>Purpose: The toast takes the panel's place.</para>
    /// <para>When to use: By <see cref="ChatVisibility.ShouldShow"/>.</para>
    /// <para>Expected outcome: Set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool MapToastShowing { get; init; }

    /// <summary>Whether the next turn starts when every commander is ready.</summary>
    /// <remarks>
    /// <para>Purpose: Automatic turns leave no time to write.</para>
    /// <para>When to use: By <see cref="ChatVisibility.ShouldShow"/>.</para>
    /// <para>Expected outcome: Set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool AutoAdvance { get; init; }

    /// <summary>Whether the result screen or the knocked-out dialog shows.</summary>
    /// <remarks>
    /// <para>Purpose: Both lie over the map.</para>
    /// <para>When to use: By <see cref="ChatVisibility.ShouldShow"/>.</para>
    /// <para>Expected outcome: Set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool EndScreenShowing { get; init; }

    /// <summary>Whether anyone can message or be read.</summary>
    /// <remarks>
    /// <para>Purpose: The result of <see cref="ChatVisibility.MessagingAvailable"/>.</para>
    /// <para>When to use: By <see cref="ChatVisibility.ShouldShow"/>.</para>
    /// <para>Expected outcome: Set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool MessagingAvailable { get; init; }
}

/// <summary>Decides when the chat panel may be on screen.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>chatPanelShouldShow</c> and <c>chatMessagingAvailable</c>.</para>
/// <para>When to use: Each frame, by the match's chat.</para>
/// <para>Expected outcome: Pure functions.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ChatVisibility
{
    /// <summary>Tells whether the panel may show.</summary>
    /// <remarks>
    /// <para>Purpose: Playback, the toast, automatic turns, an end screen and a match with nobody to message each hide it.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: True only when a match is on screen and none of those holds.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null input.</para>
    /// </remarks>
    /// <param name="input">The conditions.</param>
    public static bool ShouldShow(ChatVisibilityInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        return input.MatchOnScreen && !input.PlaybackRunning && !input.MapToastShowing && !input.AutoAdvance && !input.EndScreenShowing && input.MessagingAvailable;
    }

    /// <summary>Tells whether anyone can message or be read.</summary>
    /// <remarks>
    /// <para>Purpose: With AI messages off and every human out there is nobody to write to and nothing to read.</para>
    /// <para>When to use: By the match's chat, from the view.</para>
    /// <para>Expected outcome: True when AI messages are on or a human seat is still active.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="aiMessages">Whether AI commanders talk to each other.</param>
    /// <param name="humanSeatActive">Whether a human seat is still in the match.</param>
    public static bool MessagingAvailable(bool aiMessages, bool humanSeatActive) => aiMessages || humanSeatActive;
}
