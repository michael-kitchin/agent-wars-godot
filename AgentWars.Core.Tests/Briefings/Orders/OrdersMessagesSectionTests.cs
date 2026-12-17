using System.Collections.Immutable;
using AgentWars.Core.Briefings;
using AgentWars.Core.Briefings.Orders;
using AgentWars.Core.Consultations;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Memories;
using AgentWars.Core.Replies;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Diplomacy;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Briefings.Orders;

/// <summary>Ports the cases of the reference's orders messages block and orders side sections that the port can run.</summary>
/// <remarks>
/// <para>Purpose: Proves what the Messages section shows and hides for threads, stances, records, agreements, the hold fire list and the modes. The cases about battles are held by <c>BattleOrdersMessagesTests</c>. Reads of the database or the environment directly have no counterpart.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class OrdersMessagesSectionTests
{
    /// <summary>The first AI seat, which the cases read as.</summary>
    private static readonly SeatId A = new(1);

    /// <summary>The second AI seat.</summary>
    private static readonly SeatId B = new(2);

    /// <summary>The third AI seat.</summary>
    private static readonly SeatId C = new(3);

    /// <summary>Starts a match of three AI seats on turn 2.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's three-AI fixture.</para>
    /// <para>When to use: By every case.</para>
    /// <para>Expected outcome: Messages on, every kind of agreement offered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static MatchState Three() => DiplomacyMatches.Match(SeatKind.Ai, SeatKind.Ai, SeatKind.Ai) with { TurnNumber = 2 };

    /// <summary>Stores a message from one seat to another.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a case its messages without the host.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: The state with the message stored unseen, and the message's number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="from">The sender.</param>
    /// <param name="to">The recipient.</param>
    /// <param name="turn">The turn of the message.</param>
    /// <param name="text">The text.</param>
    private static (MatchState State, int Id) Sent(MatchState state, SeatId from, SeatId to, int turn, string text)
    {
        (MatchDiplomacy diplomacy, SideMessage message) = MessageRules.AddSent(state.Diplomacy, from, to, text, turn);
        return (state with { Diplomacy = diplomacy }, message.Id);
    }

    /// <summary>Builds the Messages section of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the state through the commander's view.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: The result of the section.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat.</param>
    private static OrdersSideSections.Result Block(MatchState state, SeatId seat) =>
        OrdersSideSections.BuildMessages(CommanderView.For(StoredStates.Map("western_europe"), state, seat), true);

    /// <summary>Writes the loss note of a turn in which a side destroyed an infantry unit of the seat.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a case the record that the sides table shows.</para>
    /// <para>When to use: By the record cases.</para>
    /// <para>Expected outcome: The state with a turn note that names the destroyer of a ranged loss.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat that lost the unit.</param>
    /// <param name="by">The seat that destroyed it.</param>
    /// <param name="turn">The turn of the loss.</param>
    private static MatchState WithLoss(MatchState state, SeatId seat, SeatId by, int turn)
    {
        string lost = $"{{\"unitType\":\"infantry\",\"displayName\":\"a1-i1\",\"unitId\":\"a1-i1\",\"attribution\":{{\"ownerId\":\"{seat}\",\"lossH3Index\":null,\"responsibleOwnerIds\":[\"{by}\"],\"killerUnits\":[]}}}}";
        const string None = "\"melee\":[],\"returnFire\":[],\"airStrike\":[],\"missileStrike\":[],\"other\":[]";
        return state.WithSeat(seat, own => own with
        {
            Memory = own.Memory with { TurnNotes = [.. own.Memory.TurnNotes, new TurnNote(turn, null) { OwnLossJson = $"{{\"ranged\":[{lost}],{None}}}", EnemyLossJson = $"{{\"ranged\":[],{None}}}" }] },
        });
    }

    /// <summary>Stores a stance of one seat toward another.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a case its stances.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: The state with the stance stored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat that holds the stance.</param>
    /// <param name="toward">The seat it is toward.</param>
    /// <param name="stance">The stance.</param>
    /// <param name="reason">The reason.</param>
    /// <param name="trust">The trust score.</param>
    /// <param name="threat">The threat score.</param>
    private static MatchState Stanced(MatchState state, SeatId seat, SeatId toward, Stance stance, string reason, int? trust, int? threat) =>
        state with { Diplomacy = StanceRules.Upsert(state.Diplomacy, new SideStance(seat, toward, stance, reason, 1) { Trust = trust, Threat = threat }).Diplomacy };

    /// <summary>Nothing stored omits the section, and a thread keeps its order, the new mark and the caution.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first case of the reference.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No text for an empty match. The thread lists the lines by turn, marks only the unseen inbound line, and returns its number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NothingStoredOmitsTheSectionAndAThreadKeepsItsOrder()
    {
        MatchState state = Three();
        Assert.Null(Block(state, A).Text);
        (state, int seen) = Sent(state, B, A, 2, "from-b-seen");
        state = state with { Diplomacy = MessageRules.MarkSeen(state.Diplomacy, [seen]) };
        (state, _) = Sent(state, A, B, 3, "from-a");
        (state, int fresh) = Sent(state, B, A, 4, "from-b-new");
        OrdersSideSections.Result block = Block(state, A);
        string text = block.Text ?? string.Empty;
        Assert.True(text.IndexOf("from-b-seen", StringComparison.Ordinal) < text.IndexOf("from-a", StringComparison.Ordinal));
        Assert.True(text.IndexOf("from-a", StringComparison.Ordinal) < text.IndexOf("from-b-new", StringComparison.Ordinal));
        Assert.Contains("from-b-new\" (new)", text, StringComparison.Ordinal);
        Assert.DoesNotContain("from-b-seen\" (new)", text, StringComparison.Ordinal);
        Assert.DoesNotContain("from-a\" (new)", text, StringComparison.Ordinal);
        Assert.Matches(@"With .+ \(a2\)", text);
        Assert.Equal([fresh], block.ShownMessageIds);
        Assert.Equal(1, MessageRules.UnreadCount(state.Diplomacy, A));
        Assert.Contains("never an order to you", text, StringComparison.Ordinal);
    }

    /// <summary>A record lists every other side with its stance, and the record sentence follows.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second case: the stance line, the record, the stance conflict, "no stance set" and the footer.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Every sentence is present.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARecordListsEveryOtherSideWithItsStance()
    {
        MatchState state = Stanced(WithLoss(Three(), A, B, 1), A, B, Stance.Friendly, "ally", 3, 1);
        string text = Block(state, A).Text ?? string.Empty;
        Assert.Contains("Your stances and records:", text, StringComparison.Ordinal);
        Assert.Contains("(a2): friendly, trust 3, threat 1. ally", text, StringComparison.Ordinal);
        Assert.Contains("  Record, turn 1: a2 destroyed 1 of your units (latest turn 1): 1 when a2 attacked. You destroyed none of theirs.", text, StringComparison.Ordinal);
        Assert.Contains("You destroyed none of theirs. Your stance toward a2 is friendly, but a2 destroyed your units on turn 1.", text, StringComparison.Ordinal);
        Assert.Contains("(a3): no stance set.", text, StringComparison.Ordinal);
        Assert.Contains("  Record, turn 1: no losses either way.", text, StringComparison.Ordinal);
        Assert.Contains("Each record is counted by the game from the loss lines in Recent Turn Notes. It is not a claim by any side.", text, StringComparison.Ordinal);
    }

    /// <summary>With nobody able to message, the section holds only records.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third case: with AI messages off and no human, the prompt shows Side Records and no thread, stance or claim.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The text starts with the Side Records heading, names no message and shows no number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WithNobodyAbleToMessageTheSectionHoldsOnlyRecords()
    {
        MatchState state = Stanced(WithLoss(Three(), A, B, 1), A, B, Stance.Friendly, "ally", 3, 1);
        (state, int unread) = Sent(state, B, A, 1, "from-b-unread");
        state = DiplomacyMatches.With(state, state.Settings.Diplomacy with { AiMessages = false });
        OrdersSideSections.Result block = OrdersSideSections.Build(CommanderView.For(StoredStates.Map("western_europe"), state, A), true);
        string text = block.Text ?? string.Empty;
        Assert.StartsWith("# Side Records", text, StringComparison.Ordinal);
        Assert.Contains("(a2): Record, turn 1: a2 destroyed 1 of your units", text, StringComparison.Ordinal);
        Assert.Contains("Each record is counted by the game from the loss lines in Recent Turn Notes. It is not a claim by any side.", text, StringComparison.Ordinal);
        Assert.DoesNotContain("from-b-unread", text, StringComparison.Ordinal);
        Assert.DoesNotContain("stance", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Messages", text, StringComparison.Ordinal);
        Assert.Empty(block.ShownMessageIds);
        Assert.Equal([unread], MessageRules.UnseenInbound(state.Diplomacy, A).Select(message => message.Id));
        Assert.DoesNotContain("\n\n\n", text, StringComparison.Ordinal);
    }

    /// <summary>With nobody able to message and nothing to show, the section is null.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fourth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No text and no shown number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WithNobodyAbleToMessageAndNothingToShowTheSectionIsNull()
    {
        (MatchState state, _) = Sent(Three(), B, A, 1, "from-b");
        state = Stanced(state, A, B, Stance.Friendly, "ally", 3, 1);
        state = DiplomacyMatches.With(state, state.Settings.Diplomacy with { AiMessages = false });
        OrdersSideSections.Result block = OrdersSideSections.Build(CommanderView.For(StoredStates.Map("western_europe"), state, A), true);
        Assert.Null(block.Text);
        Assert.Empty(block.ShownMessageIds);
    }

    /// <summary>With nobody able to message, the hold fire text alone opens the Side Records section.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fifth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The text starts with the heading and holds the hold fire line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WithNobodyAbleToMessageTheHoldFireTextAloneOpensSideRecords()
    {
        MatchState state = Three().WithSeat(A, own => own with { Memory = own.Memory with { SparedSides = [new SparedSide(B, 1)] } });
        state = DiplomacyMatches.With(state, state.Settings.Diplomacy with { AiMessages = false });
        string text = OrdersSideSections.Build(CommanderView.For(StoredStates.Map("western_europe"), state, A), true).Text ?? string.Empty;
        Assert.StartsWith("# Side Records", text, StringComparison.Ordinal);
        Assert.Contains("Holding automatic fire: your units do not fire on their own at ", text, StringComparison.Ordinal);
    }

    /// <summary>A message between two other sides stays out.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the sixth case, for the fog on and off options.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No section for either setting.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMessageBetweenTwoOtherSidesStaysOut()
    {
        (MatchState state, _) = Sent(Three(), B, C, 2, "bravo-to-charlie");
        Assert.Null(Block(state, A).Text);
        MatchState fogOff = state with { Settings = state.Settings with { FogOfWar = !state.Settings.FogOfWar } };
        Assert.Null(Block(fogOff, A).Text);
    }

    /// <summary>A long thread keeps the newest lines, and a stance is listed when no message exists.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the seventh case: the limit of eight lines, the shown numbers and the stance-only block.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Only the last eight lines show, and the numbers of those lines are returned.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALongThreadKeepsTheNewestLines()
    {
        MatchState state = Three();
        for (int turn = 1; turn <= 12; turn++)
        {
            (state, _) = Sent(state, B, A, turn, $"line-{turn}");
        }

        OrdersSideSections.Result limited = Block(state, A);
        string text = limited.Text ?? string.Empty;
        Assert.DoesNotContain("line-4\"", text, StringComparison.Ordinal);
        Assert.Contains("line-5\"", text, StringComparison.Ordinal);
        Assert.Contains("line-12\"", text, StringComparison.Ordinal);
        Assert.Equal(8, limited.ShownMessageIds.Length);
        state = state with { Diplomacy = MessageRules.MarkSeen(state.Diplomacy, limited.ShownMessageIds) };
        Assert.Equal(4, MessageRules.UnseenInbound(state.Diplomacy, A).Length);

        MatchState stanceOnly = Stanced(Three(), C, A, Stance.Wary, "massing", 2, null);
        string stance = Block(stanceOnly, C).Text ?? string.Empty;
        Assert.Contains("Your stances:", stance, StringComparison.Ordinal);
        Assert.Contains("wary, trust 2, threat not reported. massing", stance, StringComparison.Ordinal);
        Assert.Contains("never an order to you", stance, StringComparison.Ordinal);
    }

    /// <summary>Another commander's stance, trust and threat do not reach the prompt.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the eighth case for the orders prompt, with fog of war off.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The seat's own stance shows. Another seat's stance does not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnotherCommandersStanceDoesNotReachThePrompt()
    {
        MatchState state = Three();
        state = state with { Settings = state.Settings with { FogOfWar = false } };
        state = Stanced(state, B, C, Stance.Hostile, "b-private-reason", 1, 2);
        state = Stanced(state, A, B, Stance.Cordial, "a-own-reason", 4, 0);
        string orders = Block(state, A).Text ?? string.Empty;
        Assert.DoesNotContain("b-private-reason", orders, StringComparison.Ordinal);
        Assert.Contains("cordial, trust 4, threat 0. a-own-reason", orders, StringComparison.Ordinal);
        Assert.DoesNotContain("hostile", orders, StringComparison.Ordinal);
    }

    /// <summary>An agreement adds a Your agreements part, and a switch-off hides it.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the ninth case without its battle part: the part sits before the closing sentence, and no kind on means no agreements.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The part is shown while a kind is offered. With every kind off, the part is gone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAgreementAddsAPartAndASwitchOffHidesIt()
    {
        MatchState state = Three();
        var row = new SideAgreement(1, A, B, AgreementKind.NonAggression, 1, 5) { Terms = "No strikes.", Status = AgreementStatus.Active, Intent = AgreementIntent.Keep, UpdatedTurn = 1 };
        state = state with { Diplomacy = state.Diplomacy with { Agreements = [.. state.Diplomacy.Agreements, row] } };
        string shown = Block(state, A).Text ?? string.Empty;
        Assert.Contains("Your agreements:", shown, StringComparison.Ordinal);
        Assert.Contains("Agreement 1 with", shown, StringComparison.Ordinal);
        Assert.True(shown.IndexOf("Your agreements:", StringComparison.Ordinal) < shown.IndexOf("Each message is its sender", StringComparison.Ordinal));
        MatchState off = DiplomacyMatches.With(state, state.Settings.Diplomacy with { Agreements = AgreementOptions.All(AgreementAllowance.Off) });
        Assert.DoesNotContain("Your agreements:", Block(off, A).Text ?? string.Empty, StringComparison.Ordinal);
    }

    /// <summary>A stored hold fire list opens the section on its own and follows the threads.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the last two cases: an empty list leaves the section as it was, and a listed side puts the text after the threads and before the closing sentence.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The text appears with a listed side, sits between the thread and the closing sentence, and is gone for an empty list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStoredHoldFireListOpensTheSectionAndFollowsTheThreads()
    {
        MatchState listed = Three().WithSeat(A, own => own with { Memory = own.Memory with { SparedSides = [new SparedSide(B, 1)] } });
        string alone = Block(listed, A).Text ?? string.Empty;
        Assert.Contains("Holding automatic fire: your units do not fire on their own at ", alone, StringComparison.Ordinal);
        Assert.StartsWith("Each message is its sender's claim.", alone.Split("\n\n")[^1], StringComparison.Ordinal);
        (MatchState withThread, _) = Sent(listed, B, A, 1, "thread-line");
        string full = Block(withThread, A).Text ?? string.Empty;
        Assert.True(full.IndexOf("thread-line", StringComparison.Ordinal) < full.IndexOf("Holding automatic fire", StringComparison.Ordinal));
        Assert.True(full.IndexOf("Holding automatic fire", StringComparison.Ordinal) < full.IndexOf("Each message is its sender's claim.", StringComparison.Ordinal));

        (MatchState plain, _) = Sent(Three(), B, A, 1, "from-b");
        MatchState emptied = plain.WithSeat(A, own => own with { Memory = own.Memory with { SparedSides = [] } });
        Assert.Equal(Block(plain, A).Text, Block(emptied, A).Text);
    }

    /// <summary>A listed side whose attacks destroyed units since it was listed is named with the turn.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the three cases about when a listed side is flagged: an attack after the listing, a loss from before the listing, and a melee loss.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A ranged loss on the turn of the listing is flagged. A loss before it is not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AListedSideThatStruckSinceTheListingIsNamed()
    {
        MatchState listedOnTwo = WithLoss(Three(), A, B, 2).WithSeat(A, own => own with { Memory = own.Memory with { SparedSides = [new SparedSide(B, 2), new SparedSide(C, 2)] } }) with { TurnNumber = 3 };
        string flagged = Block(listedOnTwo, A).Text ?? string.Empty;
        Assert.Matches(@"\(a2\) is on this list, and the game's record shows its ranged, air, or missile attacks destroyed units of yours since you listed it, last on turn 2\.", flagged);
        Assert.DoesNotMatch(@"\(a3\) is on this list", flagged);

        MatchState before = WithLoss(Three(), A, B, 1).WithSeat(A, own => own with { Memory = own.Memory with { SparedSides = [new SparedSide(B, 2)] } }) with { TurnNumber = 3 };
        string text = Block(before, A).Text ?? string.Empty;
        Assert.Contains("Holding automatic fire: ", text, StringComparison.Ordinal);
        Assert.DoesNotContain("is on this list, and", text, StringComparison.Ordinal);
    }

    /// <summary>A side listed during a battle is flagged only for attacks of later turns.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the reference about a listing made in a battle: a battle is fought after the turn's own fire, so the listing counts from the next turn.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A loss on the turn of the battle is not flagged, and a loss on the next turn is flagged with that turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASideListedInABattleIsFlaggedOnlyForAttacksOfLaterTurns()
    {
        MatchState state = WithLoss(Three(), A, B, 2);
        var workspace = new ConsultWorkspace(StoredStates.Map("western_europe"), state, A);
        Assert.Empty(HoldFireApplication.Apply(workspace, new HoldChoice.Replace([state.Seats[1].Code.ToString()]), battle: true));
        MatchState listed = workspace.State with { TurnNumber = 3 };

        Assert.Equal([new SparedSide(B, 3)], listed.Seats[0].Memory.SparedSides);
        Assert.DoesNotContain("is on this list, and", Block(listed, A).Text ?? string.Empty, StringComparison.Ordinal);

        string later = Block(WithLoss(listed, A, B, 3) with { TurnNumber = 4 }, A).Text ?? string.Empty;
        Assert.Contains("since you listed it, last on turn 3.", later, StringComparison.Ordinal);
    }

    /// <summary>With AI messages off and a human player, the Messages section holds only the human thread.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the last case of the reference for the orders prompt.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The section starts with the Messages heading, shows the human's line as new, hides the other AI's line and names the one side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WithAiMessagesOffAndAHumanTheSectionHoldsOnlyTheHumanThread()
    {
        MatchState state = DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai) with { TurnNumber = 2 };
        state = DiplomacyMatches.With(state, state.Settings.Diplomacy with { AiMessages = false });
        SeatId human = new(1);
        SeatId ai = new(2);
        SeatId other = new(3);
        (state, _) = Sent(state, human, ai, 1, "from-the-player");
        (state, _) = Sent(state, other, ai, 1, "from-the-other-ai");
        string text = Block(state, ai).Text ?? string.Empty;
        Assert.StartsWith("# Messages", text, StringComparison.Ordinal);
        Assert.Contains("from-the-player\" (new)", text, StringComparison.Ordinal);
        Assert.DoesNotContain("from-the-other-ai", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Side Records", text, StringComparison.Ordinal);
        Assert.Matches(@"the only side you exchange messages with in this match\. Lines marked \(new\)", text);
        Assert.DoesNotContain("\n\n\n", text, StringComparison.Ordinal);
    }

    /// <summary>The broadcasts come before the messages, with no triple blank line.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the three cases of the orders side sections: the order of the two sections, the Side Records section instead of Messages while AI messages are off, and the empty result.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Broadcasts first and messages second, a shown number for each new line, and null when both are empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BroadcastsComeBeforeMessages()
    {
        MatchState state = Three();
        state = state.WithSeat(B, own => own with { Memory = own.Memory with { Broadcasts = [new Broadcast(1, "Rival words.")] } });
        (state, int id) = Sent(state, B, A, 1, "hello");
        var view = CommanderView.For(StoredStates.Map("western_europe"), state, A);
        OrdersSideSections.Result both = OrdersSideSections.Build(view, true);
        string text = both.Text ?? string.Empty;
        Assert.StartsWith("# Broadcasts\n", text, StringComparison.Ordinal);
        Assert.True(text.IndexOf("# Broadcasts", StringComparison.Ordinal) < text.IndexOf("# Messages", StringComparison.Ordinal));
        Assert.DoesNotContain("\n\n\n", text, StringComparison.Ordinal);
        Assert.Equal([id], both.ShownMessageIds);

        MatchState off = DiplomacyMatches.With(state, state.Settings.Diplomacy with { AiMessages = false });
        OrdersSideSections.Result broadcastsOnly = OrdersSideSections.Build(CommanderView.For(StoredStates.Map("western_europe"), off, A), true);
        Assert.Contains("# Broadcasts", broadcastsOnly.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("# Messages", broadcastsOnly.Text, StringComparison.Ordinal);
        Assert.Empty(broadcastsOnly.ShownMessageIds);

        OrdersSideSections.Result none = OrdersSideSections.Build(CommanderView.For(StoredStates.Map("western_europe"), Three(), A), true);
        Assert.Null(none.Text);
        Assert.Empty(none.ShownMessageIds);
    }

    /// <summary>A public message of a human and a message between two humans reach no commander's prompt.</summary>
    /// <remarks>
    /// <para>Purpose: A human's words to everyone, and what two humans say to each other, stay out of the AI seat's prompt, in every mode of messages.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No section for the AI seat, and no text of either message.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APublicMessageAndAMessageBetweenTwoHumansAppearInNoPrompt()
    {
        MatchState state = DiplomacyMatches.Match(SeatKind.Human, SeatKind.Human, SeatKind.Ai) with { TurnNumber = 2 };
        (MatchDiplomacy diplomacy, _) = MessageRules.AddSent(state.Diplomacy, new SeatId(1), null, "to-everyone", 1);
        (diplomacy, _) = MessageRules.AddSent(diplomacy, new SeatId(1), new SeatId(2), "between-humans", 1);
        state = state with { Diplomacy = diplomacy };
        Assert.Null(Block(state, new SeatId(3)).Text);
        MatchState noAi = DiplomacyMatches.With(state, state.Settings.Diplomacy with { AiMessages = false });
        string text = Block(noAi, new SeatId(3)).Text ?? string.Empty;
        Assert.DoesNotContain("to-everyone", text, StringComparison.Ordinal);
        Assert.DoesNotContain("between-humans", text, StringComparison.Ordinal);
    }
}
