namespace AgentWars.Core.Diplomacy;

/// <summary>Which pairs of sides may exchange messages.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's message mode, which the talk stage and the prompts read.</para>
/// <para>When to use: Through <see cref="SideMessageModes"/>.</para>
/// <para>Expected outcome: One value for each mode.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum SideMessageMode
{
    /// <summary>Every pair of sides may exchange messages.</summary>
    /// <remarks>
    /// <para>Purpose: Every pair of sides may exchange messages.</para>
    /// <para>When to use: Wherever the value is named.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    All,

    /// <summary>Only pairs with a human that is still in the match may exchange messages.</summary>
    /// <remarks>
    /// <para>Purpose: Only pairs with a human that is still in the match may exchange messages.</para>
    /// <para>When to use: Wherever the value is named.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    HumanOnly,

    /// <summary>No pair may exchange messages.</summary>
    /// <remarks>
    /// <para>Purpose: No pair may exchange messages.</para>
    /// <para>When to use: Wherever the value is named.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Off,
}
