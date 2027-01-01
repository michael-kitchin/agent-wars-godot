using AgentWars.Core.Strength;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Strength;

/// <summary>Tests the hits that a unit has left after a battle.</summary>
/// <remarks>
/// <para>Purpose: Holds the table that turns the hits of the sub-units into the unit's hits left.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The hits left of the rule.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleStrengthTests
{
    /// <summary>The total of the sub-units' hits gives the hits left, at each edge of the table.</summary>
    /// <param name="type">The unit type.</param>
    /// <param name="entered">The hits left at the start.</param>
    /// <param name="total">The total of the sub-units' hits.</param>
    /// <param name="expected">The hits left after.</param>
    [Theory]
    [InlineData(UnitType.Armor, 3, 12, 3)]
    [InlineData(UnitType.Armor, 3, 10, 3)]
    [InlineData(UnitType.Armor, 3, 9, 2)]
    [InlineData(UnitType.Armor, 3, 7, 2)]
    [InlineData(UnitType.Armor, 3, 6, 1)]
    [InlineData(UnitType.Armor, 3, 1, 1)]
    [InlineData(UnitType.Naval, 2, 8, 2)]
    [InlineData(UnitType.Naval, 1, 4, 1)]
    [InlineData(UnitType.Infantry, 2, 16, 2)]
    [InlineData(UnitType.Infantry, 2, 9, 2)]
    [InlineData(UnitType.Infantry, 2, 8, 1)]
    [InlineData(UnitType.Infantry, 2, 1, 1)]
    [InlineData(UnitType.Infantry, 1, 8, 1)]
    [InlineData(UnitType.Air, 2, 6, 2)]
    [InlineData(UnitType.Air, 2, 5, 2)]
    [InlineData(UnitType.Air, 2, 4, 1)]
    [InlineData(UnitType.Air, 2, 1, 1)]
    [InlineData(UnitType.Air, 1, 3, 1)]
    [InlineData(UnitType.Missile, 1, 1, 1)]
    public void TheTotalOfHitsGivesTheHitsLeft(UnitType type, int entered, int total, int expected) =>
        Assert.Equal(expected, BattleStrength.HitsLeftAfter(type, entered, total));

    /// <summary>For every type, strength and total, the result is at least 1, at most the entered hits, and never rises as the total falls.</summary>
    [Fact]
    public void AUnitNeverGainsAHit()
    {
        foreach (UnitType type in Enum.GetValues<UnitType>())
        {
            int most = UnitStrength.MaxHitsWithStepLosses(type);
            int full = AgentWars.Core.Battles.BattleRanges.SubUnitCount(type);
            for (int entered = 1; entered <= most; entered++)
            {
                Assert.Equal(entered, BattleStrength.HitsLeftAfter(type, entered, full * entered));
                int previous = entered;
                for (int total = full * entered; total >= 1; total--)
                {
                    int after = BattleStrength.HitsLeftAfter(type, entered, total);
                    Assert.InRange(after, 1, previous);
                    previous = after;
                }
            }
        }
    }
}
