using AgentWars.Core.State;
using AgentWars.Core.Strength;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Strength;

/// <summary>Tests how many hits a unit takes.</summary>
/// <remarks>
/// <para>Purpose: Proves the hit counts with step losses on and off, and the hits that a damaged unit has left.</para>
/// <para>When to use: Run it after a change to <see cref="UnitStrength"/>.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class UnitStrengthTests
{
    /// <summary>With the option on, each type takes its own number of hits.</summary>
    [Theory]
    [InlineData(UnitType.Infantry, 2)]
    [InlineData(UnitType.Armor, 3)]
    [InlineData(UnitType.Naval, 3)]
    [InlineData(UnitType.Air, 2)]
    [InlineData(UnitType.Missile, 1)]
    public void HitsForEachTypeWithStepLosses(UnitType type, int hits) =>
        Assert.Equal(hits, UnitStrength.MaxHits(StoredStates.Settings(true) with { StepLosses = true }, type));

    /// <summary>With the option off, every unit takes one hit.</summary>
    [Theory]
    [InlineData(UnitType.Infantry)]
    [InlineData(UnitType.Armor)]
    [InlineData(UnitType.Naval)]
    [InlineData(UnitType.Air)]
    [InlineData(UnitType.Missile)]
    public void OneHitWithoutStepLosses(UnitType type) => Assert.Equal(1, UnitStrength.MaxHits(StoredStates.Settings(true), type));

    /// <summary>A damaged unit has fewer hits left, and a whole one has all of them.</summary>
    [Theory]
    [InlineData(0, 3)]
    [InlineData(1, 2)]
    [InlineData(2, 1)]
    public void HitsLeftFallWithStepsLost(int lost, int left)
    {
        MatchState state = StoredStates.TwoSeats();
        MatchUnit unit = state.Units[0];
        unit = unit with { Id = new UnitId(unit.Id.Side, UnitType.Armor, 99), StepsLost = lost };

        Assert.Equal((left, lost > 0), (UnitStrength.HitsLeft(StoredStates.Settings(true) with { StepLosses = true }, unit), UnitStrength.IsDamaged(unit)));
    }
}
