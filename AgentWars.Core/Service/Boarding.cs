using AgentWars.Core.Geometry;
using AgentWars.Core.Units;

namespace AgentWars.Core.Service;

/// <summary>Where a land unit boarded its present carrier.</summary>
/// <remarks>
/// <para>Purpose: Bookkeeping for the count of units that a carrier has landed. It is never shown.</para>
/// <para>When to use: On the <see cref="ServiceRecord"/> of a unit that is aboard.</para>
/// <para>Expected outcome: A value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Carrier">The carrier.</param>
/// <param name="Cell">The hex where the unit boarded.</param>
public readonly record struct Boarding(UnitId Carrier, HexCell Cell);
