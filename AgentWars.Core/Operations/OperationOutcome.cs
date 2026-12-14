namespace AgentWars.Core.Operations;

/// <summary>How a step left an operation.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>OperationOutcome</c>.</para>
/// <para>When to use: In an <see cref="OperationStep"/>.</para>
/// <para>Expected outcome: One of four values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum OperationOutcome
{
    /// <summary>The operation goes on.</summary>
    Running,

    /// <summary>The objective is held.</summary>
    Completed,

    /// <summary>The force or its carriers are gone.</summary>
    Lost,

    /// <summary>The operation was given up with its force still alive.</summary>
    Abandoned,
}
