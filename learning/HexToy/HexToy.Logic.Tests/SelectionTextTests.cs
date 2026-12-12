namespace HexToy.Logic.Tests;

/// <summary>Checks the wording contract of <see cref="SelectionText"/>.</summary>
/// <remarks>
/// <para>Purpose: Proves the panel text for no selection, the token's hex and another hex.</para>
/// <para>When to use: Runs with the logic tests.</para>
/// <para>Expected outcome: All cases pass.</para>
/// </remarks>
public sealed class SelectionTextTests
{
    /// <summary>Gives a radius-2 board with the token at the origin.</summary>
    /// <remarks>
    /// <para>Purpose: Shares one starting state across the tests.</para>
    /// <para>When to use: At the start of each test.</para>
    /// <para>Expected outcome: A state with no selection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static BoardState NewState() => BoardState.Create(HexBoard.CreateHexagon(2), new HexCoordinate(0, 0));

    /// <summary>Checks the text when nothing is selected.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the empty-selection wording.</para>
    /// <para>When to use: Runs with the logic tests.</para>
    /// <para>Expected outcome: The fixed sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DescribeWithoutSelectionSaysSo() =>
        Assert.Equal("No hex selected", SelectionText.Describe(NewState()));

    /// <summary>Checks the text for the token's own hex.</summary>
    /// <remarks>
    /// <para>Purpose: Proves distance zero and the token note.</para>
    /// <para>When to use: Runs with the logic tests.</para>
    /// <para>Expected outcome: Three lines ending in the token-here line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DescribeTokenHexSaysTokenIsHere() =>
        Assert.Equal(
            "Hex (0, 0)\nDistance from token: 0\nToken is here",
            SelectionText.Describe(NewState().Select(new HexCoordinate(0, 0))));

    /// <summary>Checks the text for another hex, including a negative coordinate.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the distance and the token-elsewhere note.</para>
    /// <para>When to use: Runs with the logic tests.</para>
    /// <para>Expected outcome: Three lines with the distance from the token.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DescribeOtherHexShowsDistance() =>
        Assert.Equal(
            "Hex (-2, 1)\nDistance from token: 2\nToken is elsewhere",
            SelectionText.Describe(NewState().Select(new HexCoordinate(-2, 1))));
}
