using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Chat;

/// <summary>Which tab of the chat panel.</summary>
/// <remarks>
/// <para>Purpose: A tab is Public or one seat, and the same value is the recipient of what is written.</para>
/// <para>When to use: To choose a tab, count its unread lines and address a draft.</para>
/// <para>Expected outcome: An immutable value that compares by its seat.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat of the tab, or null for Public.</param>
public readonly record struct ChatTabKey(SeatId? Seat)
{
    /// <summary>The Public tab.</summary>
    /// <remarks>
    /// <para>Purpose: Public has no seat.</para>
    /// <para>When to use: Where the Public channel is meant.</para>
    /// <para>Expected outcome: A key with no seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ChatTabKey Public { get; } = new(null);

    /// <summary>The tab of one seat.</summary>
    /// <remarks>
    /// <para>Purpose: Reads better than the constructor.</para>
    /// <para>When to use: Where a seat's tab is meant.</para>
    /// <para>Expected outcome: A key with that seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public static ChatTabKey Of(SeatId seat) => new(seat);
}

/// <summary>One tab as the panel draws it.</summary>
/// <remarks>
/// <para>Purpose: The label, the flag number, the unread count and whether the viewer may write there.</para>
/// <para>When to use: Returned by <see cref="ChatPanelState.Tabs"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Key">Which tab.</param>
/// <param name="Label">The name on the tab.</param>
/// <param name="SeatNumber">The number for the flag, or null for Public.</param>
/// <param name="Unread">The lines that arrived since the tab was last read.</param>
/// <param name="Writable">Whether the viewer may write there now.</param>
public sealed record ChatTab(ChatTabKey Key, string Label, int? SeatNumber, int Unread, bool Writable);
