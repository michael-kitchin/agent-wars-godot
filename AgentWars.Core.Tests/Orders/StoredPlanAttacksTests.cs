using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Orders;

/// <summary>Tests the new aim of a stored plan after the list of spared sides changed.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>repickStoredPlanAttacks</c> of the reference: only an attack that the engine chose, whose hex now holds spared sides only, moves to a new target or goes away. An attack that the model ordered stays.</para>
/// <para>When to use: In every run of the core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StoredPlanAttacksTests
{
    /// <summary>The seat that plays against seat 1 in the fixtures.</summary>
    /// <remarks>
    /// <para>Purpose: Names the enemy seat of <see cref="OrderFixture"/> once.</para>
    /// <para>When to use: In the tests that spare the enemy.</para>
    /// <para>Expected outcome: Seat 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId Enemy = new(2);

    /// <summary>Builds one armored unit of seat 1 next to an enemy infantry, with a plan that holds the shot at it.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each test the same stored plan.</para>
    /// <para>When to use: At the start of each test.</para>
    /// <para>Expected outcome: The fixture, the shooter, its target and a plan with one ranged row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static (OrderFixture Fixture, MatchUnit Shooter, HexCell Target, OrderSet Plan) Staged()
    {
        OrderFixture start = OrderFixture.Start(false);
        HexCell post = start.Land(true);
        (OrderFixture withShooter, MatchUnit shooter) = start.WithOwn(post, UnitType.Armor, 71);
        HexCell target = withShooter.Map.Hexes.Values
            .Where(hex => hex.Role == HexRole.MemberLand && HexRange.Distance(post, hex.Cell) == 1 && hex.Cell != start.Base)
            .Select(hex => hex.Cell)
            .Order()
            .First();
        OrderFixture fixture = withShooter.WithEnemy(target);
        return (fixture, shooter, target, new OrderSet { RangedAttacks = [new RangedAttack(shooter.Id, target)] });
    }

    /// <summary>Spares the enemy in seat 1's memory.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the list change that the new aim answers.</para>
    /// <para>When to use: After the staged plan was made.</para>
    /// <para>Expected outcome: The state with the enemy on the list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    private static MatchState SparingEnemy(MatchState state) =>
        state.WithSeat(OrderFixture.One, own => own with { Memory = own.Memory with { SparedSides = [new SparedSide(Enemy, 1)] } });

    /// <summary>An attack that the engine chose against a side that is now spared goes away.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the main case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The plan holds no attack of the shooter and its pick is gone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEngineChosenAttackAtASparedSideGoesAway()
    {
        (OrderFixture fixture, MatchUnit shooter, HexCell target, OrderSet plan) = Staged();
        ImmutableArray<PlannedAttack> picks = [new PlannedAttack(shooter.Id, target)];

        (OrderSet next, ImmutableArray<PlannedAttack> nextPicks) = StoredPlanAttacks.Repick(fixture.Map, SparingEnemy(fixture.State), OrderFixture.One, plan, picks);

        Assert.DoesNotContain(next.RangedAttacks, row => row.Unit == shooter.Id);
        Assert.DoesNotContain(nextPicks, pick => pick.Unit == shooter.Id);
    }

    /// <summary>An attack that the model ordered stays, spared or not.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that only the engine's own rows are touched.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: With no pick for the row, the plan comes back unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAttackTheModelOrderedStays()
    {
        (OrderFixture fixture, _, _, OrderSet plan) = Staged();

        (OrderSet next, ImmutableArray<PlannedAttack> nextPicks) = StoredPlanAttacks.Repick(fixture.Map, SparingEnemy(fixture.State), OrderFixture.One, plan, []);

        Assert.Same(plan, next);
        Assert.Empty(nextPicks);
    }

    /// <summary>An attack at a side that is not spared stays.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the list decides, and not the change itself.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: With an empty list the plan comes back unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAttackAtASideThatIsNotSparedStays()
    {
        (OrderFixture fixture, MatchUnit shooter, HexCell target, OrderSet plan) = Staged();
        ImmutableArray<PlannedAttack> picks = [new PlannedAttack(shooter.Id, target)];

        (OrderSet next, ImmutableArray<PlannedAttack> nextPicks) = StoredPlanAttacks.Repick(fixture.Map, fixture.State, OrderFixture.One, plan, picks);

        Assert.Same(plan, next);
        Assert.Equal(picks, nextPicks);
    }

    /// <summary>A hex that also holds an enemy that is not spared keeps the attack.</summary>
    /// <remarks>
    /// <para>Purpose: Guards <c>holdsOnlyListedEnemies</c>: one enemy that is not listed, Neutral here, is enough.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The plan comes back unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHexWithAnUnsparedEnemyKeepsTheAttack()
    {
        (OrderFixture fixture, MatchUnit shooter, HexCell target, OrderSet plan) = Staged();
        MatchUnit other = MercenaryFixture.Unit(fixture.State, Owner.Neutral, fixture.State.Seats[1].Code, UnitType.Infantry, target, 63);
        MatchState crowded = SparingEnemy(fixture.State) with { Units = [.. fixture.State.Units, other] };
        ImmutableArray<PlannedAttack> picks = [new PlannedAttack(shooter.Id, target)];

        (OrderSet next, _) = StoredPlanAttacks.Repick(fixture.Map, crowded, OrderFixture.One, plan, picks);

        Assert.Same(plan, next);
    }
}
