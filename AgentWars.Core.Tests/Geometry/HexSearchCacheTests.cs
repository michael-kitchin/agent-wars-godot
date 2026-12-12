using AgentWars.Core.Geometry;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Geometry;

/// <summary>Tests the search cache and its eviction.</summary>
/// <remarks>
/// <para>Purpose: Proves that answers stay right when searches are dropped, and that threads sharing one cache get the same answers as one thread.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HexSearchCacheTests
{
    /// <summary>Picks pairs of cells that H3 cannot measure, spread through the recorded file.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the tests far-apart pairs in a fixed order.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Up to <paramref name="count"/> pairs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="count">How many pairs to return.</param>
    private static List<(HexCell Origin, HexCell Destination)> Pairs(int count)
    {
        List<(HexCell, HexCell)> all = [.. H3GoldenFile.Read("gridDistance")
            .Where(golden => golden.ErrorCode is not null)
            .Select(golden => (HexCell.Parse(golden.Text(0)), HexCell.Parse(golden.Text(1))))];
        int stride = Math.Max(1, all.Count / count);
        return [.. all.Where((_, index) => index % stride == 0).Take(count)];
    }

    /// <summary>Answers do not change when the limits are smaller than one search.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that an evicted search is simply started again.</para>
    /// <para>When to use: Run it after a change to the cache.</para>
    /// <para>Expected outcome: The same distances as an unlimited cache, and one origin held at the end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TinyLimitsKeepAnswersRight()
    {
        List<(HexCell Origin, HexCell Destination)> pairs = Pairs(60);
        var unlimited = new HexSearchCache(int.MaxValue, int.MaxValue);
        var tiny = new HexSearchCache(1, 1);

        foreach ((HexCell origin, HexCell destination) in pairs.Concat(pairs))
        {
            Assert.Equal(unlimited.Distance(origin, destination), tiny.Distance(origin, destination));
        }

        Assert.Equal(1, tiny.OriginCount);
    }

    /// <summary>Answers do not change when the limits hold a few searches.</summary>
    /// <remarks>
    /// <para>Purpose: Proves eviction by origin count and by cell count.</para>
    /// <para>When to use: Run it after a change to the cache.</para>
    /// <para>Expected outcome: The same distances and paths as an unlimited cache, with at most three origins held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SmallLimitsKeepAnswersRight()
    {
        List<(HexCell Origin, HexCell Destination)> pairs = Pairs(60);
        var unlimited = new HexSearchCache(int.MaxValue, int.MaxValue);
        var small = new HexSearchCache(3, 30_000);

        foreach ((HexCell origin, HexCell destination) in pairs.Concat(pairs))
        {
            Assert.Equal(unlimited.Distance(origin, destination), small.Distance(origin, destination));
            Assert.Equal(unlimited.Path(origin, destination), small.Path(origin, destination));
            Assert.True(small.OriginCount <= 3);
        }
    }

    /// <summary>Several threads on one cache get the answers of one thread.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that the search and cache locks keep answers right under contention, even while searches are dropped.</para>
    /// <para>When to use: Run it after a change to the cache or the search.</para>
    /// <para>Expected outcome: Every thread's distances equal the single-thread ones.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThreadsGetTheSameAnswersAsOne()
    {
        List<(HexCell Origin, HexCell Destination)> pairs = Pairs(80);
        var single = new HexSearchCache(int.MaxValue, int.MaxValue);
        int?[] expected = [.. pairs.Select(pair => single.Distance(pair.Origin, pair.Destination))];
        var shared = new HexSearchCache(4, 40_000);
        var actual = new int?[pairs.Count * 4];

        Parallel.For(0, actual.Length, index =>
        {
            (HexCell origin, HexCell destination) = pairs[index % pairs.Count];
            actual[index] = shared.Distance(origin, destination);
        });

        for (int index = 0; index < actual.Length; index++)
        {
            Assert.Equal(expected[index % pairs.Count], actual[index]);
        }
    }
}
