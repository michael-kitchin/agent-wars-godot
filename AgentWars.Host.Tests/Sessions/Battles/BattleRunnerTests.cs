using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Turns;
using AgentWars.Core.Views;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Battles;

/// <summary>Checks how the host holds a turn for its battle offers and starts the battles that were chosen.</summary>
/// <remarks>
/// <para>Purpose: Proves that offers pause the turn, that each answer is checked, and that a chosen battle starts in the next turn's planning.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases play on.</param>
public sealed class BattleRunnerTests(MapFixture maps) : IClassFixture<MapFixture>
{
    private static readonly BattleSettings HumansVersusAi = new(AiOnlyBattles.None, null, HumanBattles.HumanAgainstAi);

    private static Dictionary<SeatId, OrderSet> NoOrders(HostedMatch match) => match.State.Seats.ToDictionary(seat => seat.Id, _ => OrderSet.Empty);

    /// <summary>A match with the battles off resolves its turn at once.</summary>
    /// <remarks>
    /// <para>Purpose: The battles change nothing for a match that does not use them.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The turn resolves, and no battle is in the way.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATurnWithTheBattlesOffResolvesAtOnce()
    {
        HostedMatch match = BattleScenes.Match(maps.Map, "HA", BattleSettings.Off, 1, 2);

        bool done = match.Resolve(NoOrders(match));

        Assert.True(done);
        Assert.False(match.Battles.Busy);
        Assert.Equal(2, match.State.TurnNumber);
    }

    /// <summary>An offered hex holds the turn until its human answers.</summary>
    /// <remarks>
    /// <para>Purpose: The turn waits for the offer, and the chosen battle then starts in the next turn.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The turn is held, the human is asked, and the answer starts the battle on turn 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnOfferHoldsTheTurnAndAChosenHexStartsABattle()
    {
        HostedMatch match = BattleScenes.Match(maps.Map, "HA", HumansVersusAi, 1, 2);
        HexCell hex = BattleScenes.Hex(maps.Map);

        bool done = match.Resolve(NoOrders(match));

        Assert.False(done);
        Assert.True(match.Battles.OffersOpen);
        Assert.True(match.Battles.Busy);
        Assert.Equal(new SeatId(1), match.Battles.Asking);
        Assert.Equal([hex], match.Battles.OfferedTo(new SeatId(1)));
        Assert.Null(match.Battles.Answer(new SeatId(1), hex));
        Assert.False(match.Battles.OffersOpen);
        Assert.Equal(2, match.State.TurnNumber);
        Assert.Equal(hex, match.State.Battle?.Hex);
        Assert.True(match.Battles.Busy);
    }

    /// <summary>Ignoring an offer leaves the hex to the strategic dice.</summary>
    /// <remarks>
    /// <para>Purpose: A human who does not want the battle gets the turn's own melee.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The turn finishes, and no battle is active or queued.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void IgnoringAnOfferFinishesTheTurnWithNoBattle()
    {
        HostedMatch match = BattleScenes.Match(maps.Map, "HA", HumansVersusAi, 1, 2);
        match.Resolve(NoOrders(match));

        string? refusal = match.Battles.Answer(new SeatId(1), null);

        Assert.Null(refusal);
        Assert.False(match.Battles.Busy);
        Assert.Null(match.State.Battle);
        Assert.Equal(2, match.State.TurnNumber);
    }

    /// <summary>Only the human whose turn it is may answer, and only with an offered hex.</summary>
    /// <remarks>
    /// <para>Purpose: Each answer is checked, and a refusal changes nothing.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Both wrong answers are refused, and the offer stays open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAnswerFromTheWrongSeatOrForAHexNotOfferedIsRefused()
    {
        HostedMatch match = BattleScenes.Match(maps.Map, "HA", HumansVersusAi, 1, 2);
        match.Resolve(NoOrders(match));
        HexCell other = maps.Map.Hexes.Keys.Order().First(cell => cell != BattleScenes.Hex(maps.Map));

        Assert.NotNull(match.Battles.Answer(new SeatId(2), BattleScenes.Hex(maps.Map)));
        Assert.Equal(AgentWars.Core.Battles.Offers.BattleOffers.NotACandidate, match.Battles.Answer(new SeatId(1), other));
        Assert.True(match.Battles.OffersOpen);
    }

    /// <summary>The offer of an all-AI turn waits for its choice.</summary>
    /// <remarks>
    /// <para>Purpose: With no human playing, the observer or the host's rule answers the offer.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The turn is held with no human asked, and the choice starts the battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheOfferOfAnAllAiTurnWaitsForItsChoice()
    {
        HostedMatch match = BattleScenes.Match(maps.Map, "AA", new BattleSettings(AiOnlyBattles.Balanced, 30, HumanBattles.Off), 1, 2);

        bool done = match.Resolve(NoOrders(match));

        Assert.False(done);
        Assert.True(match.Battles.AwaitsAiOnlyChoice);
        Assert.Null(match.Battles.Asking);
        Assert.Null(match.Battles.AnswerAiOnly(true));
        Assert.NotNull(match.State.Battle);
    }

    /// <summary>Two humans on one hex with every battle on fight each other, and one exits.</summary>
    /// <remarks>
    /// <para>Purpose: The human against human shape gives lead and opposing by seat order, and either party may leave.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Both seats are parties, and an exit with no beat committed ends the battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TwoHumansWithEveryBattleFightEachOtherAndOneExits()
    {
        HostedMatch match = BattleScenes.Match(maps.Map, "HH", new BattleSettings(AiOnlyBattles.None, null, HumanBattles.Every), 1, 2);
        match.Resolve(NoOrders(match));

        Assert.Null(match.Battles.Answer(new SeatId(1), BattleScenes.Hex(maps.Map)));

        Assert.NotNull(match.State.Battle);
        Assert.Equal([new SeatId(1), new SeatId(2)], match.Battles.Parties);
        Assert.Null(match.Battles.Exit(new SeatId(2)).Refusal);
        Assert.Null(match.State.Battle);
        Assert.False(match.Battles.Busy);
    }

    /// <summary>While its offers are open, an offered seat's view shows its offered hexes as seen.</summary>
    /// <remarks>
    /// <para>Purpose: The reference adds the offered hexes to the offered seat's visible and explored hexes during the pause, so that the seat sees what it is asked about.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The seat's view is the projection widened by its offered hexes, each of them a visible sighting.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheOfferedSeatsViewWidensWhileItsOffersAreOpen()
    {
        HostedMatch match = BattleScenes.Match(maps.Map, "HH", new BattleSettings(AiOnlyBattles.None, null, HumanBattles.Every), 1, 2);
        match.Adopt(match.State with { Settings = match.State.Settings with { FogOfWar = true } });
        match.Resolve(NoOrders(match));
        var seat = new SeatId(1);
        ImmutableArray<HexCell> offered = match.Battles.OfferedTo(seat);

        MatchView view = match.ViewFor(seat);

        Assert.True(match.Battles.OffersOpen);
        Assert.NotEmpty(offered);
        Assert.Equal(MatchViewProjection.For(maps.Map, match.State, seat, offered).HexSightings, view.HexSightings);
        Assert.All(offered, hex => Assert.Contains(view.HexSightings, row => row.Cell == hex && row.IsVisible));
    }

    /// <summary>A hex that the first human chose is not offered to the second human of that battle.</summary>
    /// <remarks>
    /// <para>Purpose: A human who fights a chosen battle gets no further offer, so the offers are done after one answer.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: After seat 1 chooses, no offer is open, and seat 2 has none to answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHexClaimedByTheFirstHumanDoesNotReachTheSecond()
    {
        HostedMatch match = BattleScenes.Match(maps.Map, "HH", new BattleSettings(AiOnlyBattles.None, null, HumanBattles.Every), 1, 2);
        match.Resolve(NoOrders(match));
        HexCell hex = BattleScenes.Hex(maps.Map);

        Assert.Equal(new SeatId(1), match.Battles.Asking);
        Assert.Null(match.Battles.Answer(new SeatId(1), hex));

        Assert.False(match.Battles.OffersOpen);
        Assert.Empty(match.Battles.OfferedTo(new SeatId(2)));
        Assert.NotNull(match.Battles.Answer(new SeatId(2), hex));
    }

    /// <summary>A match with the battles off plays its turns as the core's own strategic turn does.</summary>
    /// <remarks>
    /// <para>Purpose: Hosting the battle code must change nothing for a match that does not use it. The same state and the same dice, resolved by the host and by the core's unpaused turn for three turns with a melee on the first, end in the same units, control and credits.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The units, the hex control and the credits are equal after each turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATurnWithTheBattlesOffPlaysAsTheCoreTurnDoes()
    {
        HostedMatch match = BattleScenes.Match(maps.Map, "HA", BattleSettings.Off, 1, 2);
        var random = new SeededRandomSources();
        MatchState opening = new HostedMatch(maps.Map, SessionTestHarness.SeatsFor("HA"), 1, random).State;
        MatchState replayed = BattleScenes.Contested(maps.Map, opening, BattleSettings.Off, 1, 2);

        for (int turn = 1; turn <= 3; turn++)
        {
            Dictionary<SeatId, OrderSet> orders = NoOrders(match);
            Assert.True(match.Resolve(orders));
            replayed = StrategicTurn.Resolve(replayed, maps.Map, orders, random).State;

            Assert.Equal(replayed.TurnNumber, match.State.TurnNumber);
            Assert.Equal(replayed.Units.Select(unit => (unit.Id, unit.Owner, unit.Cell)), match.State.Units.Select(unit => (unit.Id, unit.Owner, unit.Cell)));
            Assert.Equal(replayed.Control.OrderBy(pair => pair.Key), match.State.Control.OrderBy(pair => pair.Key));
            Assert.Equal(replayed.Seats.Select(seat => seat.Credits), match.State.Seats.Select(seat => seat.Credits));
        }
    }
}
