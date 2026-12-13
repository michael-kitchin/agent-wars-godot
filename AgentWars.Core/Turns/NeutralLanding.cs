using AgentWars.Core.Geometry;

namespace AgentWars.Core.Turns;

/// <summary>One hex where Neutral's cargo may land.</summary>
/// <remarks>
/// <para>Purpose: A landing that a seat's unit holds is used only when no empty landing has a route.</para>
/// <para>When to use: In the list that <see cref="NeutralTransports"/> builds once before the first ship.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The landing hex.</param>
/// <param name="IsOccupied">Whether a unit of any seat stands there. Neutral's own units do not count.</param>
internal readonly record struct NeutralLanding(HexCell Cell, bool IsOccupied);
