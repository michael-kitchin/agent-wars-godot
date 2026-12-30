using AgentWars.Core.State;
using AgentWars.Core.Strength;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Strength;

/// <summary>Tests the sub-units of damaged units and the steps a battle leaves.</summary>
/// <remarks>
/// <para>Purpose: Holds the table of sub-unit counts and the rule that turns survivors into hits left.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The counts and hits left of the rule.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleStrengthTests
{
    /// <summary>A parent brings the sub-units of its hits left.</summary>
    /// <param name="type">The unit type.</param>
    /// <param name="stepsLost">The steps lost.</param>
    /// <param name="expected">The count with step losses on.</param>
    /// <param name="off">The count with them off.</param>
    [Theory]
    [InlineData(UnitType.Infantry, 0, 8, 8)]
    [InlineData(UnitType.Infantry, 1, 4, 8)]
    [InlineData(UnitType.Armor, 0, 4, 4)]
    [InlineData(UnitType.Armor, 1, 3, 4)]
    [InlineData(UnitType.Armor, 2, 2, 4)]
    [InlineData(UnitType.Naval, 2, 2, 4)]
    [InlineData(UnitType.Air, 0, 3, 3)]
    [InlineData(UnitType.Air, 1, 2, 3)]
    [InlineData(UnitType.Missile, 0, 1, 1)]
    public void AParentBringsTheSubUnitsOfItsHitsLeft(UnitType type, int stepsLost, int expected, int off)
    {
        (_, MatchState state) = MercenaryFixture.Start(false, AgentWars.Core.Seats.SeatKind.Ai, AgentWars.Core.Seats.SeatKind.Ai);
        MatchUnit unit = MercenaryFixture.Unit(state, Owner.Neutral, state.Seats[0].Code, type, state.Seats[0].Home.Hexes.Min(), 1) with { StepsLost = stepsLost };

        Assert.Equal(expected, BattleStrength.SubUnits(PlainSettings.On, unit));
        Assert.Equal(off, BattleStrength.SubUnits(PlainSettings.Off, unit));
    }

    /// <summary>Survivors become hits left.</summary>
    /// <param name="type">The unit type.</param>
    /// <param name="entered">The hits left at the start.</param>
    /// <param name="placed">The sub-units placed.</param>
    /// <param name="survivors">The sub-units left.</param>
    /// <param name="expected">The hits left after.</param>
    [Theory]
    [InlineData(UnitType.Armor, 3, 4, 4, 3)]
    [InlineData(UnitType.Armor, 3, 4, 3, 2)]
    [InlineData(UnitType.Armor, 3, 4, 2, 1)]
    [InlineData(UnitType.Armor, 3, 4, 1, 1)]
    [InlineData(UnitType.Infantry, 2, 8, 8, 2)]
    [InlineData(UnitType.Infantry, 2, 8, 5, 2)]
    [InlineData(UnitType.Infantry, 2, 8, 4, 1)]
    [InlineData(UnitType.Infantry, 2, 8, 1, 1)]
    [InlineData(UnitType.Air, 2, 3, 3, 2)]
    [InlineData(UnitType.Air, 2, 3, 2, 1)]
    [InlineData(UnitType.Armor, 3, 2, 2, 3)]
    [InlineData(UnitType.Infantry, 2, 5, 4, 2)]
    public void SurvivorsBecomeHitsLeft(UnitType type, int entered, int placed, int survivors, int expected) =>
        Assert.Equal(expected, BattleStrength.HitsLeftAfter(PlainSettings.On, type, entered, placed, survivors));
}
