using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Start;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Battles.Beats;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles;

/// <summary>The parties of a battle.</summary>
/// <remarks>
/// <para>Purpose: Ported one to one from the reference's tests of the same name, with the typed terrain of the port.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattlePartiesTests
{
    /// <summary>The human leads and the other owner opposes.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's party rules for a human against an AI seat and against Neutral.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheHumanLeadsAndTheOtherOwnerOpposes()
    {
        BattleWorld world = BattleWorld.Start();

        BattleParties? aiSide = BattleParties.For(world.State, [world.Ai, world.Human]);
        BattleParties? neutralSide = BattleParties.For(world.State, [Owner.Neutral, world.Human]);

        Assert.Equal(new BattleParties(world.Human, world.Ai, BattleShape.WithHuman), aiSide);
        Assert.Equal(new BattleParties(world.Human, Owner.Neutral, BattleShape.WithHuman), neutralSide);
    }

    /// <summary>Two ai seats lead by seat order and neutral is not a party.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's party rules for two AI seats: the earlier seat leads, and Neutral without a human is no battle.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TwoAiSeatsLeadBySeatOrderAndNeutralIsNotAParty()
    {
        (_, MatchState state) = MercenaryFixture.Start(false, SeatKind.Ai, SeatKind.Ai, SeatKind.Ai);
        Owner first = Owner.Of(new SeatId(1));
        Owner third = Owner.Of(new SeatId(3));

        Assert.Equal(new BattleParties(first, third, BattleShape.TwoParty), BattleParties.For(state, [third, first]));
        Assert.Null(BattleParties.For(state, [first, Owner.Neutral]));
        Assert.Null(BattleParties.For(state, [first]));
        Assert.Null(BattleParties.For(state, [first, Owner.Of(new SeatId(2)), third]));
    }

    /// <summary>Two human seats are ordered like two ai seats.</summary>
    /// <remarks>
    /// <para>Purpose: Checks that the shape fits a battle between two human seats: they are ordered by seat order, as the several-humans option needs.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TwoHumanSeatsAreOrderedLikeTwoAiSeats()
    {
        (_, MatchState state) = MercenaryFixture.Start(false, SeatKind.Human, SeatKind.Human);
        Owner first = Owner.Of(new SeatId(1));
        Owner second = Owner.Of(new SeatId(2));

        BattleParties? parties = BattleParties.For(state, [second, first]);

        Assert.Equal(first, parties?.Lead);
        Assert.Equal(second, parties?.Opposing);
    }
}
