using AgentWars.Presentation.Replay;

namespace AgentWars.Presentation.Tests.Replay;

/// <summary>Tests the reading of the step field.</summary>
/// <remarks>
/// <para>Purpose: Ports the <c>parseTurnEntry</c> cases of the reference's <c>replayNavigation.test.ts</c>.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StepEntryTests
{
    /// <summary>A place from 1 to the number of steps is accepted, with or without spaces around it.</summary>
    /// <remarks>
    /// <para>Purpose: The text is trimmed.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The step at index 11 for the entry 12.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APlaceOnTheTimelineIsAccepted()
    {
        Assert.Equal(11, StepEntry.Parse("12", 13).Index);
        Assert.Equal(11, StepEntry.Parse(" 12 ", 13).Index);
        Assert.Equal(0, StepEntry.Parse("1", 13).Index);
        Assert.True(StepEntry.Parse("13", 13).IsValid);
    }

    /// <summary>Everything else is invalid.</summary>
    /// <remarks>
    /// <para>Purpose: An empty text, 0, a sign, a decimal point, an inner space, letters, a place past the last step, a number too big to hold and digits of another script give red.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No valid entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("0")]
    [InlineData("-3")]
    [InlineData("+12")]
    [InlineData("1.5")]
    [InlineData("1 2")]
    [InlineData("abc")]
    [InlineData("99")]
    [InlineData("14")]
    [InlineData("99999999999999999999")]
    [InlineData("4294967308")]
    [InlineData("١٢")]
    public void EverythingElseIsInvalid(string text) => Assert.False(StepEntry.Parse(text, 13).IsValid);

    /// <summary>A missing text, or no steps, is invalid and never throws.</summary>
    /// <remarks>
    /// <para>Purpose: A field read before the replay has steps must not fail.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No valid entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MissingInputIsInvalid()
    {
        Assert.False(StepEntry.Parse(null, 1).IsValid);
        Assert.False(StepEntry.Parse("1", 0).IsValid);
    }
}
