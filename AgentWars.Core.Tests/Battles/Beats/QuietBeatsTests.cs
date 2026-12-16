using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Battles.Fire;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Beats;

/// <summary>Tests of the quiet beat checks of a battle.</summary>
/// <remarks>
/// <para>Purpose: Ports the nine cases of the reference's <c>tacticalQuietBeat.test.ts</c>.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class QuietBeatsTests
{
    /// <summary>The scene's world, which names the two parties.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the cells and owners of the cases.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: Never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly BattleWorld World = BattleWorld.Start();

    /// <summary>Gives the cell a number of steps out from the first core cell.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>stepsOut</c>.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: The cell, or the origin for 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="steps">The distance.</param>
    private static HexCell StepsOut(int steps) => steps == 0 ? World.Center : FireFixtures.Ring(World, World.Center, steps)[0];

    /// <summary>Builds a sub-unit a number of steps from the origin.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>at</c>.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: An armor sub-unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="number">A number that keeps ids apart.</param>
    /// <param name="owner">The owner.</param>
    /// <param name="steps">The distance from the origin.</param>
    private static SubUnit At(int number, Owner owner, int steps) => BattleWorld.Sub(owner, UnitType.Armor, number, StepsOut(steps));

    /// <summary>Gives a die of a kind for an owner.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>roll</c>.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: One die row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind.</param>
    /// <param name="owner">The owner, or none.</param>
    private static DieRoll Roll(DieRollKind kind, Owner? owner) =>
        new() { Kind = kind, Owner = owner, Unit = UnitType.Armor, Defense = null, Threshold = 1, Face = 1, Cell = World.Center };

    /// <summary>Tests the movement check between the two parties of the world.</summary>
    /// <remarks>
    /// <para>Purpose: Short access for the cases.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: Whether anyone moved closer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="before">The sub-units before.</param>
    /// <param name="after">The sub-units after.</param>
    private static bool MovedCloser(SubUnit[] before, SubUnit[] after) => QuietBeats.AnyMovedCloser(before, after, World.Human, World.Ai);

    /// <summary>Counts the ranged and air strike dice of an owner only.</summary>
    /// <remarks>
    /// <para>Purpose: Return fire, anti-air, melee and counter-fire are not attack shots.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Two for the lead and one for the other.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AttackShotsAreTheRangedAndAirStrikeDiceOfTheNamedOwner()
    {
        DieRollKind[] others = [DieRollKind.ReturnFire, DieRollKind.AntiAir, DieRollKind.CounterFire, DieRollKind.Melee, DieRollKind.MeleeDefense];
        DieRoll[] rolls = [Roll(DieRollKind.Ranged, World.Human), Roll(DieRollKind.AirStrike, World.Human), Roll(DieRollKind.Ranged, World.Ai), .. others.Select(kind => Roll(kind, World.Human)), Roll(DieRollKind.CounterFire, null)];

        Assert.Equal(2, QuietBeats.CountAttackShots(rolls, World.Human));
        Assert.Equal(1, QuietBeats.CountAttackShots(rolls, World.Ai));
    }

    /// <summary>Does not count a unit that stays put.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing moved is not moving closer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: False.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NothingMovedIsNotMovingCloser()
    {
        SubUnit[] units = [At(1, World.Human, 3), At(2, World.Ai, 0)];

        Assert.False(MovedCloser(units, units));
    }

    /// <summary>Counts a step toward the enemy.</summary>
    /// <remarks>
    /// <para>Purpose: Moving closer is the reason a beat is not quiet.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: True.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OneStepTowardTheEnemyIsMovingCloser() =>
        Assert.True(MovedCloser([At(1, World.Human, 3), At(2, World.Ai, 0)], [At(1, World.Human, 2), At(2, World.Ai, 0)]));

    /// <summary>Does not count a step away.</summary>
    /// <remarks>
    /// <para>Purpose: A retreat is quiet.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: False.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStepAwayIsNotMovingCloser() =>
        Assert.False(MovedCloser([At(1, World.Human, 2), At(2, World.Ai, 0)], [At(1, World.Human, 3), At(2, World.Ai, 0)]));

    /// <summary>Does not count a withdrawal of the other side.</summary>
    /// <remarks>
    /// <para>Purpose: A side that stands still gains nothing when the other withdraws.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: False.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStillSideDoesNotCountWhenTheOtherOnlyWithdraws() =>
        Assert.False(MovedCloser([At(1, World.Human, 0), At(2, World.Ai, 2)], [At(1, World.Human, 0), At(2, World.Ai, 4)]));

    /// <summary>Counts a rear unit that advances while a nearer one holds.</summary>
    /// <remarks>
    /// <para>Purpose: Each unit is tested on its own.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: True.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARearUnitThatAdvancesCountsWhileANearerOneHolds()
    {
        SubUnit screen = At(3, World.Human, 1);

        Assert.True(MovedCloser([screen, At(1, World.Human, 4), At(2, World.Ai, 0)], [screen, At(1, World.Human, 3), At(2, World.Ai, 0)]));
    }

    /// <summary>Gives no distance when the other party has no unit.</summary>
    /// <remarks>
    /// <para>Purpose: A side with no sub-unit gives no distance to close.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: False.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASideWithNoSubUnitGivesNoDistanceToClose() =>
        Assert.False(MovedCloser([At(1, World.Human, 3)], [At(1, World.Human, 2)]));

    /// <summary>Does not test a sub-unit that appeared during the beat.</summary>
    /// <remarks>
    /// <para>Purpose: Only units listed before are measured.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: False.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANewSubUnitIsNotTested() =>
        Assert.False(MovedCloser([At(2, World.Ai, 0)], [At(1, World.Human, 1), At(2, World.Ai, 0)]));

    /// <summary>Calls a beat quiet only when nothing at all happened.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's quiet beat rule.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Only the all-still beat is quiet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABeatIsQuietOnlyWithNothingHappening()
    {
        var still = new BeatActivity(1, 0, 0, false);

        Assert.True(QuietBeats.IsQuiet(still, false, false));
        Assert.False(QuietBeats.IsQuiet(still, true, false));
        Assert.False(QuietBeats.IsQuiet(still with { LeadShots = 1 }, false, false));
        Assert.False(QuietBeats.IsQuiet(still with { OpposingShots = 1 }, false, false));
        Assert.False(QuietBeats.IsQuiet(still with { MeleeFought = true }, false, false));
        Assert.False(QuietBeats.IsQuiet(still, false, true));
    }
}
