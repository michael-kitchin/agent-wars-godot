using AgentWars.Core.Units;

namespace AgentWars.Core.Operations;

/// <summary>The operation that a carried unit belongs to.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>OperationCargo</c>. A unit aboard a carrier of an operation is under that operation's orders, not the commander's.</para>
/// <para>When to use: Made by <see cref="OperationForce.CarryingUnit"/> and read by the tools that list units.</para>
/// <para>Expected outcome: A value that is never changed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="OperationId">The operation's id.</param>
/// <param name="Method">How the operation moves its force.</param>
/// <param name="Carrier">The carrier the unit is aboard.</param>
public sealed record OperationCargo(string OperationId, OperationMethod Method, UnitId Carrier);
