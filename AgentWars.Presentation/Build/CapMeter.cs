namespace AgentWars.Presentation.Build;

/// <summary>One unit type's fielded count against its cap.</summary>
/// <remarks>
/// <para>Purpose: Feeds the Build tab's meters.</para>
/// <para>When to use: In <see cref="BuildTabSummary.Caps"/>.</para>
/// <para>Expected outcome: An immutable value. A full meter shows in the warning color.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Label">The short name, such as Inf.</param>
/// <param name="Fielded">The units fielded, leaving mercenaries out.</param>
/// <param name="Cap">The cap of the match's size.</param>
public sealed record CapMeter(string Label, int Fielded, int Cap)
{
    /// <summary>Whether the seat has reached the cap.</summary>
    /// <remarks>
    /// <para>Purpose: Drives the warning color.</para>
    /// <para>When to use: When a meter is drawn.</para>
    /// <para>Expected outcome: True when fielded is at or over the cap.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsFull => Fielded >= Cap;
}
