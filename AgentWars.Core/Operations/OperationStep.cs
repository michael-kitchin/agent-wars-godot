using System.Collections.Immutable;
using AgentWars.Core.Units;

namespace AgentWars.Core.Operations;

/// <summary>What one step of an operation returns.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>OperationStep</c>: the operation as it goes on, the actions to apply, the units set free, the outcome and the reason.</para>
/// <para>When to use: Returned by <see cref="OperationAdvance"/>.</para>
/// <para>Expected outcome: A record. <see cref="Next"/> is null when the operation has ended.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Next">The operation after the step, or null.</param>
/// <param name="Actions">The changes to apply, in order.</param>
/// <param name="ReleasedIds">The units that left the operation because they were given another order.</param>
/// <param name="Outcome">How the step left the operation.</param>
/// <param name="Reason">A short name of why.</param>
public sealed record OperationStep(Operation? Next, ImmutableArray<OperationAction> Actions, ImmutableArray<UnitId> ReleasedIds, OperationOutcome Outcome, string Reason);
