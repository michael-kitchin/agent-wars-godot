using AgentWars.Core.Geometry;
using AgentWars.Core.Units;

namespace AgentWars.Core.Scenarios;

/// <summary>A unit that the opening placement chose.</summary>
/// <remarks>
/// <para>Purpose: Holds the type and the strategic hex before the unit gets an ID and a birth origin.</para>
/// <para>When to use: In the placement result.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Type">The unit type.</param>
/// <param name="Cell">The strategic hex the unit starts on.</param>
public sealed record PlannedUnit(UnitType Type, HexCell Cell);
