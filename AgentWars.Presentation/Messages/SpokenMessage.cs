using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Messages;

/// <summary>A message that one side wrote to another.</summary>
/// <remarks>
/// <para>Purpose: The client's copy of a message line, without the host's type.</para>
/// <para>When to use: By <see cref="CommanderSpeech"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="From">The writer.</param>
/// <param name="To">The recipient. A message with no recipient is Public and is not a commander's line.</param>
/// <param name="Turn">The turn it was written on.</param>
/// <param name="Text">The text.</param>
public sealed record SpokenMessage(SeatId From, SeatId To, int Turn, string Text)
{
    /// <summary>Whether the message was written during a tactical battle.</summary>
    /// <remarks>
    /// <para>Purpose: Reports file a battle's messages under the beat's tag, apart from the turn's.</para>
    /// <para>When to use: Set from the host's mark on the line.</para>
    /// <para>Expected outcome: False for a message of a turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool InBattle { get; init; }

    /// <summary>The ID of the battle that the client had on screen when the message arrived, or null when it knows none.</summary>
    /// <remarks>
    /// <para>Purpose: Two battles of one turn can both reach the same beat, so the beat alone cannot key an entry.</para>
    /// <para>When to use: Read with <see cref="Beat"/>.</para>
    /// <para>Expected outcome: Null for a client that cannot see the hex or reads an old message.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? BattleId { get; init; }

    /// <summary>The beat of that battle, or null when unknown.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the "B{n}" tag.</para>
    /// <para>When to use: Read with <see cref="BattleId"/>.</para>
    /// <para>Expected outcome: A beat from 1, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? Beat { get; init; }

    /// <summary>Gives a live battle message its battle and beat.</summary>
    /// <remarks>
    /// <para>Purpose: The host says only that a message came from a battle. A message that arrives now belongs to the battle that is open now, but a message of the history, as after a load, can come from any earlier battle or beat.</para>
    /// <para>When to use: For each message line that arrives.</para>
    /// <para>Expected outcome: The battle and beat for a live line of the open battle's turn. An old line, or one of another turn, names neither and is filed under its turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="newest">The newest battle view that arrived, or null.</param>
    /// <param name="isHistory">Whether the line is part of a history that the host sends again.</param>
    /// <returns>The message.</returns>
    public SpokenMessage PlacedIn(BattlePlace? newest, bool isHistory) =>
        InBattle && !isHistory && newest is { } place && place.Turn == Turn ? this with { BattleId = place.Battle, Beat = place.Beat } : this;
}
