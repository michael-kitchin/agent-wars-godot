namespace HexToy.Logic.Tests;

/// <summary>Checks the shape and membership contract of <see cref="HexBoard"/>.</summary>
/// <remarks>
/// <para>Purpose: Proves the board holds the right hexes in the documented order.</para>
/// <para>When to use: Runs with the logic tests.</para>
/// <para>Expected outcome: All cases pass.</para>
/// </remarks>
public sealed class HexBoardTests
{
    /// <summary>Checks the hex count, the ordering and membership of a radius-3 board.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the toy's board has 37 hexes ordered by Q then R.</para>
    /// <para>When to use: Runs with the logic tests.</para>
    /// <para>Expected outcome: 37 distinct hexes, ordered, with the edge inside and the next ring outside.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RadiusThreeHasThirtySevenOrderedHexes()
    {
        var board = HexBoard.CreateHexagon(3);

        Assert.Equal(37, board.Hexes.Length);
        Assert.Equal(37, board.Hexes.Distinct().Count());
        Assert.Equal(board.Hexes.OrderBy(hex => hex.Q).ThenBy(hex => hex.R), board.Hexes);
        Assert.True(board.Contains(new HexCoordinate(3, -3)));
        Assert.False(board.Contains(new HexCoordinate(4, -3)));
    }

    /// <summary>Checks that a negative radius is rejected and zero gives one hex.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the radius guard and the smallest board.</para>
    /// <para>When to use: Runs with the logic tests.</para>
    /// <para>Expected outcome: A negative radius throws, and radius zero is the origin alone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NegativeRadiusThrowsAndZeroIsTheOrigin()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => HexBoard.CreateHexagon(-1));
        Assert.Equal([new HexCoordinate(0, 0)], HexBoard.CreateHexagon(0).Hexes);
    }
}
