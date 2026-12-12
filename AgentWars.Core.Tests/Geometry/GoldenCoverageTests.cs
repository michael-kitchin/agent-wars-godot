using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Geometry;

/// <summary>Checks that every golden file has a test.</summary>
/// <remarks>
/// <para>Purpose: A new golden file in <c>reference/h3</c> would otherwise go unnoticed.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The tested names equal the manifest's 18 names.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class GoldenCoverageTests
{
    /// <summary>The h3-js functions that the geometry tests cover.</summary>
    /// <remarks>
    /// <para>Purpose: The list a new golden file must be added to, together with a test.</para>
    /// <para>When to use: By the coverage test.</para>
    /// <para>Expected outcome: 18 names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] TestedFunctions =
    [
        "cellToBoundary", "cellToCenterChild", "cellToChildren", "cellToLatLng", "cellToLocalIj", "cellToParent",
        "directedEdgeToBoundary", "directedEdgeToCells", "getPentagons", "getRes0Cells", "getResolution", "gridDisk",
        "gridDistance", "gridPathCells", "isPentagon", "isValidCell", "latLngToCell", "originToDirectedEdges",
    ];

    /// <summary>The manifest lists exactly the tested functions.</summary>
    /// <remarks>
    /// <para>Purpose: Fails when a golden file has no test, or a test has no file.</para>
    /// <para>When to use: Run it after adding a golden file.</para>
    /// <para>Expected outcome: The two sets are equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ManifestMatchesTheTestedFunctions() =>
        Assert.Equal(TestedFunctions.Order(StringComparer.Ordinal), H3GoldenFile.ManifestNames().Order(StringComparer.Ordinal));
}
