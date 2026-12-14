namespace AgentWars.Core.Diplomacy;

/// <summary>The five kinds of agreement that sides can record.</summary>
/// <remarks>
/// <para>Purpose: Names what an agreement is about, in the order of the reference, which prompts and tables rely on.</para>
/// <para>When to use: On every agreement and every option of the match.</para>
/// <para>Expected outcome: One value for each kind.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum AgreementKind
{
    /// <summary>A promise not to attack each other.</summary>
    /// <remarks>
    /// <para>Purpose: A promise not to attack each other.</para>
    /// <para>When to use: Wherever the value is named.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    NonAggression,

    /// <summary>A promise to stop fighting where the sides stand.</summary>
    /// <remarks>
    /// <para>Purpose: A promise to stop fighting where the sides stand.</para>
    /// <para>When to use: Wherever the value is named.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    CeasefireInPlace,

    /// <summary>A promise to keep out of a zone.</summary>
    /// <remarks>
    /// <para>Purpose: A promise to keep out of a zone.</para>
    /// <para>When to use: Wherever the value is named.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    NoEntryZone,

    /// <summary>A plan to act together against a third side.</summary>
    /// <remarks>
    /// <para>Purpose: A plan to act together against a third side.</para>
    /// <para>When to use: Wherever the value is named.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    JointAction,

    /// <summary>A promise to share what each side sees.</summary>
    /// <remarks>
    /// <para>Purpose: A promise to share what each side sees.</para>
    /// <para>When to use: Wherever the value is named.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    InformationSharing,
}
