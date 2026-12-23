using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Diplomacy;

/// <summary>The changes to messages and drafts.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>sideMessageStore.ts</c> and <c>sideMessageDrafts.ts</c> as pure functions: each takes a <see cref="MatchDiplomacy"/> and returns a new one.</para>
/// <para>When to use: By the host when a message is written, cancelled or delivered, and by the views and prompts that read threads.</para>
/// <para>Expected outcome: A new value. The input is never changed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MessageRules
{
    /// <summary>Returns the number that the next message gets.</summary>
    /// <remarks>
    /// <para>Purpose: The reference numbers messages from 1 and never reuses a number, so the next one is one more than the highest.</para>
    /// <para>When to use: Before a message is added.</para>
    /// <para>Expected outcome: 1 for a match without messages, else one more than the highest number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="diplomacy">The state before the change.</param>
    public static int NextId(MatchDiplomacy diplomacy)
    {
        ArgumentNullException.ThrowIfNull(diplomacy);
        return diplomacy.Messages.IsEmpty ? 1 : diplomacy.Messages.Max(message => message.Id) + 1;
    }

    /// <summary>Adds a message that has gone out.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>insertSentSideMessage</c>.</para>
    /// <para>When to use: When a message is delivered.</para>
    /// <para>Expected outcome: The message is last, unseen, and has the next number. A message to Public has no recipient.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="diplomacy">The state before the change.</param>
    /// <param name="from">The sender.</param>
    /// <param name="to">The recipient, or null for Public.</param>
    /// <param name="text">The cleaned text.</param>
    /// <param name="turn">The turn of the delivery.</param>
    /// <param name="battle">The battle and beat that the message is written in, or null for a message of a turn.</param>
    /// <exception cref="ArgumentException">The message is to its own sender.</exception>
    public static (MatchDiplomacy Diplomacy, SideMessage Message) AddSent(MatchDiplomacy diplomacy, SeatId from, SeatId? to, string text, int turn, (Battles.BattleId Id, int Beat)? battle = null)
    {
        ArgumentNullException.ThrowIfNull(diplomacy);
        ArgumentNullException.ThrowIfNull(text);
        if (to == from)
        {
            throw new ArgumentException("A side cannot write to itself.", nameof(to));
        }

        var message = new SideMessage(NextId(diplomacy), from, to, text, turn, false) { Battle = battle?.Id, Beat = battle?.Beat ?? 0 };
        return (diplomacy with { Messages = diplomacy.Messages.Add(message) }, message);
    }

    /// <summary>Stages a draft.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>replaceStagedSideMessage</c>: a seat has one draft for each recipient and one for Public, and a new draft replaces the old one. The new one goes last, as in the reference, where it is a new row.</para>
    /// <para>When to use: When a player writes a message.</para>
    /// <para>Expected outcome: The draft is last, and no other draft of the same sender and recipient remains.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="diplomacy">The state before the change.</param>
    /// <param name="from">The sender.</param>
    /// <param name="to">The recipient, or null for Public.</param>
    /// <param name="text">The cleaned text.</param>
    /// <exception cref="ArgumentException">The draft is to its own sender.</exception>
    public static MatchDiplomacy Stage(MatchDiplomacy diplomacy, SeatId from, SeatId? to, string text)
    {
        ArgumentNullException.ThrowIfNull(diplomacy);
        ArgumentNullException.ThrowIfNull(text);
        if (to == from)
        {
            throw new ArgumentException("A side cannot write to itself.", nameof(to));
        }

        return diplomacy with { Drafts = [.. diplomacy.Drafts.Where(draft => !(draft.From == from && draft.To == to)), new MessageDraft(from, to, text)] };
    }

    /// <summary>Cancels a draft.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>deleteStagedSideMessage</c>.</para>
    /// <para>When to use: When a player takes back a draft.</para>
    /// <para>Expected outcome: No draft of the sender to the recipient remains. A draft that is not there changes nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="diplomacy">The state before the change.</param>
    /// <param name="from">The sender.</param>
    /// <param name="to">The recipient, or null for Public.</param>
    public static MatchDiplomacy Cancel(MatchDiplomacy diplomacy, SeatId from, SeatId? to)
    {
        ArgumentNullException.ThrowIfNull(diplomacy);
        return diplomacy with { Drafts = [.. diplomacy.Drafts.Where(draft => !(draft.From == from && draft.To == to))] };
    }

    /// <summary>Lists the drafts of one seat.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>listStagedSideMessages</c>.</para>
    /// <para>When to use: When a view or a check needs what a player holds back.</para>
    /// <para>Expected outcome: The drafts of the seat, in the order in which they were written.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="diplomacy">The state before the change.</param>
    /// <param name="seat">The sender.</param>
    public static ImmutableArray<MessageDraft> DraftsOf(MatchDiplomacy diplomacy, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(diplomacy);
        return [.. diplomacy.Drafts.Where(draft => draft.From == seat)];
    }

    /// <summary>Sends the drafts of some seats.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>sendStagedSideMessages</c>: every draft of a seat becomes a message with the next number, in the order in which it was written, and the seats are served in the order given.</para>
    /// <para>When to use: When a turn resolves.</para>
    /// <para>Expected outcome: The new state and the messages that went out, in order. The drafts of the other seats stay.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="diplomacy">The state before the change.</param>
    /// <param name="seats">The seats whose drafts go out, in order.</param>
    /// <param name="turn">The turn of the delivery.</param>
    /// <param name="battle">The battle and beat that the messages go out with, or null for a turn's delivery.</param>
    public static (MatchDiplomacy Diplomacy, ImmutableArray<SideMessage> Sent) Send(MatchDiplomacy diplomacy, IEnumerable<SeatId> seats, int turn, (Battles.BattleId Id, int Beat)? battle = null)
    {
        ArgumentNullException.ThrowIfNull(diplomacy);
        ArgumentNullException.ThrowIfNull(seats);
        GameLog.Debug("Sending the drafts of some seats for turn {0}", turn);
        ImmutableArray<SideMessage>.Builder sent = ImmutableArray.CreateBuilder<SideMessage>();
        MatchDiplomacy state = diplomacy;
        foreach (SeatId seat in seats)
        {
            foreach (MessageDraft draft in DraftsOf(state, seat))
            {
                (state, SideMessage message) = AddSent(state, draft.From, draft.To, draft.Text, turn, battle);
                sent.Add(message);
            }

            state = state with { Drafts = [.. state.Drafts.Where(draft => draft.From != seat)] };
        }

        return (state, sent.ToImmutable());
    }

    /// <summary>Marks messages as read.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>markSideMessagesSeen</c>.</para>
    /// <para>When to use: When a recipient has read messages.</para>
    /// <para>Expected outcome: The listed messages are seen. Numbers that no message has are ignored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="diplomacy">The state before the change.</param>
    /// <param name="ids">The numbers of the messages.</param>
    public static MatchDiplomacy MarkSeen(MatchDiplomacy diplomacy, IReadOnlyCollection<int> ids)
    {
        ArgumentNullException.ThrowIfNull(diplomacy);
        ArgumentNullException.ThrowIfNull(ids);
        return ids.Count == 0 ? diplomacy : diplomacy with { Messages = [.. diplomacy.Messages.Select(message => ids.Contains(message.Id) ? message with { IsSeen = true } : message)] };
    }

    /// <summary>Marks every message between two AI sides as read.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>markAiToAiSideMessagesSeen</c>: when AI messages are turned on, the messages from the time they were off do not count as unread. A message to Public is not between two AI sides.</para>
    /// <para>When to use: When AI messages are turned on.</para>
    /// <para>Expected outcome: Every unseen message whose sender and recipient are both not human is seen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="diplomacy">The state before the change.</param>
    /// <param name="isHuman">Tells whether a seat is a human seat.</param>
    public static MatchDiplomacy MarkAiToAiSeen(MatchDiplomacy diplomacy, Func<SeatId, bool> isHuman)
    {
        ArgumentNullException.ThrowIfNull(diplomacy);
        ArgumentNullException.ThrowIfNull(isHuman);
        return diplomacy with { Messages = [.. diplomacy.Messages.Select(message => !message.IsSeen && message.To is { } to && !isHuman(message.From) && !isHuman(to) ? message with { IsSeen = true } : message)] };
    }

    /// <summary>Reads the thread of two seats.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>listSideMessageThread</c>: the last messages between two seats in either direction, oldest first. The thread never holds a Public message.</para>
    /// <para>When to use: When a prompt or a view shows what two sides said.</para>
    /// <para>Expected outcome: At most the limit, in the order of their numbers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="diplomacy">The state before the change.</param>
    /// <param name="first">One seat.</param>
    /// <param name="second">The other seat.</param>
    /// <param name="limit">The most messages to return.</param>
    /// <param name="mayHold">Says whether a message may be listed, or null to list every message. The stand-in's history uses it.</param>
    public static ImmutableArray<SideMessage> Thread(MatchDiplomacy diplomacy, SeatId first, SeatId second, int limit, Func<SideMessage, bool>? mayHold = null)
    {
        ArgumentNullException.ThrowIfNull(diplomacy);
        IEnumerable<SideMessage> between = diplomacy.Messages.Where(message => ((message.From == first && message.To == second) || (message.From == second && message.To == first)) && (mayHold?.Invoke(message) ?? true));
        return [.. between.Reverse().Take(Math.Max(0, limit)).Reverse()];
    }

    /// <summary>Lists the messages to a seat that it has not read.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>listUnseenInboundSideMessages</c>.</para>
    /// <para>When to use: When a view counts unread messages or a prompt lists what is new.</para>
    /// <para>Expected outcome: The unseen messages sent to the seat, in the order of their numbers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="diplomacy">The state before the change.</param>
    /// <param name="seat">The recipient.</param>
    public static ImmutableArray<SideMessage> UnseenInbound(MatchDiplomacy diplomacy, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(diplomacy);
        return [.. diplomacy.Messages.Where(message => message.To == seat && !message.IsSeen)];
    }

    /// <summary>Counts the unread messages of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the number that a client shows beside the chat.</para>
    /// <para>When to use: When a view is built.</para>
    /// <para>Expected outcome: The length of <see cref="UnseenInbound"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="diplomacy">The state before the change.</param>
    /// <param name="seat">The recipient.</param>
    public static int UnreadCount(MatchDiplomacy diplomacy, SeatId seat) => UnseenInbound(diplomacy, seat).Length;
}
