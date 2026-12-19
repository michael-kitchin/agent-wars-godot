using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Beats;

/// <summary>Tests how a battle between two humans ends.</summary>
/// <remarks>
/// <para>Purpose: Proves that such a battle has no quiet ending, ignores the AI-only limit, and ends by a wiped side, an exit by either player or its own limit.</para>
/// <para>When to use: Run it after a change to <see cref="AiOnlyBeat.Finish"/> or to the settings of battles.</para>
/// <para>Expected outcome: Each test passes. Each asserts one outcome.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HumanBattleEndTests
{
    /// <summary>The world of two human seats.</summary>
    private static readonly BattleWorld World = TwoHumanWorld();

    /// <summary>Two cells at least four steps apart, so that the two sides neither fight nor fire.</summary>
    private static readonly (HexCell First, HexCell Second) Ground = FindGround();

    /// <summary>Makes a world with two human seats.</summary>
    private static BattleWorld TwoHumanWorld()
    {
        (AgentWars.Core.Maps.GameMap map, MatchState state) = AgentWars.Core.Tests.Support.MercenaryFixture.Start(false, SeatKind.Human, SeatKind.Human);
        return new BattleWorld(map, state, Owner.Of(state.Seats[0].Id), Owner.Of(state.Seats[1].Id), state.Seats[0].Home.Hexes[0]);
    }

    /// <summary>Finds the two cells.</summary>
    private static (HexCell First, HexCell Second) FindGround()
    {
        HexCell first = World.Core.First();
        return (first, World.Core.First(cell => HexRange.Distance(first, cell) >= 4));
    }

    /// <summary>Makes one land sub-unit of a side.</summary>
    private static SubUnit Land(Owner owner, HexCell cell)
    {
        MatchUnit parent = World.State.Units.First(unit => unit.Owner == owner && unit.Type is UnitType.Infantry or UnitType.Armor);
        return new SubUnit(new SubUnitId(parent.Id, 1), owner, parent.Type, cell);
    }

    /// <summary>Makes the two sides apart.</summary>
    private static SubUnit[] Apart() => [Land(World.Human, Ground.First), Land(World.Ai, Ground.Second)];

    /// <summary>Starts a beat of a battle between the two humans, with both limits given.</summary>
    private static BattleContext Start(int beat, int streak, int? aiLimit, int? humanLimit, params SubUnit[] units)
    {
        BattleContext context = World.On(TerrainKind.Plains, 5, units);
        Battle battle = context.Battle with { Parties = new BattleParties(World.Human, World.Ai, BattleShape.TwoParty), Beat = beat, QuietBeatStreak = streak };
        BattleSettings battles = context.State.Settings.Battles with { BeatLimit = aiLimit, HumanBeatLimit = humanLimit };
        MatchState state = context.State with { Settings = context.State.Settings with { Battles = battles } };
        return context with { Battle = battle, State = state };
    }

    /// <summary>Plays one beat with no orders.</summary>
    private static BeatResult Play(BattleContext start, BeatOrders? lead = null, BeatOrders? opposing = null) =>
        AiOnlyBeat.Apply(start, lead, opposing, new SeededRandomSources());

    /// <summary>Orders that leave the battle.</summary>
    private static BeatOrders Leave() => BeatOrders.None with { ExitBattle = true };

    /// <summary>Three quiet beats end nothing between two humans.</summary>
    [Fact]
    public void ThreeQuietBeatsDoNotEndABattleBetweenTwoHumans() =>
        Assert.Null(Play(Start(3, 2, 30, 50, Apart())).Battle.EndReason);

    /// <summary>The quiet beats still count, so a later rule can read them.</summary>
    [Fact]
    public void TheQuietStreakStillCountsBetweenTwoHumans() =>
        Assert.Equal(3, Play(Start(3, 2, 30, 50, Apart())).Battle.QuietBeatStreak);

    /// <summary>The AI-only limit does not end a battle between two humans.</summary>
    [Fact]
    public void TheAiOnlyLimitDoesNotEndABattleBetweenTwoHumans() =>
        Assert.Null(Play(Start(20, 0, 20, 50, Apart())).Battle.EndReason);

    /// <summary>The limit between humans ends the battle after the beat that reaches it.</summary>
    [Fact]
    public void ABattleBetweenTwoHumansEndsAtTheirOwnLimit() =>
        Assert.Equal(BattleEndReason.BeatLimit, Play(Start(20, 0, null, 20, Apart())).Battle.EndReason);

    /// <summary>The limit between humans does not end the battle a beat early.</summary>
    [Fact]
    public void ABattleBetweenTwoHumansGoesOnBeforeTheirLimit() =>
        Assert.Null(Play(Start(19, 0, null, 20, Apart())).Battle.EndReason);

    /// <summary>With no limit between humans, a late beat ends nothing.</summary>
    [Fact]
    public void ABattleBetweenTwoHumansGoesOnWithNoLimit() =>
        Assert.Null(Play(Start(500, 0, 20, null, Apart())).Battle.EndReason);

    /// <summary>Both players leaving ends the battle.</summary>
    [Fact]
    public void BothPlayersLeavingEndsTheBattle() =>
        Assert.Equal(BattleEndReason.Exit, Play(Start(1, 0, 30, 50, Apart()), Leave(), Leave()).Battle.EndReason);

    /// <summary>One player leaving ends the battle for both.</summary>
    [Fact]
    public void OnePlayerLeavingEndsTheBattle() =>
        Assert.Equal(BattleEndReason.Exit, Play(Start(1, 0, 30, 50, Apart()), Leave(), BeatOrders.None).Battle.EndReason);

    /// <summary>The other player leaving ends it too.</summary>
    [Fact]
    public void TheOpposingPlayerLeavingEndsTheBattle() =>
        Assert.Equal(BattleEndReason.Exit, Play(Start(1, 0, 30, 50, Apart()), BeatOrders.None, Leave()).Battle.EndReason);

    /// <summary>A wiped side ends the battle.</summary>
    [Fact]
    public void AWipedSideEndsTheBattle() =>
        Assert.Equal(BattleEndReason.Elimination, Play(Start(5, 0, 30, 50, Apart()[0])).Battle.EndReason);

    /// <summary>On the beat of the limit, exit comes before the limit.</summary>
    [Fact]
    public void ExitComesBeforeTheLimitOnTheLimitBeat() =>
        Assert.Equal(BattleEndReason.Exit, Play(Start(20, 0, null, 20, Apart()), Leave(), Leave()).Battle.EndReason);

    /// <summary>Makes the seats of some owners stand-ins, the model-led seats that a battle still counts as human.</summary>
    private static BattleContext WithStandIns(BattleContext context, params Owner[] owners) =>
        context with { State = owners.Aggregate(context.State, (state, owner) => state.WithSeat(owner.Seat!.Value, seat => seat with { Kind = SeatKind.Ai, IsStandIn = true })) };

    /// <summary>A stand-in's exit does not end the battle of the person it plays against.</summary>
    [Fact]
    public void AnOpposingStandInLeavingDoesNotEndTheBattleOfAPerson() =>
        Assert.Null(Play(WithStandIns(Start(1, 0, 30, 50, Apart()), World.Ai), BeatOrders.None, Leave()).Battle.EndReason);

    /// <summary>The same holds when the stand-in leads.</summary>
    [Fact]
    public void ALeadStandInLeavingDoesNotEndTheBattleOfAPerson() =>
        Assert.Null(Play(WithStandIns(Start(1, 0, 30, 50, Apart()), World.Human), Leave(), BeatOrders.None).Battle.EndReason);

    /// <summary>A person's exit ends the battle at once, though the stand-in stays.</summary>
    [Fact]
    public void APersonLeavingAStandInEndsTheBattle() =>
        Assert.Equal(BattleEndReason.Exit, Play(WithStandIns(Start(1, 0, 30, 50, Apart()), World.Ai), Leave(), BeatOrders.None).Battle.EndReason);

    /// <summary>A person on the opposing side ends it as well.</summary>
    [Fact]
    public void AnOpposingPersonLeavingALeadStandInEndsTheBattle() =>
        Assert.Equal(BattleEndReason.Exit, Play(WithStandIns(Start(1, 0, 30, 50, Apart()), World.Human), BeatOrders.None, Leave()).Battle.EndReason);

    /// <summary>One of two stand-ins leaving does not end it.</summary>
    [Fact]
    public void OneOfTwoStandInsLeavingDoesNotEndTheBattle() =>
        Assert.Null(Play(WithStandIns(Start(1, 0, 30, 50, Apart()), World.Human, World.Ai), Leave(), BeatOrders.None).Battle.EndReason);

    /// <summary>Two stand-ins leaving together end it, as two AI sides do.</summary>
    [Fact]
    public void TwoStandInsLeavingTogetherEndTheBattle() =>
        Assert.Equal(BattleEndReason.Exit, Play(WithStandIns(Start(1, 0, 30, 50, Apart()), World.Human, World.Ai), Leave(), Leave()).Battle.EndReason);

    /// <summary>A stand-in is not offered the exit against a person, and every other party is.</summary>
    [Fact]
    public void AStandInIsNotOfferedTheExitAgainstAPerson()
    {
        BattleContext people = Start(1, 0, 30, 50, Apart());
        BattleContext mixed = WithStandIns(people, World.Ai);
        BattleContext both = WithStandIns(people, World.Human, World.Ai);
        Assert.False(BattleExitRule.MayOffer(mixed.State, mixed.Battle, World.Ai));
        Assert.True(BattleExitRule.MayOffer(people.State, people.Battle, World.Human));
        Assert.True(BattleExitRule.MayOffer(both.State, both.Battle, World.Ai));
        Assert.True(BattleExitRule.MayOffer(both.State, both.Battle, World.Human));
    }
}
