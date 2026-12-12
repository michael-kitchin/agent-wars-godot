using System.Collections.Immutable;
using AgentWars.Core.Randomness;

namespace AgentWars.Core.Tests.Randomness;

/// <summary>Tests the replay generators and the draw log.</summary>
/// <remarks>
/// <para>Purpose: Ports the meaning of the reference's capture tests (call order across streams, skipped draws) and checks each way a replay refuses.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every refusal names the streams or draws that differ.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReplayRandomSourcesTests
{
    /// <summary>A log with a combat stream and a doctrine stream.</summary>
    /// <remarks>
    /// <para>Purpose: The log the tests share: streams 0 and 1, and draws in the order 0, 1, 0.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A log with two streams and three draws.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static RandomDrawLog Log() => RandomDrawLog.Parse(
        """{"streams":[{"purpose":"combat","seed":1,"skippedDraws":0},{"purpose":"doctrine","seed":2,"skippedDraws":3}],"draws":[[0,0.25],[1,0.5],[0,0.75]],"other":1}""");

    /// <summary>Draws across two streams come back in log order.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the interleaved streams case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 0.25, 0.5, 0.75, and a finished replay.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InterleavedStreamsComeBackInLogOrder()
    {
        var replay = new ReplayRandomSources(Log());
        IRandomSource a = replay.Open(new RandomSequence(RandomPurpose.Combat, 1));
        IRandomSource b = replay.Open(new RandomSequence(RandomPurpose.Doctrine, 2, 3));

        Assert.Equal([0.25, 0.5, 0.75], new[] { a.NextDouble(), b.NextDouble(), a.NextDouble() });
        replay.AssertFinished();
    }

    /// <summary>The log reads purposes, seeds and skipped draws.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the parser against the reference's camelCase names.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The streams of the shared log.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ParseReadsStreamsAndDraws()
    {
        RandomDrawLog log = Log();

        Assert.Equal(new RandomSequence(RandomPurpose.Doctrine, 2, 3), log.Streams[1]);
        Assert.Equal(3, log.Draws.Length);
        RandomDrawLog headOn = RandomDrawLog.Parse("""{"streams":[{"purpose":"headOnContact","seed":null,"skippedDraws":0}],"draws":[]}""");
        Assert.Equal(new RandomSequence(RandomPurpose.HeadOnContact, null), headOn.Streams[0]);
    }

    /// <summary>An unknown purpose or a missing stream is refused.</summary>
    /// <remarks>
    /// <para>Purpose: A damaged log must not load.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A format error for each.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ParseRefusesBadLogs()
    {
        Assert.Throws<FormatException>(() => RandomDrawLog.Parse("""{"streams":[{"purpose":"dice","seed":1}],"draws":[]}"""));
        Assert.Throws<FormatException>(() => RandomDrawLog.Parse("""{"streams":[],"draws":[[0,0.5]]}"""));
        Assert.Throws<FormatException>(() => RandomDrawLog.Parse("""{"streams":[{"purpose":"combat","seed":1}],"draws":[[0]]}"""));
        Assert.Throws<FormatException>(() => RandomDrawLog.Parse("not json"));
    }

    /// <summary>A stream that differs from the recorded one is refused.</summary>
    /// <remarks>
    /// <para>Purpose: A different purpose, seed or skip count is a different draw sequence.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An error that names both streams.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData(RandomPurpose.Doctrine, 1u, 0)]
    [InlineData(RandomPurpose.Combat, 9u, 0)]
    [InlineData(RandomPurpose.Combat, 1u, 2)]
    public void OpenRefusesADifferentStream(RandomPurpose purpose, uint seed, int skipped)
    {
        var replay = new ReplayRandomSources(Log());

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => replay.Open(new RandomSequence(purpose, seed, skipped)));

        Assert.Contains("Combat", error.Message, StringComparison.Ordinal);
        Assert.Contains(purpose.ToString(), error.Message, StringComparison.Ordinal);
    }

    /// <summary>A draw from the wrong stream, a draw past the end and an extra stream are refused.</summary>
    /// <remarks>
    /// <para>Purpose: The global order of draws is part of the log.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An invalid operation for each.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DrawsOutOfOrderAndPastTheEndAreRefused()
    {
        var replay = new ReplayRandomSources(Log());
        replay.Open(new RandomSequence(RandomPurpose.Combat, 1));
        IRandomSource b = replay.Open(new RandomSequence(RandomPurpose.Doctrine, 2, 3));

        Assert.Throws<InvalidOperationException>(() => b.NextDouble());
        Assert.Throws<InvalidOperationException>(() => replay.Open(new RandomSequence(RandomPurpose.Combat, 1)));

        var short1 = new ReplayRandomSources(new RandomDrawLog([new RandomSequence(RandomPurpose.Combat, 1)], []));
        Assert.Throws<InvalidOperationException>(() => short1.Open(new RandomSequence(RandomPurpose.Combat, 1)).NextDouble());
    }

    /// <summary>Leftover streams and draws are reported.</summary>
    /// <remarks>
    /// <para>Purpose: A port that stops early must fail the replay.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An invalid operation until everything is used.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AssertFinishedReportsLeftovers()
    {
        var replay = new ReplayRandomSources(Log());
        Assert.Throws<InvalidOperationException>(replay.AssertFinished);
        IRandomSource a = replay.Open(new RandomSequence(RandomPurpose.Combat, 1));
        replay.Open(new RandomSequence(RandomPurpose.Doctrine, 2, 3));
        Assert.Throws<InvalidOperationException>(replay.AssertFinished);
        a.NextDouble();
        Assert.Throws<InvalidOperationException>(replay.AssertFinished);
    }

    /// <summary>Real sources check the seed against the purpose.</summary>
    /// <remarks>
    /// <para>Purpose: Only the game seed and agreement limits may be unseeded.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Argument errors for each mismatch and a negative skip count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SeededSourcesRefuseTheWrongSeed()
    {
        var sources = new SeededRandomSources();

        Assert.Throws<ArgumentException>(() => sources.Open(new RandomSequence(RandomPurpose.Combat, null)));
        Assert.Throws<ArgumentException>(() => sources.Open(new RandomSequence(RandomPurpose.GameSeed, 1)));
        Assert.Throws<ArgumentException>(() => sources.Open(new RandomSequence(RandomPurpose.Combat, 1, -1)));
        double value = sources.Open(new RandomSequence(RandomPurpose.AgreementLimits, null)).NextDouble();
        Assert.InRange(value, 0.0, 0.999999999);
    }

    /// <summary>Two skipped draws start the stream at its third number.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the skipped draws case with the known values of seed 1.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The third known value, 2265367787 over 2^32.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SkippedDrawsStartTheStreamLater()
    {
        IRandomSource source = new SeededRandomSources().Open(new RandomSequence(RandomPurpose.Combat, 1, 2));

        Assert.Equal(2265367787u, (uint)(source.NextDouble() * 4294967296.0));
    }
}
