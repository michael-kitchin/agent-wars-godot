namespace AgentWars.Core.Diplomacy;

/// <summary>The limits on one agreement and on the agreements of a side.</summary>
/// <remarks>
/// <para>Purpose: Ports the constants of <c>sideAgreements.ts</c>.</para>
/// <para>When to use: Wherever a reply or a stored agreement is checked.</para>
/// <para>Expected outcome: Fixed numbers and one word.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AgreementLimits
{
    /// <summary>The most turns that one agreement may last, counting its first.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the limit of the reference.</para>
    /// <para>When to use: When a reply or a stored agreement is checked.</para>
    /// <para>Expected outcome: 10.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxTurns = 10;

    /// <summary>The most open agreements that one side may hold.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the limit of the reference.</para>
    /// <para>When to use: When a reply or a stored agreement is checked.</para>
    /// <para>Expected outcome: 5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxOpenPerSide = 5;

    /// <summary>The most characters in the terms of an agreement.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the limit of the reference.</para>
    /// <para>When to use: When a reply or a stored agreement is checked.</para>
    /// <para>Expected outcome: 160.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int TermsMaxChars = 160;

    /// <summary>The most hexes in the zone of an agreement.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the limit of the reference.</para>
    /// <para>When to use: When a reply or a stored agreement is checked.</para>
    /// <para>Expected outcome: 6.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int ZoneMaxHexes = 6;

    /// <summary>The most decisions on existing agreements in one reply.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the limit of the reference.</para>
    /// <para>When to use: When a reply or a stored agreement is checked.</para>
    /// <para>Expected outcome: 15.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxDecisions = 15;

    /// <summary>How many turns a closed agreement stays in the ledger after its last change.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the limit of the reference.</para>
    /// <para>When to use: When a reply or a stored agreement is checked.</para>
    /// <para>Expected outcome: 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int RecentlyClosedTurns = 2;

    /// <summary>The word that a reply uses for no third side.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>SIDE_AGREEMENT_NO_THIRD_SIDE</c>.</para>
    /// <para>When to use: When a reply's third side is read.</para>
    /// <para>Expected outcome: The text <c>none</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NoThirdSide = "none";
}
