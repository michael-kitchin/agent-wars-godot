namespace AgentWars.Core.Diplomacy;

/// <summary>Why the game itself ended an agreement.</summary>
/// <remarks>
/// <para>Purpose: Ports the two causes of the reference. The game writes a fixed reason for each.</para>
/// <para>When to use: In <see cref="AgreementGameClose"/> and in the ledger.</para>
/// <para>Expected outcome: One value for each cause.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum AgreementCloseCause
{
    /// <summary>The match no longer allows the agreement.</summary>
    /// <remarks>
    /// <para>Purpose: The match no longer allows the agreement.</para>
    /// <para>When to use: Wherever the value is named.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    NotAllowed,

    /// <summary>A newer agreement with the same side replaced it.</summary>
    /// <remarks>
    /// <para>Purpose: A newer agreement with the same side replaced it.</para>
    /// <para>When to use: Wherever the value is named.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Replaced,
}
