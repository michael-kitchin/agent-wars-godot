namespace AgentWars.Presentation.Players;

/// <summary>Words the questions of Leave match and Quit.</summary>
/// <remarks>
/// <para>Purpose: Leaving means different things for a solo player, a guest and a host with guests.</para>
/// <para>When to use: When the game menu's Leave match or Quit is chosen while a match runs.</para>
/// <para>Expected outcome: A <see cref="ConfirmText"/> for a guest or a host. Solo play asks nothing (see <see cref="Asks"/>).</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class LeaveMatchText
{
    /// <summary>The heading of the leave question.</summary>
    public const string LeaveHeading = "Leave this match?";

    /// <summary>The heading of the quit question.</summary>
    public const string QuitHeading = "Quit Agent Wars?";

    /// <summary>Words Leave match.</summary>
    /// <remarks>
    /// <para>Purpose: The question for the kind of client.</para>
    /// <para>When to use: When Leave match is chosen.</para>
    /// <para>Expected outcome: A guest keeps the seat, a host with guests ends the match for everyone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">What this client is.</param>
    public static ConfirmText Leave(LeaveKind kind) => new(LeaveHeading, BodyOf(kind), "Leave match");

    /// <summary>Words Quit.</summary>
    /// <remarks>
    /// <para>Purpose: The question for the kind of client.</para>
    /// <para>When to use: When Quit is chosen.</para>
    /// <para>Expected outcome: The same sentence as <see cref="Leave"/> with the Quit button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">What this client is.</param>
    public static ConfirmText Quit(LeaveKind kind) => new(QuitHeading, BodyOf(kind), "Quit");

    private static string BodyOf(LeaveKind kind) => kind switch
    {
        LeaveKind.Guest => "Your seat is kept for you, so you can come back to it from Recent games while the match runs. Until then the host's options decide what your side does.",
        LeaveKind.HostWithGuests => "The match ends for everyone, and the players who joined are sent back. It is saved, and the host can load it again later.",
        _ => string.Empty,
    };

    /// <summary>Says whether leaving or quitting asks a question first.</summary>
    /// <remarks>
    /// <para>Purpose: Solo play asks none, because the match is saved and loads again. A match between computers asks, because others are involved.</para>
    /// <para>When to use: Before <see cref="Leave"/> or <see cref="Quit"/> would be shown.</para>
    /// <para>Expected outcome: False for <see cref="LeaveKind.Solo"/>, true for the others.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">Whether the match is solo, or the player is a guest or the host.</param>
    public static bool Asks(LeaveKind kind) => kind != LeaveKind.Solo;
}
