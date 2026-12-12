namespace HexToy.Logic;

/// <summary>An axial coordinate of one hex on the board.</summary>
/// <remarks>
/// <para>Purpose: Names a hex by its column and row in axial form, so distance and neighbor tests need no geometry.</para>
/// <para>When to use: Everywhere the toy refers to a hex; convert to a position with <see cref="HexLayout"/> only to draw.</para>
/// <para>Expected outcome: An immutable value that compares equal when both parts are equal.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Q">Column in axial coordinates; it grows toward the right.</param>
/// <param name="R">Row in axial coordinates; it grows toward the viewer.</param>
public readonly record struct HexCoordinate(int Q, int R)
{
    /// <summary>Counts the steps between this hex and another.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the hex-grid distance used for neighbor tests and the selection text.</para>
    /// <para>When to use: Whenever two hexes must be compared by closeness.</para>
    /// <para>Expected outcome: Zero for the same hex, one for a neighbor, and so on. It is symmetric.</para>
    /// </remarks>
    /// <exception cref="OverflowException">A coordinate is so large that the calculation overflows an integer.</exception>
    public int DistanceTo(HexCoordinate other)
    {
        checked
        {
            int dq = Q - other.Q;
            int dr = R - other.R;
            return (Math.Abs(dq) + Math.Abs(dr) + Math.Abs(dq + dr)) / 2;
        }
    }

    /// <summary>Tells whether another hex shares an edge with this one.</summary>
    /// <remarks>
    /// <para>Purpose: Defines which hexes the token may step to.</para>
    /// <para>When to use: Before moving a token one step.</para>
    /// <para>Expected outcome: True only when the distance is exactly one.</para>
    /// </remarks>
    /// <exception cref="OverflowException">A coordinate is so large that the calculation overflows an integer.</exception>
    public bool IsNeighborOf(HexCoordinate other) => DistanceTo(other) == 1;
}
