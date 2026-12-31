using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Battles.Beats;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Fire;

/// <summary>Tests of the ledger that applies hits to battle sub-units.</summary>
/// <remarks>
/// <para>Purpose: The casualty order, the most hits left, one step for each hit and no hit counted twice.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SubUnitHitsTests
{
    private static readonly BattleWorld World = BattleWorld.Start();

    private static SubUnit Sub(UnitType type, int number, int lost = 0) => BattleWorld.Sub(World.Ai, type, number, World.Center) with { StepsLost = lost };

    private static SubUnitHits Ledger(bool stepLosses) => new(World.State.Settings with { StepLosses = stepLosses });

    /// <summary>With the option off every hit destroys and no damage is recorded.</summary>
    [Fact]
    public void WithoutStepLossesAHitDestroys()
    {
        SubUnitHits hits = Ledger(false);

        Assert.Equal(1, hits.HitsLeft(Sub(UnitType.Armor, 1)));
        Assert.True(hits.Hit(Sub(UnitType.Armor, 1), World.Center));
        Assert.Empty(hits.Damage);
    }

    /// <summary>A sub-unit takes as many hits as a unit of its type, and a stale row does not count a hit twice.</summary>
    [Fact]
    public void WithStepLossesEachHitTakesOneStepUntilTheLast()
    {
        SubUnitHits hits = Ledger(true);
        SubUnit armor = Sub(UnitType.Armor, 1);

        Assert.False(hits.Hit(armor, World.Center));
        ImmutableArray<SubUnit> written = hits.Write([armor]);
        Assert.Equal(1, written[0].StepsLost);
        Assert.Equal(2, hits.HitsLeft(written[0]));
        Assert.False(hits.Hit(written[0], World.Center));
        Assert.True(hits.Hit(armor, World.Center));
        Assert.Equal(2, hits.Damage.Length);
        Assert.All(hits.Damage, row => Assert.Equal((armor.Id, World.Ai, World.Center), (row.Unit, row.Owner, row.Cell)));
    }

    /// <summary>The victim is picked by casualty order, then by the most hits left, then by the given order.</summary>
    [Fact]
    public void TheVictimIsTheSoftestTypeWithTheMostHitsLeft()
    {
        SubUnitHits hits = Ledger(true);
        SubUnit armor = Sub(UnitType.Armor, 1);
        SubUnit worn = Sub(UnitType.Infantry, 2, 1);
        SubUnit whole = Sub(UnitType.Infantry, 3);
        SubUnit twin = Sub(UnitType.Infantry, 4);

        Assert.Equal(whole, hits.NextVictim([armor, worn, whole, twin]));
        Assert.Equal(armor, hits.NextVictim([armor]));
        Assert.Null(hits.NextVictim([]));
    }

    /// <summary>A list with nothing damaged comes back as it is.</summary>
    [Fact]
    public void WritingWithoutDamageKeepsTheList()
    {
        ImmutableArray<SubUnit> units = [Sub(UnitType.Armor, 1)];

        Assert.Equal(units, Ledger(true).Write(units));
    }
}
