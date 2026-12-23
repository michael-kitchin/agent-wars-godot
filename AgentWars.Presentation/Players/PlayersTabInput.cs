using System.Collections.Immutable;

namespace AgentWars.Presentation.Players;

/// <summary>What the Players tab is made from.</summary>
/// <remarks>
/// <para>Purpose: Input of <see cref="PlayersTabModel"/>.</para>
/// <para>When to use: Built by the client's adapter.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record PlayersTabInput
{
    /// <summary>The seats.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the seats.</para>
    /// <para>When to use: Set it when a <see cref="PlayersTabInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<PlayerRowInput> Rows { get; init; }

    /// <summary>Whether this client has the player controls.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether this client has the player controls.</para>
    /// <para>When to use: Set it when a <see cref="PlayersTabInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool YouControl { get; init; }

    /// <summary>Whether this client is the host player's own.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether this client is the host player's own.</para>
    /// <para>When to use: Set it when a <see cref="PlayersTabInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool YouHost { get; init; }

    /// <summary>Whether the host has no player of its own.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the host has no player of its own.</para>
    /// <para>When to use: Set it when a <see cref="PlayersTabInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Dedicated { get; init; }

    /// <summary>Whether the host's door is open, which the host player's own client knows.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the host's door is open, which the host player's own client knows.</para>
    /// <para>When to use: Set it when a <see cref="PlayersTabInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool DoorOpen { get; init; }

    /// <summary>The address players join by, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the address players join by, or null.</para>
    /// <para>When to use: Set it when a <see cref="PlayersTabInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? JoinAddress { get; init; }

    /// <summary>Whether the match is paused.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the match is paused.</para>
    /// <para>When to use: Set it when a <see cref="PlayersTabInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Paused { get; init; }

    /// <summary>The client's own clock now, in milliseconds.</summary>
    /// <remarks>
    /// <para>Purpose: The rows' elapsed times are this minus the moment they began, so the clocks of the host and the client never meet.</para>
    /// <para>When to use: Set by the caller each time the tab is drawn.</para>
    /// <para>Expected outcome: Zero when not set, which words every elapsed time as 0:00.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public long NowMilliseconds { get; init; }
}
