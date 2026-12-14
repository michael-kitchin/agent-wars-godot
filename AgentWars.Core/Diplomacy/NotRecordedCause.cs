namespace AgentWars.Core.Diplomacy;

/// <summary>Why an entry of a reply was not recorded as an agreement.</summary>
/// <remarks>
/// <para>Purpose: Ports the two causes of the reference's limit note.</para>
/// <para>When to use: In <see cref="NotRecordedAgreement.Cause"/>.</para>
/// <para>Expected outcome: One value for each cause.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum NotRecordedCause
{
    /// <summary>The kind was available but the cap was reached.</summary>
    /// <remarks>
    /// <para>Purpose: The kind was available but the cap was reached.</para>
    /// <para>When to use: Wherever the value is named.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    OverLimit,

    /// <summary>The match does not allow the kind.</summary>
    /// <remarks>
    /// <para>Purpose: The match does not allow the kind.</para>
    /// <para>When to use: Wherever the value is named.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    KindUnavailable,
}
