using System.Text;

namespace AgentWars.Host.Clients;

/// <summary>One host that the player joined before.</summary>
/// <remarks>
/// <para>Purpose: Lets the title screen offer "Rejoin" when a token is kept and "Join" when it is not. It never holds the password.</para>
/// <para>When to use: Made by <see cref="RecentGames"/> and by the code that remembers a joined game.</para>
/// <para>Expected outcome: A value with the address as the player typed it, the name used there, when it was last used and, for a player who held a seat, the run's ID, the player's ID and the token.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record RecentGame
{
    /// <summary>The host name or address that the player typed.</summary>
    /// <remarks>
    /// <para>Purpose: Names the game to join again and, with the port, tells one entry from another; it is never logged.</para>
    /// <para>When to use: Set by <see cref="RecentGames.Remember"/> after a sign-in through <see cref="RemoteConnection"/>, or when the recent games file is read; read by the client's join flow and the title screen's list of recent games.</para>
    /// <para>Expected outcome: Text of 1 to <see cref="AgentWars.Core.Network.HostAddress.MaxTextLength"/> characters; hosts match without regard to case.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Host { get; init; }

    /// <summary>The port of the host.</summary>
    /// <remarks>
    /// <para>Purpose: Completes the address, so that two games on one host stay two entries.</para>
    /// <para>When to use: Set by <see cref="RecentGames.Remember"/> after a sign-in through <see cref="RemoteConnection"/>, or when the recent games file is read; read by the client's join flow and the list of recent games, which leaves out the default port.</para>
    /// <para>Expected outcome: A port from 1 to 65535.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Port { get; init; }

    /// <summary>The name that the player signed in with on that host.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the list of recent games say which name was used there.</para>
    /// <para>When to use: Set by <see cref="RecentGames.Remember"/> after a sign-in through <see cref="RemoteConnection"/>, or when the recent games file is read; read by the list of recent games.</para>
    /// <para>Expected outcome: At most 64 characters.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Name { get; init; }

    /// <summary>When the player last joined the game.</summary>
    /// <remarks>
    /// <para>Purpose: Orders the recent games, newest first, and gives the list its age text.</para>
    /// <para>When to use: Set by <see cref="RecentGames.Remember"/> from its clock, or when the file is read; read by the list of recent games.</para>
    /// <para>Expected outcome: A time with its offset; a new entry gets the current UTC time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required DateTimeOffset LastUsed { get; init; }

    /// <summary>The ID of the host's run that issued the token.</summary>
    /// <remarks>
    /// <para>Purpose: Ties the token to the run of the host that issued it, so the sign-in can name that run.</para>
    /// <para>When to use: Set by <see cref="RecentGames.Remember"/> after a sign-in through <see cref="RemoteConnection"/>, or when the recent games file is read; read by <see cref="HasToken"/> and <see cref="ToToken"/>.</para>
    /// <para>Expected outcome: Bytes, at most 128; null when the entry keeps no token.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required byte[]? RunId { get; init; }

    /// <summary>The player's ID in the run that issued the token.</summary>
    /// <remarks>
    /// <para>Purpose: Names the kept seat's player when the sign-in brings the token.</para>
    /// <para>When to use: Set by <see cref="RecentGames.Remember"/> after a sign-in through <see cref="RemoteConnection"/>, or when the recent games file is read; read by <see cref="HasToken"/> and <see cref="ToToken"/>.</para>
    /// <para>Expected outcome: Text of at most 128 characters; null when the entry keeps no token.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? PlayerId { get; init; }

    /// <summary>The token that proves the player to the host's run.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the player rejoin a kept seat without the password.</para>
    /// <para>When to use: Set by <see cref="RecentGames.Remember"/> after a sign-in through <see cref="RemoteConnection"/>, or when the recent games file is read; read by <see cref="HasToken"/> and <see cref="ToToken"/>.</para>
    /// <para>Expected outcome: Bytes, at most 128; null when the entry keeps no token, and an entry is only kept with all three token fields or none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required byte[]? Token { get; init; }

    /// <summary>Whether this entry can rejoin without a password.</summary>
    /// <remarks>
    /// <para>Purpose: The title screen shows Rejoin instead of Join.</para>
    /// <para>When to use: When the list is drawn.</para>
    /// <para>Expected outcome: True when the run, the player and the token are all kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool HasToken => RunId is { Length: > 0 } && !string.IsNullOrEmpty(PlayerId) && Token is { Length: > 0 };

    /// <summary>Makes the token that a sign-in brings.</summary>
    /// <remarks>
    /// <para>Purpose: Turns the kept fields into the value the sign-in takes.</para>
    /// <para>When to use: When the player chooses Rejoin.</para>
    /// <para>Expected outcome: The token, or null when this entry has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The token, or null.</returns>
    public RejoinToken? ToToken() => HasToken ? new RejoinToken(RunId!, PlayerId!, Token!) : null;

    /// <summary>Leaves the token out of the text of the entry.</summary>
    /// <remarks>
    /// <para>Purpose: A log line or a failing test must not quote the address or the token.</para>
    /// <para>When to use: By the compiler's text of a record.</para>
    /// <para>Expected outcome: Only the port and whether a token is kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="builder">The text so far.</param>
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Port = ").Append(Port).Append(", HasToken = ").Append(HasToken);
        return true;
    }
}
