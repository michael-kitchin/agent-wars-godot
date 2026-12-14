namespace AgentWars.Core.Diplomacy;

/// <summary>The stored status of an agreement.</summary>
/// <remarks>
/// <para>Purpose: Ports the five statuses of the reference.</para>
/// <para>When to use: In <see cref="SideAgreement.Status"/>.</para>
/// <para>Expected outcome: One value for each status.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum AgreementStatus
{
    /// <summary>Offered and not yet in force.</summary>
    /// <remarks>
    /// <para>Purpose: Offered and not yet in force.</para>
    /// <para>When to use: Wherever the value is named.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Proposed,

    /// <summary>In force.</summary>
    /// <remarks>
    /// <para>Purpose: In force.</para>
    /// <para>When to use: Wherever the value is named.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Active,

    /// <summary>Closed without blame.</summary>
    /// <remarks>
    /// <para>Purpose: Closed without blame.</para>
    /// <para>When to use: Wherever the value is named.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Ended,

    /// <summary>Closed because the other side broke it.</summary>
    /// <remarks>
    /// <para>Purpose: Closed because the other side broke it.</para>
    /// <para>When to use: Wherever the value is named.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    BrokenByThem,

    /// <summary>Closed because the commander broke it.</summary>
    /// <remarks>
    /// <para>Purpose: Closed because the commander broke it.</para>
    /// <para>When to use: Wherever the value is named.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    BrokenByMe,
}
