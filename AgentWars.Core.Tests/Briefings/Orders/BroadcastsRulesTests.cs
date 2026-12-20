using AgentWars.Core.Briefings.Orders;
using AgentWars.Core.Memories;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Diplomacy;

namespace AgentWars.Core.Tests.Briefings.Orders;

/// <summary>Ports the cases of the reference's propaganda section test that the exported prompts do not cover.</summary>
/// <remarks>
/// <para>Purpose: Pins the heading levels, the order of the lines, the quotes, the three-line window, the empty cases and which seats show.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every case passes. The case about a battle's beats is held by <c>BattleOrdersMessagesTests</c>, which builds the section inside a battle.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BroadcastsRulesTests
{
    private static readonly string[] Parts = ["\"turn two\"", "battle beat 1: \"beat one\"", "Turn 3: \"turn three\""];

    /// <summary>Gives a seat broadcasts.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the stored broadcasts without the host.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: The state with the broadcasts stored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="bodies">The texts, oldest first, written on turns 1, 2, and so on.</param>
    private static MatchState With(MatchState state, SeatId seat, params string[] bodies) =>
        state.WithSeat(seat, own => own with { Memory = own.Memory with { Broadcasts = [.. bodies.Select((body, index) => new Broadcast(index + 1, body))] } });

    /// <summary>A section at level 1 lists own and rival broadcasts oldest first, with single quotes.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first and fourth cases: the layout at both heading levels.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One heading for the section, one for the reader and one for each rival, with double quotes in a broadcast turned to single quotes. Level 2 gives "##" and "###".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASectionListsOwnAndRivalBroadcastsOldestFirst()
    {
        MatchState state = With(With(DiplomacyMatches.Match(SeatKind.Ai, SeatKind.Ai), new SeatId(1), "Mine one.", "Mine \"two\"."), new SeatId(2), "Theirs.");
        string text = BroadcastsSection.Build(state, new SeatId(1), 1) ?? string.Empty;
        Assert.StartsWith("# Broadcasts\n", text, StringComparison.Ordinal);
        Assert.Contains("### Yours\n- Turn 1: \"Mine one.\"\n- Turn 2: \"Mine 'two'.\"", text.Replace("\n## ", "\n### ", StringComparison.Ordinal), StringComparison.Ordinal);
        Assert.Contains("- Turn 1: \"Theirs.\"", text, StringComparison.Ordinal);
        Assert.StartsWith("## Broadcasts\n", BroadcastsSection.Build(state, new SeatId(1), 2), StringComparison.Ordinal);
        Assert.Contains("### Yours", BroadcastsSection.Build(state, new SeatId(1), 2), StringComparison.Ordinal);
    }

    /// <summary>With no own broadcast, the reader's part says None yet, and with no broadcast at all there is no section.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second, third and seventh cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: "- None yet." under Yours when a rival wrote. Null when nobody wrote.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoOwnBroadcastGivesNoneYetAndNoBroadcastGivesNoSection()
    {
        MatchState quiet = DiplomacyMatches.Match(SeatKind.Ai, SeatKind.Ai);
        Assert.Null(BroadcastsSection.Build(quiet, new SeatId(1), 1));
        string text = BroadcastsSection.Build(With(quiet, new SeatId(2), "Theirs."), new SeatId(1), 1) ?? string.Empty;
        Assert.Contains("Yours\n- None yet.", text, StringComparison.Ordinal);
    }

    /// <summary>The reader shows the newest three of each rival and of its own.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fifth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Turns 2 to 4 of five lines show, and the first line does not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheReaderShowsTheNewestThree()
    {
        MatchState state = With(DiplomacyMatches.Match(SeatKind.Ai, SeatKind.Ai), new SeatId(2), "b1", "b2", "b3", "b4", "b5");
        string text = BroadcastsSection.Build(state, new SeatId(1), 1) ?? string.Empty;
        Assert.DoesNotContain("\"b1\"", text, StringComparison.Ordinal);
        Assert.DoesNotContain("\"b2\"", text, StringComparison.Ordinal);
        Assert.Contains("\"b3\"", text, StringComparison.Ordinal);
        Assert.Contains("\"b5\"", text, StringComparison.Ordinal);
    }

    /// <summary>A human seat never appears, and a knocked-out AI seat does not appear.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the sixth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Only an active AI rival shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHumanSeatAndAKnockedOutSeatNeverAppear()
    {
        MatchState state = DiplomacyMatches.Match(SeatKind.Ai, SeatKind.Human, SeatKind.Ai);
        state = With(With(state, new SeatId(2), "human words"), new SeatId(3), "out words");
        state = DiplomacyMatches.KnockOut(state, new SeatId(3));
        Assert.Null(BroadcastsSection.Build(state, new SeatId(1), 1));
    }

    /// <summary>A turn's broadcast comes before the beats of a battle in that turn, on the world map and in a battle.</summary>
    /// <remarks>
    /// <para>Purpose: The reference lists a seat's broadcasts in the order it wrote them, battle beats included, in every prompt. A turn's broadcast is written before the beats of a battle that is open in that turn.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Turn 2, its beat, then turn 3, and the beats are in the world map's section too.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BattleBeatsAreListedBetweenTheTurnsInTheOrderTheyWereWritten()
    {
        var battle = new AgentWars.Core.Battles.BattleId("tb-test");
        MatchState state = DiplomacyMatches.Match(SeatKind.Ai, SeatKind.Ai);
        state = state.WithSeat(new SeatId(2), own => own with
        {
            Memory = own.Memory with
            {
                Broadcasts = [new Broadcast(2, "turn two"), new Broadcast(3, "turn three")],
                BattleBeats = [new BattleBeatEntry(battle, 1, null, "beat one") { StrategicTurn = 2 }],
            },
        });
        string text = BroadcastsSection.Build(state, new SeatId(1), 1) ?? string.Empty;
        int[] places = [.. Parts.Select(part => text.IndexOf(part, StringComparison.Ordinal))];
        Assert.DoesNotContain(-1, places);
        Assert.Equal([.. places.Order()], places);
        Assert.Contains("battle beat 1", BroadcastsSection.Build(state, new SeatId(1), 1, null) ?? string.Empty, StringComparison.Ordinal);
    }

    /// <summary>The beats of two battles in one turn stay in the order they were written.</summary>
    /// <remarks>
    /// <para>Purpose: A turn can open with two battles, one after the other. The reference lists the first battle's beats and then the second's, and does not mix beat 1 of both.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The last beat of the first battle, then the two beats of the second.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheBeatsOfTwoBattlesInOneTurnAreNotMixed()
    {
        var first = new AgentWars.Core.Battles.BattleId("tb-first");
        var second = new AgentWars.Core.Battles.BattleId("tb-second");
        MatchState state = DiplomacyMatches.Match(SeatKind.Ai, SeatKind.Ai);
        state = state.WithSeat(new SeatId(2), own => own with
        {
            Memory = own.Memory with
            {
                Broadcasts = [new Broadcast(2, "turn two")],
                BattleBeats =
                [
                    new BattleBeatEntry(first, 1, null, "first one") { StrategicTurn = 2 },
                    new BattleBeatEntry(first, 2, null, "first two") { StrategicTurn = 2 },
                    new BattleBeatEntry(second, 1, null, "second one") { StrategicTurn = 2 },
                    new BattleBeatEntry(second, 2, null, "second two") { StrategicTurn = 2 },
                ],
            },
        });
        string text = BroadcastsSection.Build(state, new SeatId(1), 1) ?? string.Empty;
        Assert.EndsWith("- Turn 2, battle beat 2: \"first two\"\n- Turn 2, battle beat 1: \"second one\"\n- Turn 2, battle beat 2: \"second two\"", text, StringComparison.Ordinal);
    }
}
