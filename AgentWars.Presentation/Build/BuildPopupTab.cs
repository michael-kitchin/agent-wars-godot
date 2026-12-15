namespace AgentWars.Presentation.Build;

/// <summary>The tab that a popup with both build and hire shows.</summary>
/// <remarks>
/// <para>Purpose: Build or Hire, the two tabs of the popup of a hex that can do both.</para>
/// <para>When to use: In the popup, and in <see cref="BuildPopupTabMemory"/>.</para>
/// <para>Expected outcome: Two values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum BuildPopupTab
{
    /// <summary>The build queue.</summary>
    Build,

    /// <summary>Hiring.</summary>
    Hire,
}
