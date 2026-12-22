using AgentWars.Host.Protocol;

namespace AgentWars.Host.Clients;

/// <summary>The sentences of a lost or ended connection.</summary>
/// <remarks>
/// <para>Purpose: Holds the sentences that the console prints and that a client passes to its screens as strings, because the screens' models cannot see this assembly. None names an address or quotes the host.</para>
/// <para>When to use: By <see cref="RemoteConnection"/>.</para>
/// <para>Expected outcome: A short sentence for each way a connection can end.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class RemoteTexts
{
    /// <summary>Nothing answered at the address.</summary>
    public const string Unreachable = "No host answered at that address.";

    /// <summary>Something answered at the address, but no secure connection could be set up.</summary>
    public const string NotSecure = "Something answered at that address, but a secure connection could not be set up. It may not be an Agent Wars host.";

    /// <summary>The connection broke and the player has no seat to come back to.</summary>
    public const string LostWithoutSeat = "The connection to the host was lost.";

    /// <summary>Every attempt to come back failed.</summary>
    public const string GaveUp = "The connection to the host could not be restored.";

    /// <summary>Says why the host ended the connection.</summary>
    /// <remarks>
    /// <para>Purpose: One sentence for each goodbye reason.</para>
    /// <para>When to use: When a goodbye has arrived.</para>
    /// <para>Expected outcome: A sentence, also for a reason this version does not know.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reason">The host's reason.</param>
    public static string For(GoodbyeReason reason) => reason switch
    {
        GoodbyeReason.HostLeft => "The host left the game.",
        GoodbyeReason.MatchOver => "The match is over.",
        GoodbyeReason.Removed => "The host removed you from the match.",
        GoodbyeReason.Replaced => "You joined from another computer, which took the place of this one.",
        GoodbyeReason.HostStopped => "The host has stopped.",
        GoodbyeReason.NoSeat => "No seat was open for you, so the host let you go.",
        GoodbyeReason.HostFailed => "An error on the host ended the match. The host's log has the details.",
        _ => "The host ended the connection.",
    };

    /// <summary>Says why the host ended the connection, for the player whose own computer ran the match.</summary>
    /// <remarks>
    /// <para>Purpose: The player whose own computer ran the match reads the client's sentence about an error, which points to their own log, so this gives no sentence for a failed match.</para>
    /// <para>When to use: By a client that plays on the host's own computer, when a goodbye has arrived.</para>
    /// <para>Expected outcome: Null for <see cref="GoodbyeReason.HostFailed"/>, and <see cref="For"/> for every other reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reason">The host's reason.</param>
    public static string? ForStopped(GoodbyeReason reason) => reason == GoodbyeReason.HostFailed ? null : For(reason);

    /// <summary>Says whether a goodbye makes the token worthless.</summary>
    /// <remarks>
    /// <para>Purpose: A player who was removed, or whose host left or stopped, cannot rejoin that seat. A match that is over is different: the host can open the lobby again and the token still opens it. A replaced connection belongs to the same player, who still holds the token elsewhere.</para>
    /// <para>When to use: When a goodbye has arrived, to decide what the list of recent games keeps.</para>
    /// <para>Expected outcome: True for removed, host left, host stopped and host failed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reason">The host's reason.</param>
    public static bool ForgetsToken(GoodbyeReason reason) => reason is GoodbyeReason.Removed or GoodbyeReason.HostLeft or GoodbyeReason.HostStopped or GoodbyeReason.HostFailed;
}
