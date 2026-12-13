namespace AgentWars.Presentation.Surface;

/// <summary>How much the relief of the ground is stretched upward.</summary>
/// <remarks>
/// <para>Purpose: The three settings of the proof's panel. The number behind each is in <see cref="ExaggerationTable"/>.</para>
/// <para>When to use: When choosing how tall the ground is drawn.</para>
/// <para>Expected outcome: Off is the true height, Default is a number for each map size, and High is twice Default.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum ReliefExaggeration
{
    /// <summary>True heights.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the ground as it is, at the map's middle latitude.</para>
    /// <para>When to use: To judge the other settings.</para>
    /// <para>Expected outcome: A factor of 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Off,

    /// <summary>The accepted number for the map.</summary>
    /// <remarks>
    /// <para>Purpose: A relief that reads at a glance without hiding tokens.</para>
    /// <para>When to use: The starting setting.</para>
    /// <para>Expected outcome: The factor from the table.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Default,

    /// <summary>Twice Default.</summary>
    /// <remarks>
    /// <para>Purpose: A stronger relief for maps that need it.</para>
    /// <para>When to use: On request.</para>
    /// <para>Expected outcome: Twice the factor of Default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    High,
}
