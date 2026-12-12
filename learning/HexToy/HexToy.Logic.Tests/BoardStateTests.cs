namespace HexToy.Logic.Tests;

/// <summary>Checks the selection and movement contract of <see cref="BoardState"/>.</summary>
/// <remarks>
/// <para>Purpose: Proves the toy's only rules: select on the board, and move one step to a neighbor.</para>
/// <para>When to use: Runs with the logic tests.</para>
/// <para>Expected outcome: All cases pass.</para>
/// </remarks>
public sealed class BoardStateTests
{
    /// <summary>Gives a radius-2 board with the token at the origin.</summary>
    /// <remarks>
    /// <para>Purpose: Shares one starting state across the tests.</para>
    /// <para>When to use: At the start of each test.</para>
    /// <para>Expected outcome: A state with no selection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static BoardState NewState() => BoardState.Create(HexBoard.CreateHexagon(2), new HexCoordinate(0, 0));

    /// <summary>Checks that selecting on the board selects, and off the board or null clears.</summary>
    /// <remarks>
    /// <para>Purpose: Proves selection input is validated against the board.</para>
    /// <para>When to use: Runs with the logic tests.</para>
    /// <para>Expected outcome: Only a hex on the board stays selected.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SelectOffBoardClearsSelection()
    {
        BoardState selected = NewState().Select(new HexCoordinate(1, 1));

        Assert.Equal(new HexCoordinate(1, 1), selected.Selected);
        Assert.Null(selected.Select(new HexCoordinate(5, 5)).Selected);
        Assert.Null(selected.Select(null).Selected);
    }

    /// <summary>Checks that a step to a neighbor moves the token and selects the target.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the happy path of a move.</para>
    /// <para>When to use: Runs with the logic tests.</para>
    /// <para>Expected outcome: The token and the selection are on the neighbor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MoveToNeighborMovesTokenAndSelectsIt()
    {
        BoardState moved = NewState().MoveToken(new HexCoordinate(1, -1));

        Assert.Equal(new HexCoordinate(1, -1), moved.Token);
        Assert.Equal(new HexCoordinate(1, -1), moved.Selected);
    }

    /// <summary>Checks that a distant hex and a step off the board are ignored.</summary>
    /// <remarks>
    /// <para>Purpose: Proves rejected moves return the unchanged state.</para>
    /// <para>When to use: Runs with the logic tests.</para>
    /// <para>Expected outcome: The same state object comes back.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MoveToDistantOrOffBoardHexChangesNothing()
    {
        BoardState atEdge = NewState().MoveToken(new HexCoordinate(1, 0)).MoveToken(new HexCoordinate(2, 0));
        BoardState state = NewState();

        Assert.Same(state, state.MoveToken(new HexCoordinate(2, 0)));
        Assert.Same(atEdge, atEdge.MoveToken(new HexCoordinate(3, 0)));
    }

    /// <summary>Checks that a token placed off the board is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a state can't start invalid.</para>
    /// <para>When to use: Runs with the logic tests.</para>
    /// <para>Expected outcome: An <see cref="ArgumentException"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CreateWithTokenOffBoardThrows() =>
        Assert.Throws<ArgumentException>(() => BoardState.Create(HexBoard.CreateHexagon(1), new HexCoordinate(2, 0)));
}
