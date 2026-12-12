using AgentWars.Core.Geometry;

namespace AgentWars.Core.Tests.Support;

/// <summary>Pairs of cells that H3 cannot measure, for the tests of the search.</summary>
/// <remarks>
/// <para>Purpose: The range tests and the cache tests need the same kind of pairs.</para>
/// <para>When to use: In tests of <see cref="HexRange"/> and its cache.</para>
/// <para>Expected outcome: The same pairs on every run.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class UnmeasurablePairs
{
    /// <summary>Picks pairs of cells that H3 cannot measure, from the recorded <c>gridDistance</c> errors.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the tests real far-apart pairs, in a fixed order.</para>
    /// <para>When to use: When a test needs pairs that only the search can answer.</para>
    /// <para>Expected outcome: Up to <paramref name="count"/> pairs, spread through the file.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="count">How many pairs to return.</param>
    public static List<(HexCell Origin, HexCell Destination)> Take(int count)
    {
        List<(HexCell, HexCell)> all = [.. H3GoldenFile.Read("gridDistance")
            .Where(golden => golden.ErrorCode is not null)
            .Select(golden => (HexCell.Parse(golden.Text(0)), HexCell.Parse(golden.Text(1))))];
        int stride = Math.Max(1, all.Count / count);
        return [.. all.Where((_, index) => index % stride == 0).Take(count)];
    }
}
