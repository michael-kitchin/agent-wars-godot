namespace AgentWars.Presentation.Players;

/// <summary>Words every way that a joined player's connection can end.</summary>
/// <remarks>
/// <para>Purpose: A player who is cut off, removed or let go must never find an ordinary match on screen. Every cause gets a sentence that says what happened and a way out.</para>
/// <para>When to use: When the connection of a joined match has ended for good, for the banner and for the stopped dialog.</para>
/// <para>Expected outcome: A <see cref="ConnectionEndView"/> with the label Leave match for each cause.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ConnectionEndText
{
    /// <summary>The label of the button that leaves.</summary>
    public const string LeaveLabel = "Leave match";

    /// <summary>The label of the button that tries to connect again.</summary>
    public const string RetryLabel = "Try again";

    /// <summary>Words one cause.</summary>
    /// <remarks>
    /// <para>Purpose: One place for the sentences.</para>
    /// <para>When to use: Whenever an end is shown.</para>
    /// <para>Expected outcome: The view for the cause.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cause">Why the connection ended.</param>
    public static ConnectionEndView Of(ConnectionEndCause cause) => cause switch
    {
        ConnectionEndCause.HostLeft => View("The host left the game.", "The host closed the game, so the match ended for everyone. Leave to go back to the title screen."),
        ConnectionEndCause.MatchOver => View("The match is over.", "The host has closed the connection after the result. Leave to go back to the title screen."),
        ConnectionEndCause.Removed => View("The host removed you from the match.", "Your seat is no longer yours, and the host may have given it to someone else. Leave to go back to the title screen."),
        ConnectionEndCause.Replaced => View("You joined from another computer.", "That computer took the place of this one, so this one was disconnected. Leave to go back to the title screen."),
        ConnectionEndCause.HostStopped => View("The host has stopped.", "The program that hosts the match was closed, so the match ended for everyone. Leave to go back to the title screen."),
        ConnectionEndCause.NoSeat => View("No seat was open for you.", "The host let you go because you held no seat. Leave to go back to the title screen."),
        ConnectionEndCause.HostFailed => View("An error on the host ended the match.", "The host's log has the details. Leave to go back to the title screen."),
        ConnectionEndCause.GaveUp => new ConnectionEndView("The connection to the host could not be restored.", "Every attempt failed. The host keeps your seat until it removes you, so you can try again or leave.", LeaveLabel, true),
        _ => View("The connection to the host was lost.", "The host did not say why. Leave to go back to the title screen."),
    };

    private static ConnectionEndView View(string title, string text) => new(title, text, LeaveLabel, false);
}
