using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Prompts;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Talk;
using AgentWars.Core.Tests.Battles.Beats;

namespace AgentWars.Core.Tests.Talk;

/// <summary>Tests of the small rules of talk inside a battle.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's <c>battleTruceText.test.ts</c> and <c>battleTalkGate.test.ts</c>, and covers the opponent seat and the talk bullets.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleTalkTests
{
    /// <summary>The agreement that the cases show.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>view</c>.</para>
    /// <para>When to use: By the truce cases.</para>
    /// <para>Expected outcome: A ceasefire with seat 2 that is active.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly AgreementView View = new(3, new SeatId(2), "a2", "Iberia", AgreementKind.CeasefireInPlace, "Hold fire through turn six.")
    {
        StartTurn = 4,
        EndTurn = 6,
        Standing = AgreementStanding.Active,
        Intent = AgreementIntent.Keep,
    };

    /// <summary>The activity of the last beat that the cases show.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>activity</c>.</para>
    /// <para>When to use: By the truce cases.</para>
    /// <para>Expected outcome: Two lead shots, one opposing shot and no melee.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly BeatActivity Activity = new(2, 2, 1, false);

    /// <summary>Writes the truce text of the cases.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>truce</c> helper, with the lead as the commander.</para>
    /// <para>When to use: By the truce cases.</para>
    /// <para>Expected outcome: The text, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="agreements">The agreements, or null.</param>
    /// <param name="activity">The activity, or null.</param>
    /// <param name="ownIsLead">Whether the commander leads.</param>
    private static string? Truce(ImmutableArray<AgreementView>? agreements, BeatActivity? activity, bool ownIsLead = true) =>
        BattleTalk.TruceText(new BattleTruceFacts { OpponentLabel = "Iberia", OpponentCode = "a2", Agreements = agreements, Activity = activity, OwnIsLead = ownIsLead });

    /// <summary>Nothing to show gives no text.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first case.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NothingToShowGivesNoText() => Assert.Null(Truce(null, null));

    /// <summary>No agreement with the opponent says so.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second case.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoAgreementSaysSo() => Assert.Equal("You have no agreement on record with Iberia (a2).", Truce([], null));

    /// <summary>An agreement prints between the heading and the closing sentence.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third case.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The three parts joined by line breaks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAgreementPrintsBetweenTheHeadingAndTheClosingSentence() => Assert.Equal(
        string.Join('\n', "Your agreements with Iberia (a2), shown for reference:", AgreementLines.Format([View]), "These are your own records. You cannot make or change an agreement during a battle, and hex codes inside an agreement are world-map codes, not codes of this battle."),
        Truce([View], null));

    /// <summary>The last-beat line reads the counts from the side the commander is on.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fourth case.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The counts swap with the side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheLastBeatLineReadsTheCountsFromTheCommandersSide()
    {
        Assert.Equal("Last beat, counted by the game: a2 fired 1 attack shot, and you fired 2 attack shots. There was no melee.", Truce(null, Activity));
        Assert.Equal("Last beat, counted by the game: a2 fired 2 attack shots, and you fired 1 attack shot. There was no melee.", Truce(null, Activity, false));
    }

    /// <summary>No shots is plural, and a melee is reported.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fifth case.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Zero shots, and the melee sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoShotsIsPluralAndAMeleeIsReported() => Assert.Equal(
        "Last beat, counted by the game: a2 fired 0 attack shots, and you fired 0 attack shots. Units of both sides fought in melee.",
        Truce(null, new BeatActivity(3, 0, 0, true)));

    /// <summary>Agreements come first, and one blank line comes before the last-beat line.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the sixth case.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The two parts with a blank line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AgreementsComeFirstAndOneBlankLineSeparates() => Assert.Equal(
        "You have no agreement on record with Iberia (a2).\n\nLast beat, counted by the game: a2 fired 1 attack shot, and you fired 2 attack shots. There was no melee.",
        Truce([], Activity));

    /// <summary>Both battle prompts say that the count leaves out return fire and anti-air.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the seventh case, and covers the promise sentence of the talk bullets.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The count bullet says it, and a match without promises drops the promise sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BothBattlePromptsSayTheCountLeavesOutReturnFire()
    {
        foreach (string bullet in new[] { DiplomacyRuleText.BattleTruceOrdersBullets[1], DiplomacyRuleText.BattleTruceTalkBullets[1] })
        {
            Assert.Contains("count of the attack shots each side fired last beat", bullet, StringComparison.Ordinal);
            Assert.Contains("Return fire and anti-air are not attack shots and are not counted", bullet, StringComparison.Ordinal);
        }

        Assert.Equal(2, DiplomacyRuleText.BattleLastBeatOrdersBullets.Length);
        Assert.Contains("promise to hold fire", DiplomacyRuleText.BattleTalkBullets(true, true)[1], StringComparison.Ordinal);
        Assert.DoesNotContain("promise", DiplomacyRuleText.BattleTalkBullets(false, false)[0], StringComparison.Ordinal);
    }

    /// <summary>In the human-only mode a battle talks only when the human is fighting.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the gate case with the three modes.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The battle with the human talks, the one between two commanders does not, and the mode that lets every side write always does.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BattleTalkFollowsTheModeAndTheHuman()
    {
        BattleWorld world = BattleWorld.Start();
        Battle withHuman = world.With().Battle;
        Battle between = withHuman with { Parties = new BattleParties(Owner.Of(new SeatId(2)), Owner.Of(new SeatId(3)), BattleShape.TwoParty) };
        Assert.True(BattleTalk.IsEnabled(SideMessageMode.HumanOnly, withHuman, new SeatId(1)));
        Assert.False(BattleTalk.IsEnabled(SideMessageMode.HumanOnly, between, new SeatId(1)));
        Assert.False(BattleTalk.IsEnabled(SideMessageMode.HumanOnly, null, new SeatId(1)));
        Assert.True(BattleTalk.IsEnabled(SideMessageMode.All, between, new SeatId(1)));
        Assert.False(BattleTalk.IsEnabled(SideMessageMode.Off, withHuman, new SeatId(1)));
    }

    /// <summary>The opponent of a commander is the other party that is a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Covers <c>battleOpponentSeatId</c>: the other seat, a human party included, which the reference left out, none against the neutral garrison and none for a seat that is no party.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Seat 2 for seat 3, the human for the AI that fights it, and null against the garrison.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheOpponentIsTheOtherPartyThatIsASeat()
    {
        BattleWorld world = BattleWorld.Start();
        Battle battle = world.With().Battle;
        Assert.Equal(BattleShape.WithHuman, battle.Parties.Shape);
        Assert.Equal(battle.Parties.Lead.Seat, BattleTalk.OpponentSeat(new SeatId(2), battle));
        Battle between = battle with { Parties = new BattleParties(Owner.Of(new SeatId(2)), Owner.Of(new SeatId(3)), BattleShape.TwoParty) };
        Assert.Equal(new SeatId(2), BattleTalk.OpponentSeat(new SeatId(3), between));
        Battle neutral = battle with { Parties = new BattleParties(Owner.Of(new SeatId(1)), Owner.Neutral, BattleShape.WithHuman) };
        Assert.Null(BattleTalk.OpponentSeat(new SeatId(1), neutral));
    }
}
