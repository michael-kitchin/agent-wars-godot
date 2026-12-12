namespace HexToy.Logic;

/// <summary>The toy's whole game state: the board, the token and the selected hex.</summary>
/// <remarks>
/// <para>Purpose: Holds everything the display shows, with no engine types, so the rules can be tested on their own. Each change returns a new state.</para>
/// <para>When to use: Create one with <see cref="Create"/>, then replace it with the result of each change.</para>
/// <para>Expected outcome: An immutable value whose token is always on the board.</para>
/// </remarks>
public sealed record BoardState
{
    /// <summary>Builds a state from parts that have already been checked.</summary>
    /// <remarks>
    /// <para>Purpose: Is private, so <see cref="Create"/> is the only way in and its check cannot be skipped.</para>
    /// <para>When to use: Only from <see cref="Create"/>.</para>
    /// <para>Expected outcome: A state with no selection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private BoardState(HexBoard board, HexCoordinate token)
    {
        Board = board;
        Token = token;
    }

    /// <summary>The board the token and selection live on.</summary>
    /// <remarks>
    /// <para>Purpose: Decides which hexes can be selected or entered.</para>
    /// <para>When to use: To check a hex, or to read the board's shape.</para>
    /// <para>Expected outcome: The same board through every change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HexBoard Board { get; }

    /// <summary>The hex the single token stands on.</summary>
    /// <remarks>
    /// <para>Purpose: Says where the token is drawn and where it may step from.</para>
    /// <para>When to use: Read it to show the token; change it with <see cref="MoveToken"/>.</para>
    /// <para>Expected outcome: Always a hex of the board.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HexCoordinate Token { get; private init; }

    /// <summary>The hex the player selected, or null when none is selected.</summary>
    /// <remarks>
    /// <para>Purpose: Says which hex to highlight and describe.</para>
    /// <para>When to use: Read it to show the selection; change it with <see cref="Select"/>.</para>
    /// <para>Expected outcome: Null or a hex of the board.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HexCoordinate? Selected { get; private init; }

    /// <summary>Creates a state with the token placed and nothing selected.</summary>
    /// <remarks>
    /// <para>Purpose: The only way to build a state, so the token can never start off the board.</para>
    /// <para>When to use: Once at startup.</para>
    /// <para>Expected outcome: A state with no selection.</para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">The board is null.</exception>
    /// <exception cref="ArgumentException">The token is not on the board.</exception>
    public static BoardState Create(HexBoard board, HexCoordinate token)
    {
        ArgumentNullException.ThrowIfNull(board);
        if (!board.Contains(token))
        {
            throw new ArgumentException($"The token hex ({token.Q}, {token.R}) is not on the board.", nameof(token));
        }

        return new BoardState(board, token);
    }

    /// <summary>Selects a hex, or clears the selection.</summary>
    /// <remarks>
    /// <para>Purpose: Applies a click on the board to the state.</para>
    /// <para>When to use: On a left click, with the hex under the pointer or null when nothing was hit.</para>
    /// <para>Expected outcome: A new state with the hex selected, or with no selection when the hex is null or off the board.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BoardState Select(HexCoordinate? hex) =>
        this with { Selected = hex is { } chosen && Board.Contains(chosen) ? chosen : null };

    /// <summary>Moves the token one step to a neighboring hex.</summary>
    /// <remarks>
    /// <para>Purpose: Applies a move request, accepting only the one rule of the toy: one step, staying on the board.</para>
    /// <para>When to use: On a right click, with the hex under the pointer.</para>
    /// <para>Expected outcome: A new state with the token and the selection on the target, or this same state when the target is off the board or not adjacent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BoardState MoveToken(HexCoordinate target) =>
        Board.Contains(target) && Token.IsNeighborOf(target)
            ? this with { Token = target, Selected = target }
            : this;
}
