using System.Collections.Immutable;
using AgentWars.Presentation.Replay;

namespace AgentWars.Presentation.Tests.Replay;

/// <summary>Tests the reading of the turn field.</summary>
/// <remarks>
/// <para>Purpose: Ports the <c>parseTurnEntry</c> cases of the reference's <c>replayNavigation.test.ts</c>.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TurnEntryTests
{
    /// <summary>A recorded whole turn is accepted, with or without spaces around it.</summary>
    /// <remarks>
    /// <para>Purpose: The text is trimmed.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The step of turn 12.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARecordedTurnIsAccepted()
    {
        ImmutableArray<int> turns = [10, 11, 12, 13];
        Assert.Equal(2, TurnEntry.Parse("12", turns).Index);
        Assert.Equal(2, TurnEntry.Parse(" 12 ", turns).Index);
        Assert.True(TurnEntry.Parse("10", turns).IsValid);
    }

    /// <summary>Everything else is invalid.</summary>
    /// <remarks>
    /// <para>Purpose: An empty text, 0, a sign, a decimal point, an inner space, letters, a turn that was not recorded, a number too big to hold and digits of another script give red.</para>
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
    [InlineData("9")]
    [InlineData("99999999999999999999")]
    [InlineData("4294967308")]
    [InlineData("١٢")]
    public void EverythingElseIsInvalid(string text) => Assert.False(TurnEntry.Parse(text, [10, 11, 12, 13]).IsValid);

    /// <summary>A missing text or turn list is invalid and never throws.</summary>
    /// <remarks>
    /// <para>Purpose: A field read before the replay has turns must not fail.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No valid entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MissingInputIsInvalid()
    {
        Assert.False(TurnEntry.Parse(null, [1]).IsValid);
        Assert.False(TurnEntry.Parse("1", default).IsValid);
    }
}
