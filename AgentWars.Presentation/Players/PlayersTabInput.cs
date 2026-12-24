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
    /// <summary>The seats of the match, one row each.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the rows that the Players tab words.</para>
    /// <para>When to use: <see cref="PlayersFeedModel"/> sets it from the feed's seats; <see cref="PlayersTabModel.Of"/> orders them by seat and words each.</para>
    /// <para>Expected outcome: One <see cref="PlayerRowInput"/> for each seat, in any order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<PlayerRowInput> Rows { get; init; }

    /// <summary>Whether this client has the controls of the player in control.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether the copy and save buttons and each row's seat controls are offered.</para>
    /// <para>When to use: <see cref="PlayersFeedModel"/> sets it from the feed context; <see cref="PlayersTabModel.Of"/> reads it.</para>
    /// <para>Expected outcome: True offers the controls; false shows the tab without them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool YouControl { get; init; }

    /// <summary>Whether this client is the host player's own.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether the door controls and the closed-door note are offered, and when the join address may be copied.</para>
    /// <para>When to use: <see cref="PlayersFeedModel"/> sets it when this computer hosts and the host is not dedicated; <see cref="PlayersTabModel.Of"/> reads it.</para>
    /// <para>Expected outcome: True on the hosting computer with a player; false on a guest and on a dedicated host.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool YouHost { get; init; }

    /// <summary>Whether the host has no player of its own.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves out the door controls and the closed-door note when nobody plays at the host.</para>
    /// <para>When to use: <see cref="PlayersFeedModel"/> sets it from the feed context; <see cref="PlayersTabModel.Of"/> reads it.</para>
    /// <para>Expected outcome: True for a dedicated host; false otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Dedicated { get; init; }

    /// <summary>Whether the host's door is open, which the host player's own client knows.</summary>
    /// <remarks>
    /// <para>Purpose: Chooses between the open and stop buttons and the closed-door note, and allows the host player to copy the join address.</para>
    /// <para>When to use: <see cref="PlayersFeedModel"/> sets it from the feed context; <see cref="PlayersTabModel.Of"/> reads it.</para>
    /// <para>Expected outcome: True while players can join; false while the door is closed, and on a guest, where it is not read.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool DoorOpen { get; init; }

    /// <summary>The address players join by, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether the copy button works.</para>
    /// <para>When to use: <see cref="PlayersFeedModel"/> sets it from the feed context; <see cref="PlayersTabModel.Of"/> reads it.</para>
    /// <para>Expected outcome: A host name or address with its port; null disables the copy button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? JoinAddress { get; init; }

    /// <summary>Whether the match is paused.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the pause into the Players tab's input.</para>
    /// <para>When to use: <see cref="PlayersFeedModel"/> sets it from the feed's pause; <see cref="PlayersTabModel.Of"/> does not read it yet, because each row's waiting flag gives the pause.</para>
    /// <para>Expected outcome: True while the match is paused; false otherwise.</para>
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
