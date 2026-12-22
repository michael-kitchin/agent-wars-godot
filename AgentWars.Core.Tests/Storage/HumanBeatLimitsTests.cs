using AgentWars.Core.Battles;

namespace AgentWars.Core.Tests.Storage;

/// <summary>Tests the list and the stored text of the beat limit between humans.</summary>
/// <remarks>
/// <para>Purpose: Proves the offered limits, the default and the reading of stored text, which differs from the AI-only limit for a missing value.</para>
/// <para>When to use: Run it after a change to <see cref="HumanBeatLimits"/>.</para>
/// <para>Expected outcome: Each test passes. Each asserts one outcome.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HumanBeatLimitsTests
{
    /// <summary>The offered limits are the list that players know.</summary>
    [Fact]
    public void TheOfferedLimitsAreTheKnownList() => Assert.Equal([20, 30, 40, 50, 100], HumanBeatLimits.Offered);

    /// <summary>A missing stored limit is the default of 50.</summary>
    [Fact]
    public void AMissingLimitIsFifty() => Assert.Equal(50, HumanBeatLimits.FromStored(null));

    /// <summary>The word unlimited is no limit.</summary>
    [Fact]
    public void TheWordUnlimitedIsNoLimit() => Assert.Null(HumanBeatLimits.FromStored("unlimited"));

    /// <summary>A number that is not offered is refused.</summary>
    [Fact]
    public void ANumberThatIsNotOfferedIsRefused() => Assert.Throws<FormatException>(() => HumanBeatLimits.FromStored("35"));

    /// <summary>Text that is not a number is refused.</summary>
    [Fact]
    public void TextThatIsNotANumberIsRefused() => Assert.Throws<FormatException>(() => HumanBeatLimits.FromStored("many"));

    /// <summary>A negative number is refused.</summary>
    [Fact]
    public void ANegativeNumberIsRefused() => Assert.Throws<FormatException>(() => HumanBeatLimits.FromStored("-50"));

    /// <summary>A written limit reads back as the same limit.</summary>
    [Fact]
    public void AWrittenLimitReadsBack() => Assert.Equal(100, HumanBeatLimits.FromStored(HumanBeatLimits.ToStored(100)));

    /// <summary>No limit is written as the word unlimited.</summary>
    [Fact]
    public void NoLimitIsWrittenAsUnlimited() => Assert.Equal("unlimited", HumanBeatLimits.ToStored(null));
}
