using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.Tests.Battles.Beats;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Fire;

/// <summary>Tests the rule that keeps a shooter in place after its march was cut short.</summary>
/// <remarks>
/// <para>Purpose: Ports the seven cases of the reference's <c>tacticalClampedMoveGuards.test.ts</c>. The shooter is an AI infantry sub-unit on a plain battle, and the enemy is a human infantry sub-unit.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ClampedMoveGuardsTests
{
    /// <summary>The id of the shooter.</summary>
    /// <remarks>
    /// <para>Purpose: Names the shooter in every case.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: One fixed id.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SubUnitId Shooter = BattleWorld.Id(UnitType.Infantry, 11);

    /// <summary>Makes the battle of the cases: the shooter at the center and the enemy at the given distance.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the cases.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: The context, the enemy's cell, a free cell next to the shooter and a free cell two steps away.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="enemyDistance">How far the enemy stands from the shooter.</param>
    /// <param name="friendOnStep">Whether a second AI sub-unit stands on the free neighbor.</param>
    private static (BattleContext Context, HexCell Enemy, HexCell Applied, HexCell Ordered) Scene(int enemyDistance = 1, bool friendOnStep = false)
    {
        var world = BattleWorld.Start();
        HexCell at = world.Center;
        HexCell enemy = FireFixtures.Ring(world, at, enemyDistance)[0];
        HexCell applied = FireFixtures.Ring(world, at, 1).First(cell => cell != enemy);
        HexCell ordered = FireFixtures.Ring(world, at, 2).First(cell => cell != enemy);
        List<SubUnit> units = [BattleWorld.Sub(world.Ai, UnitType.Infantry, 11, at), BattleWorld.Sub(world.Human, UnitType.Infantry, 1, enemy)];
        if (friendOnStep)
        {
            units.Add(BattleWorld.Sub(world.Ai, UnitType.Infantry, 12, applied));
        }

        return (FireFixtures.Over(world.With([.. units]), FireFixtures.Terrain([])), enemy, applied, ordered);
    }

    /// <summary>Holds a shortened step that enters no enemy when the shooter can already fire.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's case "a shortened step is held when the sub-unit can already shoot and the step enters no enemy".</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: True, and the pick is the enemy's cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AShortenedStepIsHeldWhenTheSubUnitCanAlreadyShootAndTheStepEntersNoEnemy()
    {
        (BattleContext context, HexCell enemy, HexCell applied, HexCell ordered) = Scene();

        Assert.Equal(enemy, RangedTargets.PickClosestEnemy(context, Shooter));
        Assert.True(ClampedMoveGuards.HoldsShooter(context, Shooter, (ordered, applied)));
    }

    /// <summary>Does not hold when the only enemy in reach belongs to a spared owner.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's case with a spared owner.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: False.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AShortenedStepIsNotHeldWhenTheOnlyEnemyInReachIsSpared()
    {
        (BattleContext context, _, HexCell applied, HexCell ordered) = Scene();

        Assert.False(ClampedMoveGuards.HoldsShooter(context, Shooter, (ordered, applied), new HashSet<SeatId> { new(1) }));
    }

    /// <summary>Does not hold a step onto an enemy cell.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's case "a shortened step onto an enemy cell is not held".</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: False.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AShortenedStepOntoAnEnemyCellIsNotHeld()
    {
        (BattleContext context, HexCell enemy, _, HexCell ordered) = Scene();

        Assert.False(ClampedMoveGuards.HoldsShooter(context, Shooter, (ordered, enemy)));
    }

    /// <summary>Does not hold a move that reached the ordered cell.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's case "a move that reaches the ordered cell is not held".</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: False, though an enemy is in reach.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMoveThatReachesTheOrderedCellIsNotHeld()
    {
        (BattleContext context, HexCell enemy, _, HexCell ordered) = Scene();

        Assert.Equal(enemy, RangedTargets.PickClosestEnemy(context, Shooter));
        Assert.False(ClampedMoveGuards.HoldsShooter(context, Shooter, (ordered, ordered)));
    }

    /// <summary>Does not hold when the only enemy is out of infantry range.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's case "a shortened step is not held when the only enemy is out of infantry range".</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No pick, and False.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AShortenedStepIsNotHeldWhenTheOnlyEnemyIsOutOfInfantryRange()
    {
        (BattleContext context, _, HexCell applied, HexCell ordered) = Scene(4);

        Assert.Null(RangedTargets.PickClosestEnemy(context, Shooter));
        Assert.False(ClampedMoveGuards.HoldsShooter(context, Shooter, (ordered, applied)));
    }

    /// <summary>Does not count a friendly unit on the step as contact.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's case "a friendly unit on the shortened step does not count as melee contact".</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: True.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFriendlyUnitOnTheShortenedStepDoesNotCountAsContact()
    {
        (BattleContext context, _, HexCell applied, HexCell ordered) = Scene(friendOnStep: true);

        Assert.True(ClampedMoveGuards.HoldsShooter(context, Shooter, (ordered, applied)));
    }

    /// <summary>Does not hold an unknown sub-unit and does not throw.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's case "an unknown sub-unit id is not held".</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: False.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUnknownSubUnitIsNotHeld()
    {
        (BattleContext context, _, HexCell applied, HexCell ordered) = Scene();

        Assert.False(ClampedMoveGuards.HoldsShooter(context, BattleWorld.Id(UnitType.Infantry, 99), (ordered, applied)));
    }
}
