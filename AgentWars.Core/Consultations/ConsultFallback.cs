namespace AgentWars.Core.Consultations;

/// <summary>A way a consultation recovered that the client does not see.</summary>
/// <remarks>
/// <para>Purpose: Names the consultation's own fallbacks for the telemetry.</para>
/// <para>When to use: Recorded by <see cref="ConsultTelemetry"/>.</para>
/// <para>Expected outcome: One value for each use.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum ConsultFallback
{
    /// <summary>The model returned no tool call and no text, and the round was repeated.</summary>
    MalformedCompletion,

    /// <summary>The reply was not readable, and one repair was asked for.</summary>
    ParseRepair,

    /// <summary>The tool rounds ran out, and one last round was asked for with no tools.</summary>
    FinalOrdersRound,
}
