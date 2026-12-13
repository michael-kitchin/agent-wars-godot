using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Bonuses;

/// <summary>Ports the cases of the reference's tech bonus tests.</summary>
/// <remarks>
/// <para>Purpose: Guards who is advanced and what the bonus adds.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The results of <c>techBonusRules.test.ts</c> and <c>techHitBonusLookup.test.ts</c>, without the table text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TechRulesTests
{
    /// <summary>A birth hex is advanced at the map's urban minimum and basic below it.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the printed urban count rule, 21 and 20 on the global map.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Advanced at 21, basic at 20, and basic with no birth hex or a hex that is not on the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AUnitIsAdvancedAtTheUrbanMinimum()
    {
        int minimum = MapCatalog.Global.Rules.AdvancedMinUrbanCells;
        GameMap high = TestMaps.Create(urbanCellsPerHex: minimum);
        GameMap low = TestMaps.Create(urbanCellsPerHex: minimum - 1);
        HexCell cell = high.Hexes.Values.First(hex => hex.Role == HexRole.MemberLand).Cell;
        Assert.True(TechRules.IsAdvanced(high, cell));
        Assert.False(TechRules.IsAdvanced(low, low.Hexes.Values.First(hex => hex.Role == HexRole.MemberLand).Cell));
        Assert.False(TechRules.IsAdvanced(high, null));
        Assert.False(TechRules.IsAdvanced(high, HexCell.Parse("8101bffffffffff")));
    }

    /// <summary>Low adds 2 attack and no defense for an advanced unit, and high adds both.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the bonus numbers.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Attack 2 at low and high, defense 2 at high only, and nothing for a basic unit or when off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheBonusIsTwoOnAttackAtLowAndOnDefenseAtHigh()
    {
        Assert.Equal([2, 0], [TechRules.AttackBonus(true, BonusLevel.Low), TechRules.DefenseBonus(true, BonusLevel.Low)]);
        Assert.Equal([2, 2], [TechRules.AttackBonus(true, BonusLevel.High), TechRules.DefenseBonus(true, BonusLevel.High)]);
        Assert.Equal([0, 0], [TechRules.AttackBonus(false, BonusLevel.High), TechRules.DefenseBonus(false, BonusLevel.High)]);
        Assert.Equal([0, 0], [TechRules.AttackBonus(true, BonusLevel.Off), TechRules.DefenseBonus(true, BonusLevel.Off)]);
    }
}
