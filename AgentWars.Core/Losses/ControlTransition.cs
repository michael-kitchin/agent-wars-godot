using AgentWars.Core.Geometry;
using AgentWars.Core.State;

namespace AgentWars.Core.Losses;

/// <summary>A hex that changed hands.</summary>
/// <remarks>
/// <para>Purpose: What the reference keeps of the control change of a turn for the loss notes.</para>
/// <para>When to use: By the loss notes of a commander.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The hex.</param>
/// <param name="To">Its new controller.</param>
internal sealed record ControlTransition(HexCell Cell, Owner To);
