using AgentWars.Core.Seats;

namespace AgentWars.Host.Commanders;

/// <summary>One thing the client has not read yet about the commanders.</summary>
/// <remarks>
/// <para>Purpose: A status change, a line of the activity log or a stop reason, in the order they happened.</para>
/// <para>When to use: Read through <see cref="CommanderNews.TryRead"/>.</para>
/// <para>Expected outcome: An immutable value. It holds no prompt, reply, message or key.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">Which members are filled.</param>
/// <param name="At">When it happened, by the host's clock.</param>
public sealed record CommanderNewsItem(CommanderNewsKind Kind, DateTimeOffset At)
{
    /// <summary>The seat the item is about, or null for a line that belongs to no seat.</summary>
    /// <remarks>
    /// <para>Purpose: The activity log filters by seat.</para>
    /// <para>When to use: Read it for a status or a line.</para>
    /// <para>Expected outcome: Set for a status.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatId? Seat { get; init; }

    /// <summary>The new status of the seat.</summary>
    /// <remarks>
    /// <para>Purpose: The whole status, so the client replaces what it had.</para>
    /// <para>When to use: Read it when <see cref="Kind"/> is Status.</para>
    /// <para>Expected outcome: Null for the other kinds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CommanderStatus? Status { get; init; }

    /// <summary>The text of a line or of a stop reason.</summary>
    /// <remarks>
    /// <para>Purpose: What the log shows after the time.</para>
    /// <para>When to use: Read it when <see cref="Kind"/> is Line or Stopped.</para>
    /// <para>Expected outcome: Counts and fixed sentences only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Text { get; init; }

    /// <summary>Whether the line is an error line.</summary>
    /// <remarks>
    /// <para>Purpose: Error lines use the light red of the chrome.</para>
    /// <para>When to use: Read it for a line.</para>
    /// <para>Expected outcome: False for an ordinary line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsError { get; init; }
}
