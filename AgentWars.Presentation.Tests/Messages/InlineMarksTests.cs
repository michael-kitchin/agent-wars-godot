using AgentWars.Presentation.Messages;

namespace AgentWars.Presentation.Tests.Messages;

/// <summary>Tests the centring of a message line's marks and text.</summary>
/// <remarks>
/// <para>Purpose: Proves that the middles meet, in whole pixels.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class InlineMarksTests
{
    /// <summary>Items of one height stay.</summary>
    [Fact]
    public void EqualHeightsMoveNothing() => Assert.Equal([0f, 0f, 0f], InlineMarks.TopOffsets([16f, 16f, 16f]));

    /// <summary>A short arrow and the text centre on a tall flag.</summary>
    [Fact]
    public void ShorterItemsCentreOnTheTallest() => Assert.Equal([3f, 0f, 1f], InlineMarks.TopOffsets([10f, 16f, 14f]));

    /// <summary>A first line that is the tallest moves only the marks.</summary>
    [Fact]
    public void ATallFirstLineMovesOnlyTheMarks() => Assert.Equal([2f, 3f, 0f], InlineMarks.TopOffsets([14f, 12f, 18f]));

    /// <summary>Offsets are whole and never negative.</summary>
    [Fact]
    public void OffsetsAreWholeAndNeverNegative() =>
        Assert.All(InlineMarks.TopOffsets([11f, 14.5f, 16.2f]), offset => Assert.True(offset >= 0f && offset == MathF.Floor(offset)));
}
