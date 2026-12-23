using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Replies;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Diplomacy;

/// <summary>The rules for a human player's unsent messages.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>humanSideMessages.ts</c>: the refusals when a draft is written, the cancelling of a draft, and the sending of the drafts, which first deletes those to a side that is out.</para>
/// <para>When to use: By the host when a human writes, cancels or sends, and by the tests that replay the reference's draft steps.</para>
/// <para>Expected outcome: A new state. The input is never changed. Who may write to whom is decided by <see cref="MessageAudience"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HumanDrafts
{
    /// <summary>The longest message, in characters.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>SIDE_MESSAGE_MAX_CHARS</c>.</para>
    /// <para>When to use: When a draft is cleaned.</para>
    /// <para>Expected outcome: 280.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxChars = 280;

    /// <summary>The refusal when the writer is not a player in the match.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>SIDE_MESSAGE_NO_PLAYER</c>. The text is frozen.</para>
    /// <para>When to use: When the sender is not a human seat that is in the match.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NoPlayer = "Only a player in the match can send messages.";

    /// <summary>The refusal when the recipient is not a side that can be written to.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>SIDE_MESSAGE_RECIPIENT_GONE</c>. The text is frozen.</para>
    /// <para>When to use: When the recipient is unknown, is the sender, or is out of the match, and for Public when no other human is in the match.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string RecipientGone = "That side is no longer in the match.";

    /// <summary>The refusal when the cleaned text is empty.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>SIDE_MESSAGE_EMPTY</c>. The text is frozen.</para>
    /// <para>When to use: When nothing is left of the text after cleaning.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Empty = "Type a message first.";

    /// <summary>The refusal when all talk is switched off.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>SIDE_MESSAGES_TURNED_OFF</c>. The text is frozen.</para>
    /// <para>When to use: When the consultation settings turn talk off.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string TurnedOff = "Messages are turned off.";

    /// <summary>Writes a draft, or refuses it.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>stageHumanSideMessage</c>, with the sender given and not found, because every seat is a peer. The checks run in the reference's order: talk off, the sender, the recipient, the text.</para>
    /// <para>When to use: When a player writes a message.</para>
    /// <para>Expected outcome: The cleaned text replaces the sender's draft to that recipient. A refusal leaves the state as it was.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="talkEnabled">False when the consultation settings turn all talk off.</param>
    /// <param name="sender">The seat that writes.</param>
    /// <param name="to">The recipient, or null for Public.</param>
    /// <param name="rawText">The text as typed. Null counts as empty, which only an in-process client can send.</param>
    public static DraftResult Stage(MatchState state, bool talkEnabled, SeatId sender, SeatId? to, string? rawText)
    {
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Writing a draft on turn {0}", state.TurnNumber);
        string? refusal = !talkEnabled ? TurnedOff
            : !MessageAudience.MayWrite(state, sender) ? NoPlayer
            : !MessageAudience.MayWriteTo(state, sender, to) ? RecipientGone
            : null;
        if (refusal is not null)
        {
            return new DraftResult(state, refusal);
        }

        string text = rawText is null ? string.Empty : SideMessageText.Clean(rawText, MaxChars);
        return text.Length == 0
            ? new DraftResult(state, Empty)
            : new DraftResult(state with { Diplomacy = MessageRules.Stage(state.Diplomacy, sender, to, text) }, null);
    }

    /// <summary>Takes back a draft.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>cancelStagedHumanSideMessage</c>.</para>
    /// <para>When to use: When a player cancels a message that was not sent.</para>
    /// <para>Expected outcome: The draft from the sender to the recipient is gone. Nothing changes when the sender is not a human seat that is in the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="sender">The seat that wrote it.</param>
    /// <param name="to">The recipient, or null for Public.</param>
    public static MatchState Cancel(MatchState state, SeatId sender, SeatId? to)
    {
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Cancelling a draft on turn {0}", state.TurnNumber);
        return MessageAudience.MayWrite(state, sender) ? state with { Diplomacy = MessageRules.Cancel(state.Diplomacy, sender, to) } : state;
    }

    /// <summary>Sends the sender's drafts.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>sendStagedHumanSideMessages</c>: first the drafts to a side that is out are deleted, then every other draft goes out as a message of the state's turn, marked with the battle and beat when it goes out with a beat.</para>
    /// <para>When to use: When the sender's turn is delivered.</para>
    /// <para>Expected outcome: The sent messages in the order of the drafts, and the state holding them. Nothing is sent when talk is off or the sender is not a human seat that is in the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="talkEnabled">False when the consultation settings turn all talk off.</param>
    /// <param name="sender">The seat whose drafts go out.</param>
    /// <param name="battle">The battle and beat that the messages go out with, or null for a message of the turn.</param>
    public static (MatchState State, ImmutableArray<SideMessage> Sent) Send(MatchState state, bool talkEnabled, SeatId sender, (Battles.BattleId Id, int Beat)? battle = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Sending the drafts of one seat on turn {0}", state.TurnNumber);
        if (!talkEnabled || !MessageAudience.MayWrite(state, sender))
        {
            return (state, []);
        }

        MatchDiplomacy kept = state.Diplomacy with { Drafts = [.. state.Diplomacy.Drafts.Where(draft => draft.From != sender || MessageAudience.MayWriteTo(state, sender, draft.To))] };
        (MatchDiplomacy sent, ImmutableArray<SideMessage> added) = MessageRules.Send(kept, [sender], state.TurnNumber, battle);
        (MatchDiplomacy marked, ImmutableArray<SideMessage> messages) = StandInMessages.Stamp(state, sent, added);
        return (state with { Diplomacy = marked }, messages);
    }

    /// <summary>Deletes the drafts that their sender may no longer send.</summary>
    /// <remarks>
    /// <para>Purpose: A view must never show a draft that cannot go out, such as one to a side that just fell.</para>
    /// <para>When to use: At the end of a turn's resolution.</para>
    /// <para>Expected outcome: Only the drafts that <see cref="MessageAudience.MayWriteTo"/> still allows are left, and every draft of a seat that the stand-in plays, which waits for its player. The state itself when nothing is deleted.</para>
    /// <para>Exceptions: An argument null exception when the state is missing.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    public static MatchState Prune(MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        ImmutableArray<MessageDraft> kept = [.. state.Diplomacy.Drafts.Where(draft => IsStandInDraft(state, draft) || MessageAudience.MayWriteTo(state, draft.From, draft.To))];
        return kept.Length == state.Diplomacy.Drafts.Length ? state : state with { Diplomacy = state.Diplomacy with { Drafts = kept } };
    }

    /// <summary>Deletes every draft of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: When a seat is opened to anyone, the next player must neither read nor send what the last one wrote.</para>
    /// <para>When to use: When a player is removed from a seat or the seat is released.</para>
    /// <para>Expected outcome: No draft from the seat is left. Messages that were sent stay.</para>
    /// <para>Exceptions: An argument null exception when the state is missing.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="sender">The seat.</param>
    public static MatchState Discard(MatchState state, SeatId sender)
    {
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Discarding the drafts of {0}", sender);
        return state with { Diplomacy = state.Diplomacy with { Drafts = [.. state.Diplomacy.Drafts.Where(draft => draft.From != sender)] } };
    }

    /// <summary>Tells whether a draft belongs to a seat that the stand-in plays.</summary>
    /// <remarks>
    /// <para>Purpose: The player's unsent messages stay while the stand-in plays, neither delivered nor deleted, so the player finds them again.</para>
    /// <para>When to use: By <see cref="Prune"/>.</para>
    /// <para>Expected outcome: True when the sender is a stand-in seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="draft">The draft.</param>
    private static bool IsStandInDraft(MatchState state, MessageDraft draft) => state.Seats.Any(seat => seat.Id == draft.From && seat.IsStandIn);
}
