using AgentWars.Core.Geometry;
using AgentWars.Core.State;

namespace AgentWars.Core.Production;

/// <summary>A hex that changed controller.</summary>
/// <remarks>
/// <para>Purpose: Records the old and the new controller of a hex, so that reports and tests can show what changed.</para>
/// <para>When to use: In the result of the control resolution.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The strategic hex.</param>
/// <param name="From">The controller before, or null when nobody controlled the hex.</param>
/// <param name="To">The controller after.</param>
public readonly record struct ControlChange(HexCell Cell, Owner? From, Owner To);
