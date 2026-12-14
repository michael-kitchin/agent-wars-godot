namespace AgentWars.Core.Diplomacy;

/// <summary>How a commander regards another side.</summary>
/// <remarks>
/// <para>Purpose: Ports the five stances of the reference, from worst to best, which prompts and tables rely on.</para>
/// <para>When to use: In <see cref="SideStance"/>.</para>
/// <para>Expected outcome: One value for each stance.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum Stance
{
    /// <summary>Ready to fight.</summary>
    /// <remarks>
    /// <para>Purpose: Ready to fight.</para>
    /// <para>When to use: Wherever the value is named.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Hostile,

    /// <summary>Careful and suspicious.</summary>
    /// <remarks>
    /// <para>Purpose: Careful and suspicious.</para>
    /// <para>When to use: Wherever the value is named.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Wary,

    /// <summary>Neither friend nor foe.</summary>
    /// <remarks>
    /// <para>Purpose: Neither friend nor foe.</para>
    /// <para>When to use: Wherever the value is named.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Neutral,

    /// <summary>Friendly in manner.</summary>
    /// <remarks>
    /// <para>Purpose: Friendly in manner.</para>
    /// <para>When to use: Wherever the value is named.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Cordial,

    /// <summary>A friend.</summary>
    /// <remarks>
    /// <para>Purpose: A friend.</para>
    /// <para>When to use: Wherever the value is named.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Friendly,
}
