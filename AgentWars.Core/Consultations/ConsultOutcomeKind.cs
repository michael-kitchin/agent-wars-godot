namespace AgentWars.Core.Consultations;

/// <summary>How a consultation ended.</summary>
/// <remarks>
/// <para>Purpose: Names the end for the telemetry and the log.</para>
/// <para>When to use: Read from <see cref="ConsultResult"/>.</para>
/// <para>Expected outcome: One value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum ConsultOutcomeKind
{
    /// <summary>The model gave orders that were read and applied.</summary>
    Finished,

    /// <summary>The consultation failed.</summary>
    Failed,

    /// <summary>The token was canceled.</summary>
    Cancelled,

    /// <summary>The consultation ran out of tool rounds or time before the model gave orders.</summary>
    BudgetExceeded,

    /// <summary>The wall-clock budget ran out.</summary>
    WallClock,
}
