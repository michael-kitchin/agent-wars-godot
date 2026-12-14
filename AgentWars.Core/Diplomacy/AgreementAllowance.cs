namespace AgentWars.Core.Diplomacy;

/// <summary>How freely one kind of agreement may be used in a match.</summary>
/// <remarks>
/// <para>Purpose: Holds the choice of each kind in the match options.</para>
/// <para>When to use: In <see cref="AgreementOptions"/>.</para>
/// <para>Expected outcome: One value for each allowance. The caps that follow from it are in <see cref="AgreementCapRules"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum AgreementAllowance
{
    /// <summary>The kind is not offered.</summary>
    /// <remarks>
    /// <para>Purpose: The kind is not offered.</para>
    /// <para>When to use: Wherever the value is named.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Off,

    /// <summary>A side may hold the kind with one other side.</summary>
    /// <remarks>
    /// <para>Purpose: A side may hold the kind with one other side.</para>
    /// <para>When to use: Wherever the value is named.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Exclusive,

    /// <summary>A side may hold the kind with every other side but one.</summary>
    /// <remarks>
    /// <para>Purpose: A side may hold the kind with every other side but one.</para>
    /// <para>When to use: Wherever the value is named.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Limited,

    /// <summary>A side may hold the kind with every other side.</summary>
    /// <remarks>
    /// <para>Purpose: A side may hold the kind with every other side.</para>
    /// <para>When to use: Wherever the value is named.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Unlimited,
}
