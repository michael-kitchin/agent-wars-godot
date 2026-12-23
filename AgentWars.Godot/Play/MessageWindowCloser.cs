using AgentWars.Presentation.Messages;

namespace AgentWars.Godot.Play;

/// <summary>Closes the commanders' message window and the map toast when the player starts planning.</summary>
/// <remarks>
/// <para>Purpose: The reference hides both toasts when the selected units change, when the build popup opens, when ranged, air or missile aiming begins and when a battle opens. This reads those four from the match each frame and calls the window's dismissal.</para>
/// <para>When to use: Made once for a match and handed to <see cref="MatchMessages.Closer"/>.</para>
/// <para>Expected outcome: The window and the toast close once for each such change.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class MessageWindowCloser
{
    /// <summary>Makes the closer's per-frame check.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the last look of the planning state with the check.</para>
    /// <para>When to use: Once, when the match screen is built.</para>
    /// <para>Expected outcome: A function that dismisses the window when a trigger fires.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="messages">The messages, which hold the window.</param>
    /// <param name="chrome">The match screen.</param>
    /// <param name="battles">The match's battles, which hold the theater.</param>
    public static Action For(MatchMessages messages, MatchChrome chrome, MatchBattles battles)
    {
        var triggers = new MessageWindowTriggers();
        return () =>
        {
            if (triggers.Observe(battles.Theater.Selection.Units, battles.Theater.Aim, chrome.PopupOpen, battles.Newest is not null))
            {
                messages.Dismiss();
            }
        };
    }
}
