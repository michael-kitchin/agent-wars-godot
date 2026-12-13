using AgentWars.Core.Geometry;

namespace AgentWars.Core.Operations;

/// <summary>The one city and method that a candidate search is limited to.</summary>
/// <remarks>
/// <para>Purpose: Ports the <c>only</c> argument of <c>operationCandidatesForSeat</c>: a reply that names a city and a method asks for that row alone.</para>
/// <para>When to use: Set on an <see cref="OperationCandidateRequest"/> when a reply is checked.</para>
/// <para>Expected outcome: A value that is never changed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Objective">The city.</param>
/// <param name="Method">The method.</param>
public sealed record OperationFocus(HexCell Objective, OperationChoiceMethod Method);
