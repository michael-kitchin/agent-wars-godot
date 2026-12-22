namespace AgentWars.Presentation.Players;

/// <summary>Words the questions of Leave match and Quit.</summary>
/// <remarks>
/// <para>Purpose: Leaving means different things for a solo player, a guest and a host with guests.</para>
/// <para>When to use: When the game menu's Leave match or Quit is chosen while a match runs.</para>
/// <para>Expected outcome: A <see cref="ConfirmText"/>. Solo keeps today's words.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class LeaveMatchText
{
    /// <summary>The heading of the leave question.</summary>
    public const string LeaveHeading = "Leave this match?";

    /// <summary>The heading of the quit question.</summary>
    public const string QuitHeading = "Quit Agent Wars?";

    /// <summary>Today's sentence for a solo match.</summary>
    public const string SoloBody = "The match ends and cannot be opened again in this version.";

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
        _ => SoloBody,
    };
}
