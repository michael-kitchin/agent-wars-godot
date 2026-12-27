using AgentWars.Presentation.Surface;

namespace AgentWars.Godot.Terrain;

/// <summary>Moves the pieces that are lifting or dropping.</summary>
/// <remarks>
/// <para>Purpose: A selected pieces lifts a little and drops when it is deselected. This keeps only the pieces that are moving and updates only those each frame, with the curve of <see cref="SelectionMotion"/>.</para>
/// <para>When to use: One for a <see cref="UnitLayer"/>. It gives a piece a new target when the selection changes, and advances the moving ones each frame.</para>
/// <para>Expected outcome: A piece's <see cref="UnitPiece.Lift"/> reaches 0.6 or 0 and then costs nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class StackLifts
{
    /// <summary>One piece on its way up or down.</summary>
    /// <param name="Piece">The piece.</param>
    /// <param name="From">The lift when the selection changed.</param>
    /// <param name="Selected">Whether the piece is heading up.</param>
    /// <param name="Since">The seconds since the change.</param>
    private record struct Move(UnitPiece Stack, float From, bool Selected, double Since);

    /// <summary>The pieces that are moving.</summary>
    private readonly List<Move> _moving = [];

    /// <summary>Whether any piece is moving.</summary>
    public bool IsMoving => _moving.Count > 0;

    /// <summary>Gives a piece a new target.</summary>
    /// <remarks>
    /// <para>Purpose: A change in the middle of a move starts from the piece's current lift, so nothing jumps.</para>
    /// <para>When to use: For each piece whenever the selection is applied.</para>
    /// <para>Expected outcome: Nothing happens when the target is unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="piece">The piece.</param>
    /// <param name="selected">Whether it holds a selected unit.</param>
    public void Retarget(UnitPiece stack, bool selected)
    {
        if (stack.LiftSelected == selected)
        {
            return;
        }

        stack.LiftSelected = selected;
        var move = new Move(stack, stack.Lift, selected, 0.0);
        int index = _moving.FindIndex(existing => existing.Stack == stack);
        if (index >= 0)
        {
            _moving[index] = move;
        }
        else
        {
            _moving.Add(move);
        }
    }

    /// <summary>Puts a piece back to rest, as when its node is reused for another hex.</summary>
    /// <remarks>
    /// <para>Purpose: A reused node must not carry another piece's lift.</para>
    /// <para>When to use: When a node takes a new hex.</para>
    /// <para>Expected outcome: The piece has no lift and no move.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="piece">The piece.</param>
    public void Reset(UnitPiece stack)
    {
        stack.LiftSelected = false;
        stack.Lift = 0f;
        _moving.RemoveAll(existing => existing.Stack == stack);
    }

    /// <summary>Advances the moving pieces.</summary>
    /// <remarks>
    /// <para>Purpose: Sets each moving piece's lift from the curve and tells the caller to place it.</para>
    /// <para>When to use: Each frame while <see cref="IsMoving"/>.</para>
    /// <para>Expected outcome: Finished moves are dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    /// <param name="place">Puts a piece at its new lift.</param>
    public void Advance(double delta, Action<UnitPiece> place)
    {
        for (int index = _moving.Count - 1; index >= 0; index--)
        {
            Move move = _moving[index];
            double since = move.Since + (Chrome.MotionSetting.Reduced ? SelectionMotion.LiftSeconds : delta);
            move.Stack.Lift = (float)SelectionMotion.LiftHeight(move.From, move.Selected, since);
            place(move.Stack);
            if (since >= SelectionMotion.LiftSeconds)
            {
                _moving.RemoveAt(index);
            }
            else
            {
                _moving[index] = move with { Since = since };
            }
        }
    }
}
