using AgentWars.Core.Geometry;

namespace AgentWars.Core.Tests.Support;

/// <summary>Runs a golden file against a check and reports the first mismatches.</summary>
/// <remarks>
/// <para>Purpose: Walks every case of a function without stopping at the first failure, so one run shows the pattern of a bug.</para>
/// <para>When to use: Call <see cref="Run"/> from a golden test, with a function that returns null for a match and a message otherwise.</para>
/// <para>Expected outcome: The test fails with the first five mismatches and the number of cases that were wrong.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class GoldenCheck
{
    /// <summary>The most mismatches to print.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a failure message short.</para>
    /// <para>When to use: By <see cref="Run"/>.</para>
    /// <para>Expected outcome: 5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int MaxShown = 5;

    /// <summary>The tolerance for coordinates, in degrees.</summary>
    /// <remarks>
    /// <para>Purpose: pocketken.H3 and h3-js differ in the last digits of a coordinate.</para>
    /// <para>When to use: By <see cref="SameLatLng"/>.</para>
    /// <para>Expected outcome: 1e-9.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double Tolerance = 1e-9;

    /// <summary>Checks every case of a golden file.</summary>
    /// <remarks>
    /// <para>Purpose: Collects the mismatches of one function.</para>
    /// <para>When to use: In a golden test.</para>
    /// <para>Expected outcome: Passes only when every case matched.</para>
    /// </remarks>
    /// <param name="function">The h3-js function name.</param>
    /// <param name="check">Returns null when the port matched the case, and a message otherwise.</param>
    /// <exception cref="Xunit.Sdk.XunitException">At least one case did not match.</exception>
    public static void Run(string function, Func<GoldenCase, string?> check)
    {
        IReadOnlyList<GoldenCase> cases = H3GoldenFile.Read(function);
        List<string> shown = [];
        int wrong = 0;
        foreach (GoldenCase golden in cases)
        {
            string? problem = check(golden);
            if (problem is null)
            {
                continue;
            }

            wrong++;
            if (shown.Count < MaxShown)
            {
                shown.Add($"{golden.Args}: {problem}");
            }
        }

        Assert.True(wrong == 0, $"{function}: {wrong} of {cases.Count} cases differ. First: {string.Join(" | ", shown)}");
    }

    /// <summary>Reads a <c>[lat, lng]</c> pair from the answer.</summary>
    /// <remarks>
    /// <para>Purpose: Coordinates are stored as two-number arrays.</para>
    /// <para>When to use: When the answer or a part of it is a coordinate.</para>
    /// <para>Expected outcome: The point.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pair">The JSON array.</param>
    public static LatLng ToLatLng(System.Text.Json.JsonElement pair) => new(pair[0].GetDouble(), pair[1].GetDouble());

    /// <summary>Tells whether two points agree within the tolerance.</summary>
    /// <remarks>
    /// <para>Purpose: Compares coordinates in the way the golden README asks.</para>
    /// <para>When to use: For centers and boundary vertices.</para>
    /// <para>Expected outcome: True when both numbers are within 1e-9 degrees.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="actual">The port's point.</param>
    /// <param name="expected">The reference's point.</param>
    public static bool SameLatLng(LatLng actual, LatLng expected) =>
        Math.Abs(actual.Latitude - expected.Latitude) <= Tolerance && Math.Abs(actual.Longitude - expected.Longitude) <= Tolerance;

    /// <summary>Compares a list of points with an answer that is an array of pairs.</summary>
    /// <remarks>
    /// <para>Purpose: Boundaries are arrays of pairs.</para>
    /// <para>When to use: For <c>cellToBoundary</c> and <c>directedEdgeToBoundary</c>.</para>
    /// <para>Expected outcome: True when the lengths match and every vertex is within the tolerance, in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="actual">The port's vertices.</param>
    /// <param name="expected">The reference's array.</param>
    public static bool SameBoundary(IReadOnlyList<LatLng> actual, System.Text.Json.JsonElement expected) =>
        actual.Count == expected.GetArrayLength()
        && actual.Select((point, index) => SameLatLng(point, ToLatLng(expected[index]))).All(same => same);

    /// <summary>Joins cells as text for a message.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a mismatch message readable.</para>
    /// <para>When to use: When an array of cells differs.</para>
    /// <para>Expected outcome: Cells separated by commas.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The cells.</param>
    public static string Join(IEnumerable<HexCell> cells) => string.Join(",", cells);
}
