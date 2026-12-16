using AgentWars.Core.Seats;

namespace AgentWars.Core.Diplomacy;

/// <summary>A message that has gone out.</summary>
/// <remarks>
/// <para>Purpose: Ports a sent row of <c>side_messages</c>: who wrote it, to whom, what it said, in which turn, and whether the recipient has read it.</para>
/// <para>When to use: In <see cref="MatchDiplomacy.Messages"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The number of the message. It orders the messages and is never shown to a player, because gaps in it would show how many hidden messages exist.</param>
/// <param name="From">The sender.</param>
/// <param name="To">The recipient, or null for a message to the Public channel.</param>
/// <param name="Text">The cleaned text.</param>
/// <param name="TurnNumber">The turn in which it was delivered.</param>
/// <param name="IsSeen">Whether the recipient has read it.</param>
public sealed record SideMessage(int Id, SeatId From, SeatId? To, string Text, int TurnNumber, bool IsSeen)
{
    /// <summary>The battle that the message was written in, or null for a message of a turn.</summary>
    /// <remarks>
    /// <para>Purpose: The reference stores a message of a battle with the tactical scope, the battle and the beat. The port keeps the battle and the beat in memory only, until the match file stores them, so a saved match forgets them.</para>
    /// <para>When to use: Set when a battle's talk is stored, and read when the message is shown or delivered.</para>
    /// <para>Expected outcome: A battle id for a message written in a battle, and null otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Battles.BattleId? Battle { get; init; }

    /// <summary>The beat of the battle that the message was written in, or 0.</summary>
    /// <remarks>
    /// <para>Purpose: Goes with <see cref="Battle"/>.</para>
    /// <para>When to use: Read with the battle.</para>
    /// <para>Expected outcome: A beat number from 1 for a message written in a battle, and 0 otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Beat { get; init; }
}
