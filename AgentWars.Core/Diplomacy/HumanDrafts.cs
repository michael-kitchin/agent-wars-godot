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
/// <para>Expected outcome: A new state. The input is never changed. Until messages between humans and to Public are built, a draft may go only to an AI seat that is in the match.</para>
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
    /// <para>When to use: When the recipient is unknown, is the sender, is a human, or is out of the match.</para>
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
    /// <param name="to">The recipient.</param>
    /// <param name="rawText">The text as typed.</param>
    public static DraftResult Stage(MatchState state, bool talkEnabled, SeatId sender, SeatId to, string rawText)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(rawText);
        GameLog.Debug("Writing a draft on turn {0}", state.TurnNumber);
        string? refusal = !talkEnabled ? TurnedOff
            : !IsActiveHuman(state, sender) ? NoPlayer
            : !IsActiveAi(state, to) ? RecipientGone
            : null;
        if (refusal is not null)
        {
            return new DraftResult(state, refusal);
        }

        string text = SideMessageText.Clean(rawText, MaxChars);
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
    /// <param name="to">The recipient.</param>
    public static MatchState Cancel(MatchState state, SeatId sender, SeatId to)
    {
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Cancelling a draft on turn {0}", state.TurnNumber);
        return IsActiveHuman(state, sender) ? state with { Diplomacy = MessageRules.Cancel(state.Diplomacy, sender, to) } : state;
    }

    /// <summary>Sends the sender's drafts.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>sendStagedHumanSideMessages</c>: first the drafts to a side that is out are deleted, then every other draft goes out as a message of the state's turn.</para>
    /// <para>When to use: When the sender's turn is delivered.</para>
    /// <para>Expected outcome: The sent messages in the order of the drafts, and the state holding them. Nothing is sent when talk is off or the sender is not a human seat that is in the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="talkEnabled">False when the consultation settings turn all talk off.</param>
    /// <param name="sender">The seat whose drafts go out.</param>
    public static (MatchState State, ImmutableArray<SideMessage> Sent) Send(MatchState state, bool talkEnabled, SeatId sender)
    {
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Sending the drafts of one seat on turn {0}", state.TurnNumber);
        if (!talkEnabled || !IsActiveHuman(state, sender))
        {
            return (state, []);
        }

        HashSet<SeatId> active = [.. state.Seats.Where(seat => seat.IsActive).Select(seat => seat.Id)];
        MatchDiplomacy kept = state.Diplomacy with { Drafts = [.. state.Diplomacy.Drafts.Where(draft => draft.From != sender || (draft.To is { } to && active.Contains(to)))] };
        (MatchDiplomacy sent, ImmutableArray<SideMessage> messages) = MessageRules.Send(kept, [sender], state.TurnNumber);
        return (state with { Diplomacy = sent }, messages);
    }

    /// <summary>Tells whether a seat is a human that is in the match.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>readActiveHumanSeatId</c> for a given seat.</para>
    /// <para>When to use: Before a draft is written, cancelled or sent.</para>
    /// <para>Expected outcome: True for a human seat that is not knocked out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="seat">The seat.</param>
    private static bool IsActiveHuman(MatchState state, SeatId seat) => state.Seats.Any(candidate => candidate.Id == seat && candidate.Kind == SeatKind.Human && candidate.IsActive);

    /// <summary>Tells whether a seat is an AI commander that is in the match.</summary>
    /// <remarks>
    /// <para>Purpose: The reference lets a player write only to such a seat.</para>
    /// <para>When to use: When the recipient of a draft is checked.</para>
    /// <para>Expected outcome: True for an AI seat that is not knocked out. False for a seat the match does not have.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="seat">The seat.</param>
    private static bool IsActiveAi(MatchState state, SeatId seat) => state.Seats.Any(candidate => candidate.Id == seat && candidate.Kind == SeatKind.Ai && candidate.IsActive);
}
