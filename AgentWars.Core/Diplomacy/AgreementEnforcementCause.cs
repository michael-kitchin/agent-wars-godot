namespace AgentWars.Core.Diplomacy;

/// <summary>Why the limits on agreements are enforced now.</summary>
/// <remarks>
/// <para>Purpose: Ports the causes of <c>enforceSideAgreementLimits</c> that the port needs today: a knockout, and a change of the match options. The reference has a third cause, <c>match_opened</c>, for an unfinished match that is loaded again. The port has no such cause: a load runs <c>LoadedStates.Prepare</c>, which enforces the limits with the options-changed cause after it has returned a finished match unchanged, and that has the same effect.</para>
/// <para>When to use: As the argument of <see cref="AgreementEnforcement.Enforce"/>.</para>
/// <para>Expected outcome: One value for each cause.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum AgreementEnforcementCause
{
    /// <summary>A side was knocked out, so the others have fewer partners.</summary>
    /// <remarks>
    /// <para>Purpose: Names the cause in the log.</para>
    /// <para>When to use: When the limits are enforced for this cause.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Knockout,

    /// <summary>The allowances of the agreement kinds were changed.</summary>
    /// <remarks>
    /// <para>Purpose: Names the cause in the log.</para>
    /// <para>When to use: When the limits are enforced for this cause.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    OptionsChanged,
}
