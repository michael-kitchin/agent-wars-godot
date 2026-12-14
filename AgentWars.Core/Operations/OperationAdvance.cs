namespace AgentWars.Core.Operations;

/// <summary>Steps and cancels an operation of either method.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>operationAdvance.ts</c>: an air operation goes to the air rules and every other operation to the sea rules.</para>
/// <para>When to use: By the turn flow and by a commander's cancel.</para>
/// <para>Expected outcome: Static helpers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class OperationAdvance
{
    /// <summary>Advances an operation by one step.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>advanceOperation</c>.</para>
    /// <para>When to use: Once for each stored operation, each turn.</para>
    /// <para>Expected outcome: The next stage and the actions.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="operation">The operation.</param>
    /// <param name="facts">The facts of the step.</param>
    public static OperationStep Advance(Operation operation, OperationFacts facts)
    {
        ArgumentNullException.ThrowIfNull(operation);
        return operation.Method == OperationMethod.Air ? AirOperationAdvance.Advance(operation, facts) : SeaOperationAdvance.Advance(operation, facts);
    }

    /// <summary>Cancels an operation of either method.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>cancelOperation</c>.</para>
    /// <para>When to use: When a reply cancels an operation.</para>
    /// <para>Expected outcome: The step that ends or turns it back.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="operation">The operation.</param>
    /// <param name="facts">The facts of the step.</param>
    public static OperationStep Cancel(Operation operation, OperationFacts facts)
    {
        ArgumentNullException.ThrowIfNull(operation);
        return operation.Method == OperationMethod.Air ? AirOperationAdvance.Cancel(operation, facts) : SeaOperationAdvance.Cancel(operation, facts);
    }
}
