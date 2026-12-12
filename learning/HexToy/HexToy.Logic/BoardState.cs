namespace HexToy.Logic;

/// <summary>The toy's whole game state: the board, the token and the selected hex.</summary>
/// <remarks>
/// <para>Purpose: Holds everything the display shows, with no engine types, so the rules can be tested on their own. Each change returns a new state.</para>
/// <para>When to use: Create one with <see cref="Create"/>, then replace it with the result of each change.</para>
/// <para>Expected outcome: An immutable value whose token is always on the board.</para>
/// </remarks>
public sealed record BoardState
{
    /// <summary>The board the token and selection live on.</summary>
    public required HexBoard Board { get; init; }

    /// <summary>The hex the single token stands on.</summary>
    public required HexCoordinate Token { get; init; }

    /// <summary>The hex the player selected, or null when none is selected.</summary>
    public HexCoordinate? Selected { get; init; }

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

        return new BoardState { Board = board, Token = token };
    }

    /// <summary>Selects a hex, or clears the selection.</summary>
    /// <remarks>
    /// <para>Purpose: Applies a click on the board to the state.</para>
    /// <para>When to use: On a left click, with the hex under the pointer or null when nothing was hit.</para>
    /// <para>Expected outcome: A new state with the hex selected, or with no selection when the hex is null or off the board.</para>
    /// </remarks>
    public BoardState Select(HexCoordinate? hex) =>
        this with { Selected = hex is { } chosen && Board.Contains(chosen) ? chosen : null };

    /// <summary>Moves the token one step to a neighboring hex.</summary>
    /// <remarks>
    /// <para>Purpose: Applies a move request, accepting only the one rule of the toy: one step, staying on the board.</para>
    /// <para>When to use: On a right click, with the hex under the pointer.</para>
    /// <para>Expected outcome: A new state with the token and the selection on the target, or this same state when the target is off the board or not adjacent.</para>
    /// </remarks>
    public BoardState MoveToken(HexCoordinate target) =>
        Board.Contains(target) && Token.IsNeighborOf(target)
            ? this with { Token = target, Selected = target }
            : this;
}
