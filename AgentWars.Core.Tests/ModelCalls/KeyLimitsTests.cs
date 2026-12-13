using AgentWars.Core.ModelCalls;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.ModelCalls;

/// <summary>Tests the limits that one key teaches the host.</summary>
/// <remarks>
/// <para>Purpose: Ports the credit-limit cases of the reference and adds the one-key rule.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class KeyLimitsTests
{
    /// <summary>Makes limits on a clock that the test controls.</summary>
    /// <remarks>
    /// <para>Purpose: The out-of-credits window needs a clock that does not run.</para>
    /// <para>When to use: In every test of this class.</para>
    /// <para>Expected outcome: Limits that know nothing yet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static KeyLimits Make(SettableTimeProvider? time = null) => new(time ?? new SettableTimeProvider());

    /// <summary>A preferred size is clamped to the learned size, with a floor of 512.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the clamp test.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 8192, then 7896, then the floor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PreferredSizeIsClampedToTheLearnedSize()
    {
        KeyLimits limits = Make();
        Assert.Equal(8192, limits.EffectiveMaxTokens(8192));
        limits.NoteAffordableTokens(7896);
        Assert.Equal(7896, limits.EffectiveMaxTokens(8192));
        limits.NoteAffordableTokens(100);
        Assert.Equal(512, limits.EffectiveMaxTokens(8192));
    }

    /// <summary>A small advertised limit stays, and a larger one is lowered.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the advertised-limit test.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 128000 becomes 7896 and 256 stays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SmallAdvertisedLimitIsPreserved()
    {
        KeyLimits limits = Make();
        Assert.Equal(128000, limits.EffectiveMaxTokens(128000));
        limits.NoteAffordableTokens(7896);
        Assert.Equal(7896, limits.EffectiveMaxTokens(128000));
        Assert.Equal(256, limits.EffectiveMaxTokens(256));
    }

    /// <summary>A missing or bad preference gives the default.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the default test.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 2048.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-5)]
    public void MissingPreferenceGivesTheDefault(int? preferred) =>
        Assert.Equal(2048, Make().EffectiveMaxTokens(preferred));

    /// <summary>The smallest size wins, and bad sizes are ignored.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the note rules.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A larger later size changes nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SmallestSizeWinsAndBadSizesAreIgnored()
    {
        KeyLimits limits = Make();
        limits.NoteAffordableTokens(0);
        limits.NoteAffordableTokens(-1);
        Assert.Equal(8192, limits.EffectiveMaxTokens(8192));
        limits.NoteAffordableTokens(1000);
        limits.NoteAffordableTokens(5000);
        Assert.Equal(1000, limits.EffectiveMaxTokens(8192));
    }

    /// <summary>The out-of-credits note lasts 60 seconds and ends when cleared.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the latch test with a settable clock.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: True until the window ends, false after a clear.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OutOfCreditsLastsOneWindowAndClears()
    {
        var time = new SettableTimeProvider();
        KeyLimits limits = Make(time);
        Assert.False(limits.IsOutOfCredits);
        limits.NoteOutOfCredits();
        time.Advance(TimeSpan.FromMilliseconds(59_999));
        Assert.True(limits.IsOutOfCredits);
        time.Advance(TimeSpan.FromMilliseconds(1));
        Assert.False(limits.IsOutOfCredits);
        limits.NoteOutOfCredits();
        limits.NoteAffordableTokens(600);
        limits.Clear();
        Assert.False(limits.IsOutOfCredits);
        Assert.Equal(8192, limits.EffectiveMaxTokens(8192));
    }

    /// <summary>One key's limits do not change another's.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the per-key rule.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The second key is untouched.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LimitsOfOneKeyDoNotChangeAnother()
    {
        KeyLimits first = Make();
        KeyLimits second = Make();
        first.NoteAffordableTokens(600);
        first.NoteOutOfCredits();
        Assert.False(second.IsOutOfCredits);
        Assert.Equal(8192, second.EffectiveMaxTokens(8192));
    }
}
