using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Chat;

namespace AgentWars.Presentation.Tests.Chat;

/// <summary>Tests the tabs, history, unread counts and staged order of the chat panel.</summary>
/// <remarks>
/// <para>Purpose: Every rule of the panel lives in <see cref="ChatPanelState"/>, so the control needs no test of its own for them.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ChatPanelStateTests
{
    /// <summary>Seat 1, the viewer in most tests.</summary>
    private static readonly SeatId One = new(1);

    /// <summary>Seat 2.</summary>
    private static readonly SeatId Two = new(2);

    /// <summary>Seat 3.</summary>
    private static readonly SeatId Three = new(3);

    /// <summary>Seat 4.</summary>
    private static readonly SeatId Four = new(4);

    /// <summary>Makes the sides of a match of four seats.</summary>
    /// <remarks>
    /// <para>Purpose: Two humans and two AI sides, without a map.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: Sides named A to D.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="viewer">The viewer, or null.</param>
    /// <param name="publicToo">Whether the viewer may write to Public.</param>
    /// <param name="recipients">The seats the viewer may write to.</param>
    private static ChatSides Sides(SeatId? viewer, bool publicToo, params SeatId[] recipients) =>
        new(viewer, [new(One, "A"), new(Two, "B"), new(Three, "C"), new(Four, "D")], publicToo, [.. recipients]);

    /// <summary>Makes a state of two humans and two AI sides, seen by the first human.</summary>
    /// <remarks>
    /// <para>Purpose: The common start.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A folded state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ChatPanelState Start() => ChatPanelState.Start.WithSides(Sides(One, true, Two, Three, Four));

    /// <summary>Makes a line.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the tests.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">The sender.</param>
    /// <param name="to">The recipient, or null for Public.</param>
    /// <param name="turn">The turn.</param>
    /// <param name="text">The text.</param>
    private static ChatMessage Line(SeatId from, SeatId? to, int turn = 1, string text = "hello") => new(from, to, text, turn);

    /// <summary>The first human sees Public first, then every other seat.</summary>
    /// <remarks>
    /// <para>Purpose: The user's tab order.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Public, B, C, D, with B to D writable.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TabsAreWritePublicThenOtherSeats()
    {
        ImmutableArray<ChatTab> tabs = Start().Tabs();

        Assert.Equal(["Public", "B", "C", "D"], tabs.Select(tab => tab.Label));
        Assert.All(tabs, tab => Assert.True(tab.Writable));
    }

    /// <summary>A tab holds the lines of its seat and Public holds only Public lines.</summary>
    /// <remarks>
    /// <para>Purpose: The user's rule for what a tab holds.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Each tab shows its own lines, and the AI-to-AI line is in both AI tabs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TabsHoldOnlyTheirOwnLines()
    {
        ChatPanelState state = Start().Take(false, [Line(One, null, text: "all"), Line(Two, One, text: "from two"), Line(Three, Four, text: "ai talk"), Line(One, Three, text: "to three")]);

        Assert.Equal(["all"], Texts(state.Choose(ChatTabKey.Public)));
        Assert.Equal(["from two"], Texts(state.Choose(ChatTabKey.Of(Two))));
        Assert.Equal(["ai talk", "to three"], Texts(state.Choose(ChatTabKey.Of(Three))).Order(StringComparer.Ordinal));
        Assert.Equal(["ai talk"], Texts(state.Choose(ChatTabKey.Of(Four))));
    }

    /// <summary>A line between two AI sides counts in both tabs, and choosing one clears only that one.</summary>
    /// <remarks>
    /// <para>Purpose: The user's unread rule.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Both tabs show 1, then one shows 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AiToAiLineCountsInBothTabsAndChoosingClearsOne()
    {
        ChatPanelState state = Start().SetUnfolded(true).Choose(ChatTabKey.Of(Two)).Take(false, [Line(Three, Four)]);

        Assert.Equal(1, Unread(state, Three));
        Assert.Equal(1, Unread(state, Four));
        state = state.Choose(ChatTabKey.Of(Three));
        Assert.Equal(0, Unread(state, Three));
        Assert.Equal(1, Unread(state, Four));
    }

    /// <summary>A folded panel counts lines in the chosen tab too.</summary>
    /// <remarks>
    /// <para>Purpose: A tab is read only while the panel is unfolded.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The count rises while folded and clears on unfolding.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FoldedPanelCountsAndUnfoldingReads()
    {
        ChatPanelState state = Start().Choose(ChatTabKey.Public).Take(false, [Line(Two, null)]);

        Assert.Equal(1, state.Tabs()[0].Unread);
        Assert.Equal(0, state.SetUnfolded(true).Tabs()[0].Unread);
    }

    /// <summary>A restart replaces the history and counts nothing.</summary>
    /// <remarks>
    /// <para>Purpose: A restart is history the client already had.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: One line in the history and no count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RestartCountsNothingAndReplacesHistory()
    {
        ChatPanelState state = Start().Take(false, [Line(Two, One, text: "old")]).Take(true, [Line(Two, One, text: "new")]);

        Assert.Equal(["new"], Texts(state.Choose(ChatTabKey.Of(Two))));
        Assert.Equal(1, Unread(state, Two));
        Assert.Equal(0, Unread(Start().Take(true, [Line(Two, One)]), Two));
    }

    /// <summary>The viewer's own lines never count and are marked.</summary>
    /// <remarks>
    /// <para>Purpose: A line one wrote is not news.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: No count, and the row is own.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OwnLinesNeverCount()
    {
        ChatPanelState state = Start().Take(false, [Line(One, Two)]);

        Assert.Equal(0, Unread(state, Two));
        Assert.True(state.Choose(ChatTabKey.Of(Two)).History().Single().Rows.Single().IsOwn);
    }

    /// <summary>Another human's Public line and direct line land in Public and in that human's tab, and count there.</summary>
    /// <remarks>
    /// <para>Purpose: The host's scripted players write a Public line and a line to the next side every third turn, and a second human writes the same way.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Public holds the Public line, the sender's tab holds the direct line, both count one, and no other tab counts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnotherHumansPublicAndDirectLinesLandInTheirTabs()
    {
        ChatPanelState state = Start().Take(false, [Line(Two, null, 3, "Public word"), Line(Two, One, 3, "A word for one")]);

        Assert.Equal(1, state.Tabs().Single(tab => tab.Key == ChatTabKey.Public).Unread);
        Assert.Equal(1, Unread(state, Two));
        Assert.Equal(0, Unread(state, Three));
        Assert.Equal(0, Unread(state, Four));
        Assert.Equal(["Public word"], Texts(state.Choose(ChatTabKey.Public)));
        Assert.Equal(["A word for one"], Texts(state.Choose(ChatTabKey.Of(Two))));
    }

    /// <summary>History is grouped by turn and sorted by sender, then recipient with Public last, then delivery.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the grouping of the reference.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Turn 1 before turn 2, and rows in the stated order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HistoryGroupsByTurnAndSorts()
    {
        ChatPanelState state = Start().Take(false, [Line(Three, Two, 2, "t2"), Line(Three, Four, 1, "c-d"), Line(Two, Three, 1, "b-c"), Line(Three, Two, 1, "c-b-late")]);
        ImmutableArray<ChatTurnGroup> groups = state.Choose(ChatTabKey.Of(Three)).History();

        Assert.Equal(["Turn 1", "Turn 2"], groups.Select(group => group.Heading));
        Assert.Equal(["b-c", "c-b-late", "c-d"], groups[0].Rows.Select(row => row.Text));
    }

    /// <summary>A battle's lines keep their delivery order, and the turn's lines stay one sorted block where they arrived.</summary>
    /// <remarks>
    /// <para>Purpose: Beats deliver one by one, so sorting a battle's lines by sender would put every line of one side before the other's answers.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The battle's lines alternate as they were delivered, the turn's lines that arrived after them follow by sender, and battle lines delivered later follow those.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABattlesLinesKeepTheirDeliveryOrder()
    {
        ChatPanelState state = Start().Take(false,
        [
            Line(One, Three, 5, "surrender") with { InBattle = true },
            Line(Three, One, 5, "never") with { InBattle = true },
            Line(One, Three, 5, "surrender again") with { InBattle = true },
            Line(Three, One, 5, "turn from three"),
            Line(One, Three, 5, "turn from one"),
            Line(Three, One, 5, "still never") with { InBattle = true },
        ]);

        Assert.Equal(["surrender", "never", "surrender again", "turn from one", "turn from three", "still never"], Texts(state.Choose(ChatTabKey.Of(Three))));
    }

    /// <summary>A line written during a battle is marked, and a line of the turn in the same history is not.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's history marks a battle's messages "(battle)".</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The marked row has the flag, the other has none, and a staged row never has one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARowWrittenInABattleIsMarked()
    {
        ChatPanelState state = Start().Take(false, [Line(Three, Two, 2, "in battle") with { InBattle = true }, Line(Three, Two, 2, "of the turn")]);

        ChatTurnGroup group = Assert.Single(state.Choose(ChatTabKey.Of(Three)).History());

        Assert.Equal(new Dictionary<string, bool> { ["in battle"] = true, ["of the turn"] = false }, group.Rows.ToDictionary(row => row.Text, row => row.InBattle));
        Assert.Equal(" (battle)", ChatTexts.BattleMark);
    }

    /// <summary>A line that the stand-in commander wrote names its sender with a mark.</summary>
    /// <remarks>
    /// <para>Purpose: The other players should know that the player did not write the line.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The marked row's sender reads "{name} (stand-in)", and the other row's does not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARowWrittenByTheStandInIsMarked()
    {
        ChatPanelState state = Start().Take(false, [Line(Three, Two, 2, "marked") with { FromStandIn = true }, Line(Three, Two, 2, "plain")]);

        ChatTurnGroup group = Assert.Single(state.Choose(ChatTabKey.Of(Three)).History());

        ChatRow marked = group.Rows.Single(row => row.Text == "marked");
        ChatRow plain = group.Rows.Single(row => row.Text == "plain");
        Assert.EndsWith(" (stand-in)", marked.FromName, StringComparison.Ordinal);
        Assert.DoesNotContain("stand-in", plain.FromName, StringComparison.Ordinal);
        Assert.Equal(plain.FromName + ChatTexts.StandInMark, marked.FromName);
    }

    /// <summary>An observer gets a tab per seat, cannot send, and gets Public once a Public line exists.</summary>
    /// <remarks>
    /// <para>Purpose: Watchers read, but never write.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: No Public tab at first, then Public first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ObserverReadsOnly()
    {
        ChatPanelState state = ChatPanelState.Start.WithSides(Sides(null, false));

        Assert.False(state.CanSend);
        Assert.Equal(["A", "B", "C", "D"], state.Tabs().Select(tab => tab.Label));
        Assert.All(state.Tabs(), tab => Assert.False(tab.Writable));
        Assert.Equal("Public", state.Take(false, [Line(One, null)]).Tabs()[0].Label);
    }

    /// <summary>The caption and the tips say "with the next beat" for a seat in a battle, and "when the turn resolves" otherwise.</summary>
    /// <remarks>
    /// <para>Purpose: A message written in a battle goes out with the next beat.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The content carries the flag, and the texts follow it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeatInABattleIsToldTheMessageGoesOutWithTheNextBeat()
    {
        ChatPanelState state = ChatPanelState.Start.WithSides(Sides(One, true, Two));

        Assert.False(state.Content([], false).WithBeat);
        Assert.True(state.Content([], false, true).WithBeat);
        Assert.Equal("Sent when the turn resolves.", ChatTexts.Caption(false));
        Assert.Equal("Sent with the next beat.", ChatTexts.Caption(true));
        Assert.Equal("It is sent with the next beat.", ChatTexts.Tip("It is sent when the turn resolves.", true));
        Assert.Equal("It is sent when the turn resolves.", ChatTexts.Tip("It is sent when the turn resolves.", false));
    }

    /// <summary>A knocked-out player can write only to the humans left.</summary>
    /// <remarks>
    /// <para>Purpose: AI tabs stay readable but cannot be written to.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Only the human tab is writable, and the placeholder of an AI tab says why.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void KnockedOutPlayerWritesOnlyToHumans()
    {
        ChatPanelState state = ChatPanelState.Start.WithSides(Sides(One, false, Two));

        Assert.Equal([true, false, false], state.Tabs().Select(tab => tab.Writable));
        Assert.Equal("Write to B", state.Content([], false).Placeholder);
        Assert.Equal(ChatTexts.NoLongerInMatch, state.Choose(ChatTabKey.Of(Three)).Content([], false).Placeholder);
    }

    /// <summary>A draft to a seat that is no longer a recipient is staged last.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>stagedMessagesInSeatOrder</c>.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Public first, then the recipient, then the seat that left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DraftToDepartedSeatIsLast()
    {
        ChatPanelState state = ChatPanelState.Start.WithSides(Sides(One, true, Three));
        ImmutableArray<MessageDraft> drafts = [new(One, Two, "x"), new(One, Three, "y"), new(One, null, "z")];

        Assert.Equal(["z", "y", "x"], state.Staged(drafts).Select(row => row.Text));
    }

    /// <summary>The chosen tab falls back to the first tab when it disappears.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>nextRecipientSeatId</c>.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Public goes away, and the first seat is chosen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ChosenTabFallsBackToTheFirst()
    {
        ChatPanelState state = Start().Choose(ChatTabKey.Public);
        Assert.Equal(ChatTabKey.Public, state.ChosenKey());

        state = state.WithSides(Sides(One, false, Two));
        Assert.Equal(ChatTabKey.Of(Two), state.ChosenKey());
    }

    /// <summary>A Public tab that only holds a line is not the default while a seat can be written to.</summary>
    /// <remarks>
    /// <para>Purpose: A loaded match has Public lines in its history, and the field must not start dead.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The first writable seat is chosen, and Public only when nothing else can be written to.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ReadOnlyPublicIsNotTheDefaultTab()
    {
        ChatPanelState state = ChatPanelState.Start.WithSides(Sides(One, false, Two, Three)).Take(false, [Line(Three, null, text: "all")]);

        Assert.Equal(ChatTabKey.Public, state.Tabs()[0].Key);
        Assert.False(state.Tabs()[0].Writable);
        Assert.Equal(ChatTabKey.Of(Two), state.ChosenKey());
        Assert.True(state.ChosenWritable);
    }

    /// <summary>Side codes in a text become names, and the original is kept for the tip.</summary>
    /// <remarks>
    /// <para>Purpose: Texts name sides by codes.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The row shows the name and holds the original.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SideCodesBecomeNames()
    {
        ChatSides sides = Sides(One, false, Two) with { Codes = new Dictionary<string, string> { ["a2"] = "Berlin" } };
        ChatRow row = ChatPanelState.Start.WithSides(sides).Take(false, [Line(Two, One, text: "beware a2")]).Choose(ChatTabKey.Of(Two)).History().Single().Rows.Single();

        Assert.Equal("beware Berlin", row.Text);
        Assert.Equal("beware a2", row.OriginalText);
    }

    /// <summary>Lists the texts of a state's history.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the tests.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The texts in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state, with its tab chosen.</param>
    private static string[] Texts(ChatPanelState state) => [.. state.History().SelectMany(group => group.Rows).Select(row => row.Text)];

    /// <summary>Reads the unread count of a seat's tab.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the tests.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="seat">The seat.</param>
    private static int Unread(ChatPanelState state, SeatId seat) => state.Tabs().Single(tab => tab.SeatNumber == seat.Number).Unread;
}
