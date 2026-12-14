namespace AgentWars.Core.Diplomacy;

/// <summary>The frozen text of the agreement kinds and allowances.</summary>
/// <remarks>
/// <para>Purpose: Holds the words that prompts, tables and the match options use, which are the reference's and never change.</para>
/// <para>When to use: Wherever a kind or an allowance is written or read as text.</para>
/// <para>Expected outcome: Each <c>Of</c> and its <c>TryParse</c> round-trip every value. An unknown text parses to null.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AgreementNames
{
    /// <summary>The kinds in the reference's order.</summary>
    /// <remarks>
    /// <para>Purpose: Gives loops over the kinds the order that tables, caps and prompts use.</para>
    /// <para>When to use: Wherever every kind is visited.</para>
    /// <para>Expected outcome: The five kinds, from non-aggression to information sharing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<AgreementKind> Kinds { get; } = [AgreementKind.NonAggression, AgreementKind.CeasefireInPlace, AgreementKind.NoEntryZone, AgreementKind.JointAction, AgreementKind.InformationSharing];

    /// <summary>The kinds that stop two sides firing at each other.</summary>
    /// <remarks>
    /// <para>Purpose: A pact is the kind that campaigns, operations and postures respect.</para>
    /// <para>When to use: When the pacts of a commander are read.</para>
    /// <para>Expected outcome: Non-aggression and ceasefire in place.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<AgreementKind> PactKinds { get; } = [AgreementKind.NonAggression, AgreementKind.CeasefireInPlace];

    /// <summary>Returns the text of a kind.</summary>
    /// <remarks>
    /// <para>Purpose: Names a kind in a table, a prompt or a reply.</para>
    /// <para>When to use: When a kind is written.</para>
    /// <para>Expected outcome: <c>non_aggression</c> and its siblings.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind.</param>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a kind.</exception>
    public static string Of(AgreementKind kind) => kind switch
    {
        AgreementKind.NonAggression => "non_aggression",
        AgreementKind.CeasefireInPlace => "ceasefire_in_place",
        AgreementKind.NoEntryZone => "no_entry_zone",
        AgreementKind.JointAction => "joint_action",
        AgreementKind.InformationSharing => "information_sharing",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not an agreement kind."),
    };

    /// <summary>Returns the text of an allowance.</summary>
    /// <remarks>
    /// <para>Purpose: Names an allowance in the stored options.</para>
    /// <para>When to use: When the options are written.</para>
    /// <para>Expected outcome: <c>off</c>, <c>exclusive</c>, <c>limited</c> or <c>unlimited</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="allowance">The allowance.</param>
    /// <exception cref="ArgumentOutOfRangeException">The value is not an allowance.</exception>
    public static string Of(AgreementAllowance allowance) => allowance switch
    {
        AgreementAllowance.Off => "off",
        AgreementAllowance.Exclusive => "exclusive",
        AgreementAllowance.Limited => "limited",
        AgreementAllowance.Unlimited => "unlimited",
        _ => throw new ArgumentOutOfRangeException(nameof(allowance), allowance, "Not an allowance."),
    };

    /// <summary>Reads the text of a kind.</summary>
    /// <remarks>
    /// <para>Purpose: Turns a stored or replied kind back into a value.</para>
    /// <para>When to use: When a kind is read.</para>
    /// <para>Expected outcome: The kind, or null when no kind has the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text, or null.</param>
    public static AgreementKind? TryParseKind(string? text) => Kinds.Cast<AgreementKind?>().FirstOrDefault(kind => string.Equals(Of(kind!.Value), text, StringComparison.Ordinal));

    /// <summary>Reads the text of an allowance.</summary>
    /// <remarks>
    /// <para>Purpose: Turns a stored or requested allowance back into a value.</para>
    /// <para>When to use: When the options are read.</para>
    /// <para>Expected outcome: The allowance, or null when no allowance has the text. The old word <c>default</c> is not handled here.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text, or null.</param>
    public static AgreementAllowance? TryParseAllowance(string? text) => Enum.GetValues<AgreementAllowance>().Cast<AgreementAllowance?>().FirstOrDefault(allowance => string.Equals(Of(allowance!.Value), text, StringComparison.Ordinal));
}
