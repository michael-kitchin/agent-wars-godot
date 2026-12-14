namespace AgentWars.Core.Diplomacy;

/// <summary>What a commander decided about an agreement in its last talk.</summary>
/// <remarks>
/// <para>Purpose: Ports the two decisions of the reference. The decision is the commander's own note and no other seat sees it.</para>
/// <para>When to use: In <see cref="SideAgreement.Decision"/>.</para>
/// <para>Expected outcome: One value for each decision.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum AgreementDecision
{
    /// <summary>The commander decided to keep the agreement.</summary>
    /// <remarks>
    /// <para>Purpose: The commander decided to keep the agreement.</para>
    /// <para>When to use: Wherever the value is named.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Keep,

    /// <summary>The commander decided to break the agreement.</summary>
    /// <remarks>
    /// <para>Purpose: The commander decided to break the agreement.</para>
    /// <para>When to use: Wherever the value is named.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Break,
}
