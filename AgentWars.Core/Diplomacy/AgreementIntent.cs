namespace AgentWars.Core.Diplomacy;

/// <summary>What a commander privately intends to do with an agreement.</summary>
/// <remarks>
/// <para>Purpose: Ports the three intents of the reference. The intent is the commander's own note and no other seat sees it.</para>
/// <para>When to use: In <see cref="SideAgreement.Intent"/>.</para>
/// <para>Expected outcome: One value for each intent.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum AgreementIntent
{
    /// <summary>The commander means to keep it.</summary>
    /// <remarks>
    /// <para>Purpose: The commander means to keep it.</para>
    /// <para>When to use: Wherever the value is named.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Keep,

    /// <summary>The commander keeps it while it pays.</summary>
    /// <remarks>
    /// <para>Purpose: The commander keeps it while it pays.</para>
    /// <para>When to use: Wherever the value is named.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Opportunistic,

    /// <summary>The commander means to break it.</summary>
    /// <remarks>
    /// <para>Purpose: The commander means to break it.</para>
    /// <para>When to use: Wherever the value is named.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    PlanToBreak,
}
