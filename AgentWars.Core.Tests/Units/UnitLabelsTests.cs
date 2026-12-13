using AgentWars.Core.Seats;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Units;

/// <summary>Tests the unit labels.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's label cases: ordinals for human sides, Roman numerals for AI sides, and the noun of each type.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The reference's text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class UnitLabelsTests
{
    /// <summary>Human units use ordinals, with the teens as exceptions.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the suffix rules.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 1st, 2nd, 3rd, 4th, 11th, 12th, 13th, 21st, 112th.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData(1, "1st Infantry")]
    [InlineData(2, "2nd Infantry")]
    [InlineData(3, "3rd Infantry")]
    [InlineData(4, "4th Infantry")]
    [InlineData(11, "11th Infantry")]
    [InlineData(12, "12th Infantry")]
    [InlineData(13, "13th Infantry")]
    [InlineData(21, "21st Infantry")]
    [InlineData(112, "112th Infantry")]
    [InlineData(1001, "1,001st Infantry")]
    public void HumanUnitsUseOrdinals(int ordinal, string expected) =>
        Assert.Equal(expected, UnitLabels.Of(new UnitId(new SideCode(SeatKind.Human, 1), UnitType.Infantry, ordinal)));

    /// <summary>AI units use Roman numerals.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the numeral rules.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: I, IV, IX, XIV, XLIX, MCMXCIV.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData(1, "I Armored")]
    [InlineData(4, "IV Armored")]
    [InlineData(9, "IX Armored")]
    [InlineData(14, "XIV Armored")]
    [InlineData(49, "XLIX Armored")]
    [InlineData(1994, "MCMXCIV Armored")]
    public void AiUnitsUseRomanNumerals(int ordinal, string expected) =>
        Assert.Equal(expected, UnitLabels.Of(new UnitId(new SideCode(SeatKind.Ai, 2), UnitType.Armor, ordinal)));

    /// <summary>Each type has its noun.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the nouns.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Fleet, Squadron and Missile for the other types.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachTypeHasItsNoun()
    {
        var side = new SideCode(SeatKind.Human, 1);
        Assert.Equal("2nd Fleet", UnitLabels.Of(new UnitId(side, UnitType.Naval, 2)));
        Assert.Equal("2nd Squadron", UnitLabels.Of(new UnitId(side, UnitType.Air, 2)));
        Assert.Equal("2nd Missile", UnitLabels.Of(new UnitId(side, UnitType.Missile, 2)));
    }
}
