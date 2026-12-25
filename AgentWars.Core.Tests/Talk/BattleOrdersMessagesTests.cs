using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Briefings;
using AgentWars.Core.Briefings.Orders;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Geometry;
using AgentWars.Core.Memories;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Talk;
using AgentWars.Core.Tests.Diplomacy;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Talk;

/// <summary>Ports the battle cases of the reference's orders Messages block, orders side sections and propaganda section.</summary>
/// <remarks>
/// <para>Purpose: Proves what the orders prompt and the talk prompt of a battle between two commanders show: the agreements with the opponent and the last beat, the opponent's broadcasts alone, and the opponent's shots in the hold fire text.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleOrdersMessagesTests
{
    /// <summary>The first AI seat, which leads the battle.</summary>
    private static readonly SeatId A = new(1);

    /// <summary>The second AI seat, which opposes.</summary>
    private static readonly SeatId B = new(2);

    /// <summary>The third AI seat, which is no party.</summary>
    private static readonly SeatId C = new(3);

    /// <summary>The last beat the cases give the battle.</summary>
    private static readonly BeatActivity Activity = new(1, 2, 0, false);

    /// <summary>Starts a match of three AI seats with a battle between the first two.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's two-commander battle fixture, without a map of its own.</para>
    /// <para>When to use: By every case.</para>
    /// <para>Expected outcome: Messages on, every kind offered, a battle on beat 2 whose first beat had the activity above.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static (MatchState State, Battle Battle) Fight()
    {
        MatchState state = DiplomacyMatches.Match(SeatKind.Ai, SeatKind.Ai, SeatKind.Ai) with { TurnNumber = 2 };
        HexCell hex = state.Seats[0].Home.Hexes[0];
        var battle = new Battle(BattleId.For(hex, 2, 1), hex, 2, new BattleParties(Owner.Of(A), Owner.Of(B), BattleShape.TwoParty), []) { Beat = 2, LastBeatActivity = Activity };
        return (state with { Battle = battle }, battle);
    }

    /// <summary>Builds the orders Messages and Broadcasts sections of a seat in the battle.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the state through the commander's view.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: The text, or an empty text when the sections are empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match with the battle.</param>
    /// <param name="seat">The seat.</param>
    private static string Orders(MatchState state, SeatId seat) =>
        OrdersSideSections.Build(CommanderView.For(StoredStates.Map("western_europe"), state, seat), true, state.Battle).Text ?? string.Empty;

    /// <summary>The Messages section of a battle shows the agreements with the opponent and the last beat.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case that both battle prompts show the agreements and the last beat, and the one that with every kind off both keep the last beat and show no agreement.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The agreement and the shots show, and the shots alone when no kind is offered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheOrdersPromptShowsTheAgreementsAndTheLastBeat()
    {
        (MatchState state, _) = Fight();
        var row = new SideAgreement(1, A, B, AgreementKind.CeasefireInPlace, 1, 99) { Terms = "Hold here.", Status = AgreementStatus.Active, Intent = AgreementIntent.Keep, UpdatedTurn = 1 };
        MatchState withAgreement = state with { Diplomacy = state.Diplomacy with { Agreements = [row] } };
        string text = Orders(withAgreement, A);
        Assert.Matches(@"Your agreements with .+ \(a2\), shown for reference:", text);
        Assert.Contains("a2 fired 0 attack shots, and you fired 2 attack shots. There was no melee.", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Your agreements:", text, StringComparison.Ordinal);

        MatchState off = DiplomacyMatches.With(withAgreement, withAgreement.Settings.Diplomacy with { Agreements = AgreementOptions.All(AgreementAllowance.Off) });
        string bare = Orders(off, A);
        Assert.Contains("a2 fired 0 attack shots, and you fired 2 attack shots. There was no melee.", bare, StringComparison.Ordinal);
        Assert.DoesNotContain("agreement", bare, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>The talk prompt of a battle names the opponent and shows the same truce text.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the talk side of the same two cases, and that a commander may write only to the opponent.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The beat in the heading, the opponent in the fighting line, the opponent alone to write to, and a section named Last beat when no kind is offered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheTalkPromptNamesTheOpponentAndShowsTheTruceText()
    {
        (MatchState state, _) = Fight();
        TalkPromptRead read = BattleTalkPromptReader.Read(StoredStates.Map("western_europe"), state, A, []);
        Assert.Equal([B], read.Addressable);
        string text = TalkPromptText.Situation(read.Input);
        Assert.StartsWith("# Diplomacy: turn 2, battle beat 2\nYou are fighting ", text, StringComparison.Ordinal);
        Assert.Contains("During a battle you can write only to the side you are fighting, code a2, and set your stance only toward that side.", text, StringComparison.Ordinal);
        Assert.Contains("## Agreements and last beat\n", text, StringComparison.Ordinal);
        Assert.DoesNotContain("## Standings", text, StringComparison.Ordinal);
        Assert.DoesNotContain("## Your agreements", text, StringComparison.Ordinal);

        MatchState off = DiplomacyMatches.With(state, state.Settings.Diplomacy with { Agreements = AgreementOptions.All(AgreementAllowance.Off) });
        string bare = TalkPromptText.Situation(BattleTalkPromptReader.Read(StoredStates.Map("western_europe"), off, A, []).Input);
        Assert.Contains("## Last beat\n", bare, StringComparison.Ordinal);
        Assert.DoesNotContain("agreement", bare, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>A battle against the neutral garrison or a side that left has no recipient, and one against a human has the human.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case that in a battle with messages off no one can be addressed, and the reference's silence against Neutral and a departed side. Against a human the commander writes to the human, a corrected rule, and offers no truce, which only two commanders can make.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: An empty recipient list against Neutral, a departed side and with messages off, the human against a human, and no truce text against Neutral or the human.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoOneCanBeAddressedAgainstNeutralOrADepartedSideAndAHumanCanBe()
    {
        (MatchState state, Battle battle) = Fight();
        var map = StoredStates.Map("western_europe");
        MatchState neutral = state with { Battle = battle with { Parties = new BattleParties(Owner.Of(A), Owner.Neutral, BattleShape.WithHuman) } };
        TalkPromptRead against = BattleTalkPromptReader.Read(map, neutral, A, []);
        Assert.Empty(against.Addressable);
        Assert.Null(against.Input.Battle?.TruceText);
        Assert.Empty(BattleTalkPromptReader.Read(map, DiplomacyMatches.KnockOut(state, B), A, []).Addressable);
        MatchState human = state with { Battle = battle with { Parties = new BattleParties(Owner.Of(C), Owner.Of(A), BattleShape.WithHuman) } };
        TalkPromptRead fightingHuman = BattleTalkPromptReader.Read(map, human, A, []);
        Assert.Equal([C], fightingHuman.Addressable);
        Assert.Null(fightingHuman.Input.Battle?.TruceText);
        MatchState silent = DiplomacyMatches.With(state, state.Settings.Diplomacy with { AiMessages = false });
        Assert.Empty(BattleTalkPromptReader.Read(map, silent, A, []).Addressable);
    }

    /// <summary>Only the opponent's broadcasts show in a battle, dated with their beat.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the propaganda case that in a battle only the opponent AI commander's broadcasts show beside the commander's own, and that a beat's broadcast is dated with it.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The opponent's and the commander's lines, not the third side's, and the beat in the dated line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyTheOpponentBroadcastsShowInABattle()
    {
        (MatchState state, Battle battle) = Fight();
        state = state
            .WithSeat(A, own => own with { Memory = own.Memory with { Broadcasts = [new Broadcast(1, "Own words.")], BattleBeats = [new BattleBeatEntry(battle.Id, 1, null, "Own beat.") { StrategicTurn = 2 }] } })
            .WithSeat(B, own => own with { Memory = own.Memory with { Broadcasts = [new Broadcast(1, "Rival words.")] } })
            .WithSeat(C, own => own with { Memory = own.Memory with { Broadcasts = [new Broadcast(1, "Third words.")] } });
        string text = BroadcastsSection.Build(state, A, 2, battle) ?? string.Empty;
        Assert.Contains("- Turn 1: \"Own words.\"", text, StringComparison.Ordinal);
        Assert.Contains("- Turn 2, battle beat 1: \"Own beat.\"", text, StringComparison.Ordinal);
        Assert.Contains("Rival words.", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Third words.", text, StringComparison.Ordinal);
        Assert.Contains("Third words.", BroadcastsSection.Build(state, A, 2) ?? string.Empty, StringComparison.Ordinal);
    }

    /// <summary>A listed opponent carries its attack shots of the last beat.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case that a battle counts the listed opponent's shots in both prompts, and that a side listed in a battle is flagged by shots and not by the record.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The shot line shows for the opponent with shots, and not for a count of none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AListedOpponentCarriesItsShots()
    {
        (MatchState state, Battle battle) = Fight();
        MatchState listed = state.WithSeat(A, own => own with { Memory = own.Memory with { SparedSides = [new SparedSide(B, 1)] } });
        MatchState shooting = listed with { Battle = battle with { LastBeatActivity = new BeatActivity(1, 0, 3, false) } };
        string orders = Orders(shooting, A);
        string talk = TalkPromptText.Situation(BattleTalkPromptReader.Read(StoredStates.Map("western_europe"), shooting, A, []).Input);
        foreach (string text in new[] { orders, talk })
        {
            Assert.Contains("Holding automatic fire: your units do not fire on their own at ", text, StringComparison.Ordinal);
            Assert.Contains("(a2) is on this list. Attack shots the game counted from it last beat: 3.", text, StringComparison.Ordinal);
        }

        Assert.DoesNotContain("Attack shots the game counted", Orders(listed, A), StringComparison.Ordinal);
    }
}
