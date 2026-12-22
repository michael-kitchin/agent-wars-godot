using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Diplomacy;

/// <summary>What one commander may read of the messages, stances and agreements of the match.</summary>
/// <remarks>
/// <para>Purpose: The commander's view holds the whole match state, so nothing else keeps a prompt from reading another side's messages. Every builder of a briefing, a prompt or a talk reads messages, stances and agreements only through this type, never through <c>state.Diplomacy</c>.</para>
/// <para>When to use: In every builder that writes text for a commander.</para>
/// <para>Expected outcome: An immutable value with the messages that the seat sent or received, its own stances and the agreements that it recorded itself. A message to Public, a message between other sides and an agreement that another side recorded are not in it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Messages">The messages that the seat sent or received, in order. A message to Public is left out.</param>
/// <param name="Stances">The stances that the seat holds, sorted by the side they are toward.</param>
/// <param name="Agreements">The agreements that the seat recorded, in the order of their numbers.</param>
public sealed record CommanderDiplomacy(ImmutableArray<SideMessage> Messages, ImmutableArray<SideStance> Stances, ImmutableArray<SideAgreement> Agreements)
{
    /// <summary>Reads what one seat may know.</summary>
    /// <remarks>
    /// <para>Purpose: Filters the match's messages, stances and agreements down to the seat's own.</para>
    /// <para>When to use: When a prompt or a briefing is built for a commander.</para>
    /// <para>Expected outcome: The seat's own messages, stances and agreements.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="seat">The commander's seat.</param>
    public static CommanderDiplomacy For(MatchState state, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(state);
        MatchDiplomacy diplomacy = state.Diplomacy;
        return new CommanderDiplomacy(
            [.. diplomacy.Messages.Where(message => message.To is not null && (message.From == seat || message.To == seat) && StandInMessages.MayHold(state, seat, message))],
            StanceRules.Of(diplomacy, seat),
            [.. diplomacy.Agreements.Where(agreement => agreement.Seat == seat).OrderBy(agreement => agreement.Id)]);
    }
}
