namespace AgentWars.Core.Diplomacy;

/// <summary>An agreement that the game closes, and why.</summary>
/// <remarks>
/// <para>Purpose: Ports one entry of the map that <c>sideAgreementCloseCauses</c> returns.</para>
/// <para>When to use: From <see cref="AgreementCapRules.CloseCauses"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The number.</param>
/// <param name="Cause">The cause.</param>
public sealed record AgreementClosure(int Id, AgreementCloseCause Cause);
