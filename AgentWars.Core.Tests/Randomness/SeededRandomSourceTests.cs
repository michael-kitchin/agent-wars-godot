using AgentWars.Core.Randomness;

namespace AgentWars.Core.Tests.Randomness;

/// <summary>Tests the seeded generator against values computed with the reference's algorithm in Node.</summary>
/// <remarks>
/// <para>Purpose: Proves the generator matches the reference. Never change the expected values to make a test pass.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SeededRandomSourceTests
{
    /// <summary>Seeds 1 and 4294967295 give the reference's first four draws.</summary>
    /// <remarks>
    /// <para>Purpose: Proves parity of the generator, including the wrap-around seed.</para>
    /// <para>When to use: The test runner calls it with the rest of the suite.</para>
    /// <para>Expected outcome: Each draw times 2^32 equals the recorded integer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData(1u, new[] { 2693262067u, 11749833u, 2265367787u, 4213581821u })]
    [InlineData(4294967295u, new[] { 3850105811u, 813802916u, 3073704848u, 4054706436u })]
    public void MatchesTheReference(uint seed, uint[] expected)
    {
        var source = new SeededRandomSource(seed);

        uint[] actual = [.. expected.Select(_ => (uint)(source.NextDouble() * 4294967296.0))];

        Assert.Equal(expected, actual);
    }
}
