using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Orders;

/// <summary>Checks that a refusal never tells a seat what it cannot know.</summary>
/// <remarks>
/// <para>Purpose: Two states that differ only in what a seat cannot see must give the same answer to every order.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Equal answers for strikes, drops, ranged attacks and launches.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class OrderSecrecyTests
{
    /// <summary>Finds a hex within a radius of the base that the seat has no intel on.</summary>
    /// <remarks>
    /// <para>Purpose: The hidden hex of the cases. An air unit sees as far as it strikes, so such a hex may be in sight but is never explored.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: A hex on the map that is not in the seat's intel.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when none exists.</para>
    /// </remarks>
    /// <param name="fixture">The match.</param>
    /// <param name="radius">The radius around the base.</param>
    private static HexCell Hidden(OrderFixture fixture, int radius)
    {
        SeatPerspective view = SeatPerspective.For(fixture.Map, fixture.State, OrderFixture.One);
        return HexGrid.Disk(fixture.Base, radius).First(cell => cell != fixture.Base && fixture.Map.Hexes.ContainsKey(cell) && !view.Explored.Contains(cell));
    }

    /// <summary>A hidden enemy unit or fortification changes no answer to a strike or a ranged attack.</summary>
    /// <remarks>
    /// <para>Purpose: A seat cannot probe an unseen hex.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Equal answers whether or not the hex holds an enemy or a fortification.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHiddenHexAnswersTheSameWhateverItHolds()
    {
        OrderFixture fixture = OrderFixture.Start(true);
        HexCell hidden = Hidden(fixture, 3);
        MatchState fortified = fixture.State with
        {
            Control = fixture.State.Control.SetItem(hidden, Owner.Neutral),
            FortifiedCells = fixture.State.FortifiedCells.SetItem(hidden, [hidden]),
            Infrastructure = fixture.State.Infrastructure.SetItem(hidden, new HexInfrastructure(2, 1, 1)),
        };
        foreach (StrikeTarget type in Enum.GetValues<StrikeTarget>())
        {
            var strike = new AirStrike(fixture.Air.Id, hidden, type);
            Assert.Equal(AirRules.Check(fixture.Map, fixture.State, OrderFixture.One, strike), AirRules.Check(fixture.Map, fortified, OrderFixture.One, strike));
        }

        (OrderFixture withArmor, MatchUnit armor) = fixture.WithOwn(fixture.Base, UnitType.Armor, 63);
        HexCell neighbor = Hidden(withArmor, 1);
        MatchState fortifiedNeighbor = withArmor.State with
        {
            Control = withArmor.State.Control.SetItem(neighbor, Owner.Neutral),
            FortifiedCells = withArmor.State.FortifiedCells.SetItem(neighbor, [neighbor]),
        };
        var attack = new RangedAttack(armor.Id, neighbor);
        Assert.Equal(FireRules.Check(withArmor.Map, withArmor.State, OrderFixture.One, attack), FireRules.Check(withArmor.Map, fortifiedNeighbor, OrderFixture.One, attack));
    }

    /// <summary>Damage in an unexplored hex changes no answer to a strike at its infrastructure.</summary>
    /// <remarks>
    /// <para>Purpose: A seat is judged by the printed counts of a hex it has not explored.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Equal answers whether the hex's airport is intact or destroyed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DamageInAnUnexploredHexIsNotRevealed()
    {
        OrderFixture fixture = OrderFixture.Start(true);
        HexCell hidden = Hidden(fixture, 3);
        MatchState intact = fixture.State with { Infrastructure = fixture.State.Infrastructure.SetItem(hidden, new HexInfrastructure(3, 2, 1)) };
        MatchState bombed = fixture.State with { Infrastructure = fixture.State.Infrastructure.SetItem(hidden, default) };
        foreach (StrikeTarget type in new[] { StrikeTarget.Urban, StrikeTarget.Airport, StrikeTarget.Seaport })
        {
            var strike = new AirStrike(fixture.Air.Id, hidden, type);
            Assert.Equal(AirRules.Check(fixture.Map, intact, OrderFixture.One, strike), AirRules.Check(fixture.Map, bombed, OrderFixture.One, strike));
        }
    }

    /// <summary>A launch at an unexplored hex gets the same answer whatever the hex holds.</summary>
    /// <remarks>
    /// <para>Purpose: A seat cannot probe an unexplored hex with a launch.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Equal refusals.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALaunchAtAnUnexploredHexRevealsNothing()
    {
        OrderFixture fixture = OrderFixture.Start(true);
        HexCell hidden = Hidden(fixture, fixture.Map.Profile.Rules.MissileRangeHexes);
        (OrderFixture withMissile, MatchUnit missile) = fixture.WithOwn(fixture.Base, UnitType.Missile, 66);
        OrderFixture withEnemy = withMissile.WithEnemy(hidden);
        var launch = new MissileLaunch(missile.Id, hidden);
        Assert.Equal(FireRules.Check(withMissile.Map, withMissile.State, OrderFixture.One, launch), FireRules.Check(withEnemy.Map, withEnemy.State, OrderFixture.One, launch));
    }
}
