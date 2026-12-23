using AgentWars.Core.Diplomacy;
using AgentWars.Core.Replies;

namespace AgentWars.Presentation.Chat;

/// <summary>The words and small rules of the chat panel.</summary>
/// <remarks>
/// <para>Purpose: Keeps every fixed text and the rule for a stageable text where tests can reach them.</para>
/// <para>When to use: By the model and the control.</para>
/// <para>Expected outcome: Constants and pure functions.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ChatTexts
{
    /// <summary>The title of the bar of a seat that cannot send.</summary>
    public const string Title = "Messages";

    /// <summary>What an empty tab says.</summary>
    public const string Empty = "No messages yet.";

    /// <summary>The arrow between sender and recipient.</summary>
    public const string Arrow = "→";

    /// <summary>The mark after the sender of a line that the stand-in commander wrote.</summary>
    public const string StandInMark = " (stand-in)";

    /// <summary>The name of the Public tab and recipient.</summary>
    public const string PublicName = "Public";

    /// <summary>The caption above the staged lines.</summary>
    public const string StagedCaption = "Sent when the turn resolves.";

    /// <summary>The caption above the staged lines while the seat fights a battle.</summary>
    public const string StagedCaptionBeat = "Sent with the next beat.";

    /// <summary>Gives the caption above the staged lines.</summary>
    /// <remarks>
    /// <para>Purpose: A message written in a battle goes out with the next beat, and any other when the turn resolves.</para>
    /// <para>When to use: When the staged list is drawn.</para>
    /// <para>Expected outcome: One of the two captions.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="withBeat">Whether the seat is a party of the open battle.</param>
    public static string Caption(bool withBeat) => withBeat ? StagedCaptionBeat : StagedCaption;

    /// <summary>Gives a send tip with the delivery time that fits the seat.</summary>
    /// <remarks>
    /// <para>Purpose: The tips of the field and the send button say when the message goes out.</para>
    /// <para>When to use: When one of those tips shows.</para>
    /// <para>Expected outcome: The tip as it is, or with "with the next beat" in place of "when the turn resolves".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tip">The tip for a turn.</param>
    /// <param name="withBeat">Whether the seat is a party of the open battle.</param>
    public static string Tip(string tip, bool withBeat) =>
        withBeat ? tip.Replace("when the turn resolves", "with the next beat", StringComparison.Ordinal) : tip;

    /// <summary>The mark that follows the recipient of a line written during a battle.</summary>
    public const string BattleMark = " (battle)";

    /// <summary>The tip of a disabled control while the seat is Ready.</summary>
    public const string ReadyBlock = "Withdraw your Ready before you write.";

    /// <summary>The placeholder of a tab that cannot be written to.</summary>
    public const string NoLongerInMatch = "That side is no longer in the match.";

    /// <summary>Words the placeholder of the field.</summary>
    /// <remarks>
    /// <para>Purpose: The field names the chosen tab.</para>
    /// <para>When to use: By <see cref="ChatPanelState.Content"/>.</para>
    /// <para>Expected outcome: "Write to {name}".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tabName">The name of the tab.</param>
    public static string Placeholder(string tabName) => "Write to " + tabName;

    /// <summary>Tells whether a text is worth staging.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>canStageText</c>: a blank field stages nothing.</para>
    /// <para>When to use: On every change of the field and before a stage request.</para>
    /// <para>Expected outcome: True when the text has a character that is not white space.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    public static bool CanStage(string? text) => !string.IsNullOrWhiteSpace(text);
}

/// <summary>Tells whether the host has taken a staged text.</summary>
/// <remarks>
/// <para>Purpose: Other views can arrive before the host answers, so only a draft that holds the cleaned text proves that a stage landed.</para>
/// <para>When to use: On each view, to decide whether to clear the field.</para>
/// <para>Expected outcome: Pure functions.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ChatDraftEcho
{
    /// <summary>Tells whether a draft to a recipient holds the cleaned text.</summary>
    /// <remarks>
    /// <para>Purpose: The host cleans the text before it stores it, so the sent text is cleaned the same way before comparing.</para>
    /// <para>When to use: By the match's chat.</para>
    /// <para>Expected outcome: True when a draft to <paramref name="to"/> has exactly that text.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null text.</para>
    /// </remarks>
    /// <param name="drafts">The drafts of the view.</param>
    /// <param name="to">The recipient, or null for Public.</param>
    /// <param name="sent">The text that was staged.</param>
    public static bool Holds(IEnumerable<MessageDraft> drafts, AgentWars.Core.Seats.SeatId? to, string sent)
    {
        ArgumentNullException.ThrowIfNull(drafts);
        ArgumentNullException.ThrowIfNull(sent);
        string cleaned = SideMessageText.Clean(sent, HumanDrafts.MaxChars);
        return drafts.Any(draft => draft.To == to && string.Equals(draft.Text, cleaned, StringComparison.Ordinal));
    }
}
