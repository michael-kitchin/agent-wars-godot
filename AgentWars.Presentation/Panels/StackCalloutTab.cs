namespace AgentWars.Presentation.Panels;

/// <summary>A tab of the stack callout.</summary>
/// <remarks>
/// <para>Purpose: Names the two tabs of a callout that has a Transport tab.</para>
/// <para>When to use: With <see cref="TransportTabModel"/> and <see cref="StackCalloutTabMemory"/>.</para>
/// <para>Expected outcome: Two values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum StackCalloutTab
{
    /// <summary>The list of units to select.</summary>
    Select,

    /// <summary>The cargo slots of the ships and air units in the hex.</summary>
    Transport,
}
