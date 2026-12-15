namespace AgentWars.Presentation.Panels;

/// <summary>Which chime to play.</summary>
/// <remarks>
/// <para>Purpose: Names the two sounds of the client.</para>
/// <para>When to use: Returned by <see cref="ReadyChime"/>.</para>
/// <para>Expected outcome: One value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum ChimeKind
{
    /// <summary>The single chime.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the player that Ready is usable again.</para>
    /// <para>When to use: When Ready becomes usable.</para>
    /// <para>Expected outcome: One soft tone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Ready,

    /// <summary>The double chime.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the player that the match is over.</para>
    /// <para>When to use: Once, when the match's result is first shown.</para>
    /// <para>Expected outcome: The tone twice, the second a fourth higher.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    MatchOver,
}
