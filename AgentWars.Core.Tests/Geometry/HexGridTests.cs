using AgentWars.Core.Geometry;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Geometry;

/// <summary>Tests the grid functions against the reference's recorded h3-js answers.</summary>
/// <remarks>
/// <para>Purpose: Proves that each function of <see cref="HexGrid"/> answers like its h3-js counterpart, in the same order. Coordinates agree within 1e-9 degrees, and everything else exactly.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All tests pass, with no skipped case.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HexGridTests
{
    /// <summary>Compares cells to an expected array of text, in order.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by the tests that return arrays of cells.</para>
    /// <para>When to use: In the golden checks below.</para>
    /// <para>Expected outcome: Null on a match, otherwise a message with both lists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="actual">The port's cells.</param>
    /// <param name="golden">The recorded case.</param>
    private static string? SameCells(IEnumerable<object> actual, GoldenCase golden)
    {
        string[] got = [.. actual.Select(item => item.ToString() ?? string.Empty)];
        return got.SequenceEqual(golden.ResultTexts(), StringComparer.Ordinal) ? null : $"got {string.Join(",", got)}";
    }

    /// <summary>The center of every recorded cell matches.</summary>
    /// <remarks>
    /// <para>Purpose: Proves <c>Center</c> against <c>cellToLatLng</c>.</para>
    /// <para>When to use: Run it after a change to coordinates.</para>
    /// <para>Expected outcome: Every center within 1e-9 degrees.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CenterMatches() => GoldenCheck.Run("cellToLatLng", golden =>
        GoldenCheck.SameLatLng(HexGrid.Center(HexCell.Parse(golden.Text(0))), GoldenCheck.ToLatLng(golden.Result!.Value)) ? null : "center differs");

    /// <summary>The boundary of every recorded cell matches.</summary>
    /// <remarks>
    /// <para>Purpose: Proves <c>Boundary</c> against <c>cellToBoundary</c>.</para>
    /// <para>When to use: Run it after a change to boundaries.</para>
    /// <para>Expected outcome: The same vertices in the same order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BoundaryMatches() => GoldenCheck.Run("cellToBoundary", golden =>
        GoldenCheck.SameBoundary(HexGrid.Boundary(HexCell.Parse(golden.Text(0))), golden.Result!.Value) ? null : "boundary differs");

    /// <summary>The cell at every recorded point matches.</summary>
    /// <remarks>
    /// <para>Purpose: Proves <c>CellAt</c> against <c>latLngToCell</c>.</para>
    /// <para>When to use: Run it after a change to lookup by point.</para>
    /// <para>Expected outcome: The same cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CellAtMatches() => GoldenCheck.Run("latLngToCell", golden =>
    {
        HexCell cell = HexGrid.CellAt(new LatLng(golden.Args[0].GetDouble(), golden.Args[1].GetDouble()), golden.Number(2));
        return cell.ToString() == golden.Result!.Value.GetString() ? null : $"got {cell}";
    });

    /// <summary>A coordinate that is not finite, or resolution 16, throws.</summary>
    /// <remarks>
    /// <para>Purpose: h3-js throws there, while the library returns an invalid index.</para>
    /// <para>When to use: Run it after a change to input checks.</para>
    /// <para>Expected outcome: An ArgumentOutOfRangeException for each.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CellAtThrowsForBadInput()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => HexGrid.CellAt(new LatLng(double.NaN, 0), 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => HexGrid.CellAt(new LatLng(0, double.PositiveInfinity), 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => HexGrid.CellAt(new LatLng(0, 0), 16));
        Assert.Throws<ArgumentOutOfRangeException>(() => HexGrid.CellAt(new LatLng(0, 0), -1));
    }

    /// <summary>The parent of every recorded cell matches.</summary>
    /// <remarks>
    /// <para>Purpose: Proves <c>Parent</c> against <c>cellToParent</c>.</para>
    /// <para>When to use: Run it after a change to the hierarchy.</para>
    /// <para>Expected outcome: The same parent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ParentMatches() => GoldenCheck.Run("cellToParent", golden =>
        HexGrid.Parent(HexCell.Parse(golden.Text(0)), golden.Number(1)).ToString() == golden.Result!.Value.GetString() ? null : "parent differs");

    /// <summary>The center child of every recorded cell matches.</summary>
    /// <remarks>
    /// <para>Purpose: Proves <c>CenterChild</c> against <c>cellToCenterChild</c>.</para>
    /// <para>When to use: Run it after a change to the hierarchy.</para>
    /// <para>Expected outcome: The same child.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CenterChildMatches() => GoldenCheck.Run("cellToCenterChild", golden =>
        HexGrid.CenterChild(HexCell.Parse(golden.Text(0)), golden.Number(1)).ToString() == golden.Result!.Value.GetString() ? null : "child differs");

    /// <summary>The children of every recorded cell match, in order.</summary>
    /// <remarks>
    /// <para>Purpose: Proves <c>Children</c> against <c>cellToChildren</c>.</para>
    /// <para>When to use: Run it after a change to the hierarchy.</para>
    /// <para>Expected outcome: The same cells in the same order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ChildrenMatch() => GoldenCheck.Run("cellToChildren", golden =>
        SameCells([.. HexGrid.Children(HexCell.Parse(golden.Text(0)), golden.Number(1)).Select(cell => (object)cell)], golden));

    /// <summary>A parent finer than the cell and a child coarser than it throw.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the resolution checks.</para>
    /// <para>When to use: Run it after a change to input checks.</para>
    /// <para>Expected outcome: An ArgumentOutOfRangeException for each.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HierarchyRejectsBadResolutions()
    {
        HexCell cell = HexCell.Parse("8408005ffffffff");

        Assert.Throws<ArgumentOutOfRangeException>(() => HexGrid.Parent(cell, 5));
        Assert.Throws<ArgumentOutOfRangeException>(() => HexGrid.Children(cell, 3));
        Assert.Throws<ArgumentOutOfRangeException>(() => HexGrid.CenterChild(cell, 16));
        Assert.Throws<ArgumentOutOfRangeException>(() => HexGrid.Disk(cell, -1));
    }

    /// <summary>Every recorded disk matches, including its order around pentagons.</summary>
    /// <remarks>
    /// <para>Purpose: Proves <c>Disk</c> against <c>gridDisk</c>. The library's order differs in 894 of the cases, so this is the test that proves the fix.</para>
    /// <para>When to use: Run it after a change to disks.</para>
    /// <para>Expected outcome: The same cells in the same order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DiskMatchesInOrder() => GoldenCheck.Run("gridDisk", golden =>
        SameCells([.. HexGrid.Disk(HexCell.Parse(golden.Text(0)), golden.Number(1)).Select(cell => (object)cell)], golden));

    /// <summary>The resolution 0 cells match.</summary>
    /// <remarks>
    /// <para>Purpose: Proves <c>ResolutionZeroCells</c> against <c>getRes0Cells</c>.</para>
    /// <para>When to use: Run it after a change to base cells.</para>
    /// <para>Expected outcome: The same 122 cells in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ResolutionZeroCellsMatch() => GoldenCheck.Run("getRes0Cells", golden =>
        SameCells([.. HexGrid.ResolutionZeroCells().Select(cell => (object)cell)], golden));

    /// <summary>The pentagons of each recorded resolution match.</summary>
    /// <remarks>
    /// <para>Purpose: Proves <c>Pentagons</c> against <c>getPentagons</c>.</para>
    /// <para>When to use: Run it after a change to pentagons.</para>
    /// <para>Expected outcome: The same twelve cells in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PentagonsMatch() => GoldenCheck.Run("getPentagons", golden =>
        SameCells([.. HexGrid.Pentagons(golden.Number(0)).Select(cell => (object)cell)], golden));

    /// <summary>The edges from every recorded cell match, with no empty entry for a pentagon.</summary>
    /// <remarks>
    /// <para>Purpose: Proves <c>EdgesFrom</c> against <c>originToDirectedEdges</c>.</para>
    /// <para>When to use: Run it after a change to edges.</para>
    /// <para>Expected outcome: The same edges in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EdgesFromMatch() => GoldenCheck.Run("originToDirectedEdges", golden =>
        SameCells([.. HexGrid.EdgesFrom(HexCell.Parse(golden.Text(0))).Select(edge => (object)edge)], golden));

    /// <summary>The two cells of every recorded edge match.</summary>
    /// <remarks>
    /// <para>Purpose: Proves <c>EdgeCells</c> against <c>directedEdgeToCells</c>.</para>
    /// <para>When to use: Run it after a change to edges.</para>
    /// <para>Expected outcome: The same origin and destination.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EdgeCellsMatch() => GoldenCheck.Run("directedEdgeToCells", golden =>
    {
        (HexCell origin, HexCell destination) = HexGrid.EdgeCells(HexEdge.TryParse(golden.Text(0)) ?? throw new InvalidDataException("bad edge"));
        return SameCells([origin, destination], golden);
    });

    /// <summary>The boundary of every recorded edge matches.</summary>
    /// <remarks>
    /// <para>Purpose: Proves <c>EdgeBoundary</c> against <c>directedEdgeToBoundary</c>.</para>
    /// <para>When to use: Run it after a change to edges.</para>
    /// <para>Expected outcome: The same vertices in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EdgeBoundaryMatches() => GoldenCheck.Run("directedEdgeToBoundary", golden =>
        GoldenCheck.SameBoundary(HexGrid.EdgeBoundary(HexEdge.TryParse(golden.Text(0)) ?? throw new InvalidDataException("bad edge")), golden.Result!.Value) ? null : "boundary differs");
}
