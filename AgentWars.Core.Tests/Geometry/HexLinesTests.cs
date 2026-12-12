using AgentWars.Core.Geometry;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Geometry;

/// <summary>Tests distance, straight paths and local coordinates against the reference.</summary>
/// <remarks>
/// <para>Purpose: Proves that <see cref="HexLines"/> answers like h3-js, and gives null on exactly the pairs where h3-js throws. A case with an error code expects null.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All tests pass, with no skipped case.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HexLinesTests
{
    /// <summary>Every recorded <c>gridDistance</c> case matches.</summary>
    /// <remarks>
    /// <para>Purpose: Proves <c>Distance</c>, which returns null where the library returns -1 and h3-js throws.</para>
    /// <para>When to use: Run it after a change to distances.</para>
    /// <para>Expected outcome: The same number, or null for an error case.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DistanceMatches() => GoldenCheck.Run("gridDistance", golden =>
    {
        int? distance = HexLines.Distance(HexCell.Parse(golden.Text(0)), HexCell.Parse(golden.Text(1)));
        int? expected = golden.ErrorCode is null ? golden.Result!.Value.GetInt32() : null;
        return distance == expected ? null : $"got {distance}";
    });

    /// <summary>Every recorded <c>gridPathCells</c> case matches, including the copied pentagon bug.</summary>
    /// <remarks>
    /// <para>Purpose: Proves <c>StraightPath</c>, which uses its own rounding and rebuilds the half-built cell that h3-js returns.</para>
    /// <para>When to use: Run it after a change to paths.</para>
    /// <para>Expected outcome: The same cells in order, or null for an error case.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void StraightPathMatches() => GoldenCheck.Run("gridPathCells", golden =>
    {
        System.Collections.Immutable.ImmutableArray<HexCell>? path = HexLines.StraightPath(HexCell.Parse(golden.Text(0)), HexCell.Parse(golden.Text(1)));
        if (golden.ErrorCode is not null)
        {
            return path is null ? null : $"expected null, got {GoldenCheck.Join(path.Value)}";
        }

        return path is not null && path.Value.Select(cell => cell.ToString()).SequenceEqual(golden.ResultTexts(), StringComparer.Ordinal)
            ? null
            : $"got {(path is null ? "null" : GoldenCheck.Join(path.Value))}";
    });

    /// <summary>Every recorded <c>cellToLocalIj</c> case matches.</summary>
    /// <remarks>
    /// <para>Purpose: Proves <c>ToLocalIj</c>, which returns null on exactly the pairs where h3-js throws.</para>
    /// <para>When to use: Run it after a change to local coordinates.</para>
    /// <para>Expected outcome: The same coordinates, or null for an error case.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LocalIjMatches() => GoldenCheck.Run("cellToLocalIj", golden =>
    {
        LocalIj? local = HexLines.ToLocalIj(HexCell.Parse(golden.Text(0)), HexCell.Parse(golden.Text(1)));
        LocalIj? expected = golden.ErrorCode is null
            ? new LocalIj(golden.Result!.Value.GetProperty("i").GetInt32(), golden.Result!.Value.GetProperty("j").GetInt32())
            : null;
        return local == expected ? null : $"got {local}";
    });

    /// <summary>The path from a pentagon ends early, as in the reference.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the copied h3-js bug on a known case: the distance is 2, and the path has two cells.</para>
    /// <para>When to use: Run it after a change to paths.</para>
    /// <para>Expected outcome: The origin and a half-built cell in base cell 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PathFromAPentagonEndsEarly()
    {
        HexCell origin = HexCell.Parse("81083ffffffffff");
        HexCell destination = HexCell.Parse("81013ffffffffff");

        Assert.Equal(2, HexLines.Distance(origin, destination));
        Assert.Equal(["81083ffffffffff", "81007ffffffffff"], HexLines.StraightPath(origin, destination)!.Value.Select(cell => cell.ToString()));
    }
}
