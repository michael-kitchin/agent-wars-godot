namespace AgentWars.Core.Orders;

/// <summary>An order to move one unit one cell. A stand-in for the real rules' orders.</summary>
/// <remarks>
/// <para>Purpose: The only order the stub game has.</para>
/// <para>When to use: Inside an <see cref="OrderEnvelope"/> or a ready request.</para>
/// <para>Expected outcome: An immutable value. It is checked by <see cref="OrderGuards"/> before it is used.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="UnitId">The unit to move.</param>
/// <param name="ToCell">The cell to move it to, exactly one cell away.</param>
public sealed record MoveOrder(string UnitId, int ToCell);
