using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Messages;

namespace AgentWars.Presentation.Chat;

/// <summary>The state of the chat panel.</summary>
/// <remarks>
/// <para>Purpose: Decides every tab, count, history row and staged row the panel shows, so the control holds no rules.</para>
/// <para>When to use: One per match screen. Each method returns a new state.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record ChatPanelState
{
    /// <summary>The state of a panel that has seen nothing.</summary>
    /// <remarks>
    /// <para>Purpose: The start of every match. The panel opens folded.</para>
    /// <para>When to use: As the first state.</para>
    /// <para>Expected outcome: No sides, no lines, folded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ChatPanelState Start { get; } = new();

    /// <summary>The sides of the match.</summary>
    /// <remarks>
    /// <para>Purpose: The tabs and the names.</para>
    /// <para>When to use: By every query.</para>
    /// <para>Expected outcome: Empty at first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ChatSides Sides { get; init; } = new(null, [], false, []);

    /// <summary>The lines the host sent.</summary>
    /// <remarks>
    /// <para>Purpose: The history.</para>
    /// <para>When to use: By every query.</para>
    /// <para>Expected outcome: Empty at first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ChatThread Thread { get; init; } = ChatThread.Empty;

    /// <summary>The tab the player chose, which may no longer exist.</summary>
    /// <remarks>
    /// <para>Purpose: A choice holds while its tab exists.</para>
    /// <para>When to use: By <see cref="ChosenKey"/>.</para>
    /// <para>Expected outcome: Null until a tab is chosen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ChatTabKey? Chosen { get; init; }

    /// <summary>Whether the panel is unfolded.</summary>
    /// <remarks>
    /// <para>Purpose: A tab is read only while it is chosen and the panel is unfolded.</para>
    /// <para>When to use: By <see cref="Take"/> and <see cref="Content"/>.</para>
    /// <para>Expected outcome: False at first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Unfolded { get; init; }

    /// <summary>The unread count of each tab.</summary>
    /// <remarks>
    /// <para>Purpose: The chips on the tabs.</para>
    /// <para>When to use: By <see cref="Tabs"/>.</para>
    /// <para>Expected outcome: A tab with no entry has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableDictionary<ChatTabKey, int> Unread { get; init; } = ImmutableDictionary<ChatTabKey, int>.Empty;

    /// <summary>Learns the sides.</summary>
    /// <remarks>
    /// <para>Purpose: Tabs, names and who may be written to come from the view.</para>
    /// <para>When to use: Each time a view is shown.</para>
    /// <para>Expected outcome: A state with the new sides.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sides">The sides.</param>
    public ChatPanelState WithSides(ChatSides sides) => this with { Sides = sides };

    /// <summary>Takes in a batch of lines.</summary>
    /// <remarks>
    /// <para>Purpose: Every new line adds one to the tabs that hold it, unless the viewer wrote it or its tab is being read. A restart replaces the history and counts nothing.</para>
    /// <para>When to use: For every messages update.</para>
    /// <para>Expected outcome: A state with the lines and their counts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="isRestart">Whether the batch is the whole history.</param>
    /// <param name="messages">The lines, in delivery order.</param>
    public ChatPanelState Take(bool isRestart, IEnumerable<ChatMessage> messages)
    {
        (ChatThread thread, ImmutableArray<ChatLine> added) = Thread.Take(isRestart, messages);
        ChatPanelState next = this with { Thread = thread };
        ChatTabKey? reading = Unfolded ? next.ChosenKey() : null;
        ImmutableDictionary<ChatTabKey, int> unread = Unread;
        foreach (ChatLine line in added)
        {
            if (line.Message.From == Sides.Viewer)
            {
                continue;
            }

            foreach (ChatTabKey key in KeysOf(line.Message))
            {
                if (key != reading)
                {
                    unread = unread.SetItem(key, unread.GetValueOrDefault(key) + 1);
                }
            }
        }

        return next with { Unread = unread };
    }

    /// <summary>Chooses a tab.</summary>
    /// <remarks>
    /// <para>Purpose: The chosen tab is the recipient, and it is read while the panel is unfolded.</para>
    /// <para>When to use: When the player clicks a tab, or edits a draft.</para>
    /// <para>Expected outcome: A state that has the tab chosen and, when unfolded, its count cleared.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="key">The tab.</param>
    public ChatPanelState Choose(ChatTabKey key) => this with { Chosen = key, Unread = Unfolded ? Unread.Remove(key) : Unread };

    /// <summary>Folds or unfolds the panel.</summary>
    /// <remarks>
    /// <para>Purpose: Unfolding reads the chosen tab.</para>
    /// <para>When to use: When the chevron is pressed.</para>
    /// <para>Expected outcome: A state with the new fold and, when unfolded, the chosen tab's count cleared.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unfolded">Whether the panel is unfolded.</param>
    public ChatPanelState SetUnfolded(bool unfolded)
    {
        ChatTabKey? key = ChosenKey();
        return this with { Unfolded = unfolded, Unread = unfolded && key is { } read ? Unread.Remove(read) : Unread };
    }

    /// <summary>Tells whether the viewer can send anything.</summary>
    /// <remarks>
    /// <para>Purpose: Answers the bar's layout.</para>
    /// <para>When to use: By the control through <see cref="Content"/>.</para>
    /// <para>Expected outcome: False for an observer and for a seat with nobody to write to.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool CanSend => Sides.CanSend;

    /// <summary>Tells whether the chosen tab can be written to.</summary>
    /// <remarks>
    /// <para>Purpose: Disables the field when the side has left.</para>
    /// <para>When to use: By <see cref="Content"/>.</para>
    /// <para>Expected outcome: False when there is no tab.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ChosenWritable => ChosenKey() is { } key && IsWritable(key);

    /// <summary>The chosen tab.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>nextRecipientSeatId</c>: the choice holds while its tab exists, and otherwise the first tab that can be written to is chosen, or the first tab when none can.</para>
    /// <para>When to use: By every query.</para>
    /// <para>Expected outcome: A tab that exists, or null when there are none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ChatTabKey? ChosenKey()
    {
        ImmutableArray<ChatTabKey> keys = TabKeys();
        if (Chosen is { } chosen && keys.Contains(chosen))
        {
            return chosen;
        }

        if (keys.IsEmpty)
        {
            return null;
        }

        // A read-only Public tab that shows only because it holds a line must not be the default, or a player who has someone to write to starts with a dead field.
        return keys.Cast<ChatTabKey?>().FirstOrDefault(key => IsWritable(key!.Value)) ?? keys[0];
    }

    /// <summary>Lists the tabs.</summary>
    /// <remarks>
    /// <para>Purpose: Public comes first while the seat may write to it or the history holds a Public line. Then comes every seat but the viewer, in seat order, including seats that are out.</para>
    /// <para>When to use: By <see cref="Content"/>.</para>
    /// <para>Expected outcome: The tabs, with their counts and whether they can be written to.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<ChatTab> Tabs() =>
    [
        .. TabKeys().Select(key => new ChatTab(
            key,
            key.Seat is { } seat ? Sides.NameOf(seat) : ChatTexts.PublicName,
            key.Seat?.Number,
            Unread.GetValueOrDefault(key),
            IsWritable(key))),
    ];

    /// <summary>Lists the chosen tab's history.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>groupSideMessagesByTurn</c>: oldest turn first, and in a turn by sender seat, then recipient seat with Public last, then delivery order. A battle's lines keep their delivery order among them (<see cref="InTurnOrder"/>).</para>
    /// <para>When to use: By <see cref="Content"/>.</para>
    /// <para>Expected outcome: The groups, or none for an empty tab. Side codes in texts are replaced with names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<ChatTurnGroup> History()
    {
        if (ChosenKey() is not { } key)
        {
            return [];
        }

        return
        [
            .. Thread.Lines
                .Where(line => Holds(key, line.Message))
                .GroupBy(line => line.Message.TurnNumber)
                .OrderBy(group => group.Key)
                .Select(group => new ChatTurnGroup(
                    group.Key,
                    string.Create(CultureInfo.InvariantCulture, $"Turn {group.Key}"),
                    [.. InTurnOrder([.. group]).Select(line => RowOf(line.Message))])),
        ];
    }

    /// <summary>Orders the lines of one turn.</summary>
    /// <remarks>
    /// <para>Purpose: The lines of a turn arrive together, and the reference orders them by sender seat, then recipient seat with Public last, then delivery order. A battle's lines arrive beat by beat, so they keep their delivery order and fall before or after the turn's lines as they were delivered.</para>
    /// <para>When to use: By <see cref="History"/>, for one turn of one tab.</para>
    /// <para>Expected outcome: The turn's lines as one block, placed where its first line arrived, among the battle's lines in delivery order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lines">The lines of the turn.</param>
    private static IEnumerable<ChatLine> InTurnOrder(ImmutableArray<ChatLine> lines)
    {
        int turnLinesAt = lines.Where(line => !line.Message.InBattle).Select(line => line.Order).DefaultIfEmpty(int.MaxValue).Min();
        return lines
            .OrderBy(line => line.Message.InBattle ? line.Order : turnLinesAt)
            .ThenBy(line => line.Message.InBattle ? 0 : line.Message.From.Number)
            .ThenBy(line => line.Message.InBattle ? 0 : line.Message.To?.Number ?? int.MaxValue)
            .ThenBy(line => line.Order);
    }

    /// <summary>Lists the staged lines.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>stagedMessagesInSeatOrder</c>: drafts to tabs that can be written to come first, in tab order, and a draft to a side that has left comes last, in seat order.</para>
    /// <para>When to use: By <see cref="Content"/>.</para>
    /// <para>Expected outcome: One row for each draft, and none for a default array.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="drafts">The viewer's drafts.</param>
    public ImmutableArray<ChatStagedRow> Staged(ImmutableArray<MessageDraft> drafts)
    {
        if (drafts.IsDefault)
        {
            return [];
        }

        ImmutableArray<ChatTabKey> keys = TabKeys();
        return
        [
            .. drafts
                .OrderBy(draft => IsWritable(new ChatTabKey(draft.To)) && keys.Contains(new ChatTabKey(draft.To)) ? 0 : 1)
                .ThenBy(draft => keys.IndexOf(new ChatTabKey(draft.To)) is var at && at >= 0 ? at : int.MaxValue)
                .ThenBy(draft => draft.To?.Number ?? 0)
                .Select(StagedRowOf),
        ];
    }

    /// <summary>Gathers everything the control draws.</summary>
    /// <remarks>
    /// <para>Purpose: One value for the control's single <c>Show</c>.</para>
    /// <para>When to use: Whenever something changed.</para>
    /// <para>Expected outcome: The tabs, history, staged rows and flags.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="drafts">The viewer's drafts.</param>
    /// <param name="isReady">Whether the seat is Ready.</param>
    /// <param name="withBeat">Whether the seat is a party of the open battle, so that a message goes out with the next beat.</param>
    public ChatPanelContent Content(ImmutableArray<MessageDraft> drafts, bool isReady, bool withBeat = false)
    {
        ChatTabKey? chosen = ChosenKey();
        bool writable = ChosenWritable;
        string placeholder = chosen is null ? ChatTexts.Title : writable ? ChatTexts.Placeholder(chosen.Value.Seat is { } seat ? Sides.NameOf(seat) : ChatTexts.PublicName) : ChatTexts.NoLongerInMatch;
        return new ChatPanelContent
        {
            Tabs = Tabs(),
            Chosen = chosen,
            History = History(),
            Staged = Staged(drafts),
            CanSend = CanSend,
            ChosenWritable = writable,
            IsReady = isReady,
            WithBeat = withBeat,
            Placeholder = placeholder,
        };
    }

    /// <summary>Lists the keys of the tabs.</summary>
    /// <remarks>
    /// <para>Purpose: The one place that decides which tabs exist.</para>
    /// <para>When to use: By every query.</para>
    /// <para>Expected outcome: Public when it shows, then the seats in seat order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private ImmutableArray<ChatTabKey> TabKeys()
    {
        ImmutableArray<ChatTabKey>.Builder keys = ImmutableArray.CreateBuilder<ChatTabKey>();
        if (Sides.CanWritePublic || Thread.Lines.Any(line => line.Message.To is null))
        {
            keys.Add(ChatTabKey.Public);
        }

        foreach (ChatSide side in Sides.Seats)
        {
            if (Sides.Viewer != side.Seat)
            {
                keys.Add(ChatTabKey.Of(side.Seat));
            }
        }

        return keys.ToImmutable();
    }

    /// <summary>Tells whether the viewer may write to a tab.</summary>
    /// <remarks>
    /// <para>Purpose: The viewer must be able to send, and Public needs the Public right while a seat must be among the recipients.</para>
    /// <para>When to use: By the tab list and the staged order.</para>
    /// <para>Expected outcome: A flag.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="key">The tab.</param>
    private bool IsWritable(ChatTabKey key) => Sides.CanSend && (key.Seat is { } seat ? Sides.Recipients.Contains(seat) : Sides.CanWritePublic);

    /// <summary>Tells whether a line belongs in a tab.</summary>
    /// <remarks>
    /// <para>Purpose: Public lines only in Public, and any other line in the tab of each seat that wrote or received it.</para>
    /// <para>When to use: By the history and the unread counts.</para>
    /// <para>Expected outcome: A flag.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="key">The tab.</param>
    /// <param name="message">The line.</param>
    private static bool Holds(ChatTabKey key, ChatMessage message) =>
        key.Seat is { } seat ? message.To is not null && (message.From == seat || message.To == seat) : message.To is null;

    /// <summary>Lists the tabs that hold a line, other than the viewer's own.</summary>
    /// <remarks>
    /// <para>Purpose: A line between two AI sides counts in both of their tabs.</para>
    /// <para>When to use: By <see cref="Take"/>.</para>
    /// <para>Expected outcome: Public for a Public line, else the tabs of the sender and the recipient that are not the viewer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="message">The line.</param>
    private IEnumerable<ChatTabKey> KeysOf(ChatMessage message)
    {
        if (message.To is not { } to)
        {
            return [ChatTabKey.Public];
        }

        return new[] { message.From, to }.Distinct().Where(seat => seat != Sides.Viewer).Select(ChatTabKey.Of);
    }

    /// <summary>Makes a history row.</summary>
    /// <remarks>
    /// <para>Purpose: Names the seats and replaces side codes in the text.</para>
    /// <para>When to use: By <see cref="History"/>.</para>
    /// <para>Expected outcome: The row, with the original text only when it changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="message">The line.</param>
    private ChatRow RowOf(ChatMessage message)
    {
        string shown = SideCodeText.Replace(message.Text, Sides.Codes);
        return new ChatRow
        {
            FromSeat = message.From,
            FromName = Sides.NameOf(message.From) + (message.FromStandIn ? ChatTexts.StandInMark : string.Empty),
            ToSeat = message.To,
            ToName = message.To is { } to ? Sides.NameOf(to) : ChatTexts.PublicName,
            Text = shown,
            OriginalText = string.Equals(shown, message.Text, StringComparison.Ordinal) ? null : message.Text,
            IsOwn = message.From == Sides.Viewer,
            InBattle = message.InBattle,
        };
    }

    /// <summary>Makes a staged row.</summary>
    /// <remarks>
    /// <para>Purpose: Names the viewer and the recipient and builds the tip's full line.</para>
    /// <para>When to use: By <see cref="Staged"/>.</para>
    /// <para>Expected outcome: The row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="draft">The draft.</param>
    private ChatStagedRow StagedRowOf(MessageDraft draft)
    {
        string from = Sides.NameOf(draft.From);
        string to = draft.To is { } seat ? Sides.NameOf(seat) : ChatTexts.PublicName;
        return new ChatStagedRow
        {
            Tab = new ChatTabKey(draft.To),
            FromSeat = draft.From,
            FromName = from,
            ToName = to,
            Text = draft.Text,
            FullLine = $"{from} {ChatTexts.Arrow} {to}: {draft.Text}",
        };
    }
}
