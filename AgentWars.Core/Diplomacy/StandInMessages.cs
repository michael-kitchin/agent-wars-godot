using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Diplomacy;

/// <summary>Marks the messages that a stand-in commander sends or receives, and keeps from it the messages of the player it stands in for.</summary>
/// <remarks>
/// <para>Purpose: A seat that the stand-in plays belongs to a person, who reads everything the seat sent or received. The stand-in itself must hold only what was written to or by it, so it never sees Public, the player's earlier messages or a direct message from another human, which waits for the player.</para>
/// <para>When to use: When a message is stored (<see cref="Stamp"/>), and when a commander's own history is read (<see cref="MayHold"/>).</para>
/// <para>Expected outcome: A stored message says whether its sender and its recipient were played by the stand-in at that time, and a stand-in's history holds only messages that carry its mark.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StandInMessages
{
    /// <summary>Marks sent messages with who plays each seat now, in the state and in the list.</summary>
    /// <remarks>
    /// <para>Purpose: The mark is written when the message is stored, from who plays each seat then, and never changes afterwards.</para>
    /// <para>When to use: Right after messages were added to the diplomacy.</para>
    /// <para>Expected outcome: The diplomacy and the list with <see cref="SideMessage.FromStandIn"/> and <see cref="SideMessage.ToStandIn"/> set. The same values when no seat of the messages is played by the stand-in.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="state">The match, which says who plays each seat now.</param>
    /// <param name="diplomacy">The diplomacy that holds the new messages.</param>
    /// <param name="sent">The messages that were just stored.</param>
    public static (MatchDiplomacy Diplomacy, ImmutableArray<SideMessage> Sent) Stamp(MatchState state, MatchDiplomacy diplomacy, ImmutableArray<SideMessage> sent)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(diplomacy);
        if (!state.Seats.Any(seat => seat.IsStandIn) || sent.IsDefaultOrEmpty)
        {
            return (diplomacy, sent);
        }

        ImmutableArray<SideMessage> stamped =
        [
            .. sent.Select(message => message with
            {
                FromStandIn = state.Seats.Any(seat => seat.Id == message.From && seat.IsStandIn),
                ToStandIn = message.To is { } to && state.Seats.Any(seat => seat.Id == to && seat.IsStandIn),
            }),
        ];
        Dictionary<int, SideMessage> byId = stamped.ToDictionary(message => message.Id);
        return (diplomacy with { Messages = [.. diplomacy.Messages.Select(message => byId.GetValueOrDefault(message.Id, message))] }, stamped);
    }

    /// <summary>Tells whether a seat's own commander may hold a message in its history.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that is not played by the stand-in holds every message it sent or received. A stand-in holds only the messages with its mark, and none from a human.</para>
    /// <para>When to use: By every builder of a commander's message history, after the message is known to be to or from the seat.</para>
    /// <para>Expected outcome: True for a message of a seat that the stand-in does not play. For a stand-in seat, true when its own mark is on the message and the other side is not a person writing as a person.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat whose commander reads.</param>
    /// <param name="message">A message to or from the seat.</param>
    public static bool MayHold(MatchState state, SeatId seat, SideMessage message)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(message);
        if (!state.Seats.Any(candidate => candidate.Id == seat && candidate.IsStandIn))
        {
            return true;
        }

        if (message.To is null)
        {
            return false;
        }

        bool ownMark = message.From == seat ? message.FromStandIn : message.ToStandIn;
        SeatId other = message.From == seat ? message.To.Value : message.From;
        bool fromHuman = message.From != seat && state.Seats.Any(candidate => candidate.Id == other && candidate.Kind == SeatKind.Human);
        return ownMark && !fromHuman;
    }
}
