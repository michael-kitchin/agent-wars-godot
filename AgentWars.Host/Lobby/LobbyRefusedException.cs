namespace AgentWars.Host.Lobby;

/// <summary>A lobby cannot be made.</summary>
/// <remarks>
/// <para>Purpose: Carries the one sentence that tells why, for example that a finished match has nothing left to host.</para>
/// <para>When to use: When the host cannot open a lobby for what it was given.</para>
/// <para>Expected outcome: The message is one sentence with no path, which a client may show the player as it is.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LobbyRefusedException(string message) : Exception(message)
{
    /// <summary>The sentence for a saved match that has ended.</summary>
    /// <remarks>
    /// <para>Purpose: The lobby's own refusal and the load dialog's say the same words.</para>
    /// <para>When to use: When a finished match is given to a lobby.</para>
    /// <para>Expected outcome: One sentence with no path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string FinishedMatch = "This match is finished, so it cannot be played on.";
}
