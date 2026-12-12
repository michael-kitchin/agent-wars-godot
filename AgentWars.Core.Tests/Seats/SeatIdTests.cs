using AgentWars.Core.Seats;

namespace AgentWars.Core.Tests.Seats;

/// <summary>Tests seat ID parsing and range checks.</summary>
/// <remarks>
/// <para>Purpose: Proves that only seat1 to seat4 are valid IDs.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SeatIdTests
{
    /// <summary>seat4 parses and its text round-trips.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the top of the range is valid.</para>
    /// <para>When to use: The test runner calls it with the rest of the suite.</para>
    /// <para>Expected outcome: The ID with number 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ParsesSeatFour()
    {
        SeatId? parsed = SeatId.TryParse("seat4");

        Assert.Equal(4, parsed?.Number);
        Assert.Equal("seat4", parsed?.ToString());
    }

    /// <summary>Anything but the four exact names is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Proves untrusted text cannot make an ID.</para>
    /// <para>When to use: The test runner calls it with the rest of the suite.</para>
    /// <para>Expected outcome: Null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData("seat5")]
    [InlineData("seat0")]
    [InlineData("SEAT1")]
    [InlineData(" seat1")]
    [InlineData("")]
    [InlineData(null)]
    public void RejectsOtherText(string? text) => Assert.Null(SeatId.TryParse(text));

    /// <summary>A number outside 1 to 4 throws.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the constructor keeps IDs in range.</para>
    /// <para>When to use: The test runner calls it with the rest of the suite.</para>
    /// <para>Expected outcome: An ArgumentOutOfRangeException.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public void ConstructorRejectsOutOfRange(int number) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new SeatId(number));
}
