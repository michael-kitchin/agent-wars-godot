namespace AgentWars.Core.Diplomacy;

/// <summary>How an agreement stands on a given turn.</summary>
/// <remarks>
/// <para>Purpose: Ports the standings of the reference: an agreement stored as proposed or active can have expired or lapsed, which the stored status does not say.</para>
/// <para>When to use: From <see cref="AgreementRules.Standing"/>.</para>
/// <para>Expected outcome: One value for each standing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum AgreementStanding
{
    /// <summary>Offered and still open.</summary>
    /// <remarks>
    /// <para>Purpose: Offered and still open.</para>
    /// <para>When to use: Wherever the value is named.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Proposed,

    /// <summary>In force and still open.</summary>
    /// <remarks>
    /// <para>Purpose: In force and still open.</para>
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

    /// <summary>Offered but never accepted before its last turn.</summary>
    /// <remarks>
    /// <para>Purpose: Offered but never accepted before its last turn.</para>
    /// <para>When to use: Wherever the value is named.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Expired,

    /// <summary>Left open when the other side was knocked out.</summary>
    /// <remarks>
    /// <para>Purpose: Left open when the other side was knocked out.</para>
    /// <para>When to use: Wherever the value is named.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Lapsed,
}
