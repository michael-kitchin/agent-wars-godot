using AgentWars.Presentation.Players;

namespace AgentWars.Presentation.Network;

/// <summary>The sentence under the result for a guest whose connection ended for good.</summary>
/// <remarks>
/// <para>Purpose: A guest at the results who was waiting for the host's next lobby must be told, in one sentence, what happened and what they can do, whatever the cause.</para>
/// <para>When to use: By <see cref="NetworkResultBar.Of"/> once the connection of a finished joined match is gone.</para>
/// <para>Expected outcome: The cause's title from <see cref="ConnectionEndText"/>, then the way on. A seat that is no longer kept says so and offers joining again for another seat.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ResultEndText
{
    /// <summary>The way back to the title screen, as the game menu offers it.</summary>
    private const string LeaveWay = "Leave from the game menu to go back to the title screen.";

    /// <summary>Words one cause.</summary>
    /// <remarks>
    /// <para>Purpose: One place for the strip's sentence.</para>
    /// <para>When to use: Whenever the strip shows for an ended connection.</para>
    /// <para>Expected outcome: One sentence for every cause, always with a way out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cause">Why the connection ended.</param>
    public static string Of(ConnectionEndCause cause) => cause switch
    {
        ConnectionEndCause.Removed or ConnectionEndCause.NoSeat => "Your seat is no longer kept for you. You can join again for another seat from Join multiplayer, or leave from the game menu to go back to the title screen.",
        ConnectionEndCause.HostFailed => $"{ConnectionEndText.Of(cause).Title} The host's log has the details. {LeaveWay}",
        ConnectionEndCause.GaveUp => $"{ConnectionEndText.Of(cause).Title} You can join again from Recent games, or leave from the game menu to go back to the title screen.",
        _ => $"{ConnectionEndText.Of(cause).Title} {LeaveWay}",
    };
}
