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
    /// <summary>The host name or address as typed. Never logged.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the host name or address as typed. Never logged.</para>
    /// <para>When to use: Set it when a <see cref="RecentGame"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Host { get; init; }

    /// <summary>The port.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the port.</para>
    /// <para>When to use: Set it when a <see cref="RecentGame"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Port { get; init; }

    /// <summary>The name the player used there.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the name the player used there.</para>
    /// <para>When to use: Set it when a <see cref="RecentGame"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Name { get; init; }

    /// <summary>When the game was last joined.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies when the game was last joined.</para>
    /// <para>When to use: Set it when a <see cref="RecentGame"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required DateTimeOffset LastUsed { get; init; }

    /// <summary>The ID of the host's run that issued the token, or null with no token.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the ID of the host's run that issued the token, or null with no token.</para>
    /// <para>When to use: Set it when a <see cref="RecentGame"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required byte[]? RunId { get; init; }

    /// <summary>The player's ID in that run, or null with no token.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the player's ID in that run, or null with no token.</para>
    /// <para>When to use: Set it when a <see cref="RecentGame"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? PlayerId { get; init; }

    /// <summary>The token that proves the player, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the token that proves the player, or null.</para>
    /// <para>When to use: Set it when a <see cref="RecentGame"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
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
