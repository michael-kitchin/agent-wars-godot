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

    /// <summary>Returns the text of an agreement status.</summary>
    /// <remarks>
    /// <para>Purpose: Names the status in a table, a prompt or a reply.</para>
    /// <para>When to use: When a status is written.</para>
    /// <para>Expected outcome: The frozen word of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The status.</param>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a status.</exception>
    public static string Of(AgreementStatus value) => value switch
    {
        AgreementStatus.Proposed => "proposed",
        AgreementStatus.Active => "active",
        AgreementStatus.Ended => "ended",
        AgreementStatus.BrokenByThem => "broken_by_them",
        AgreementStatus.BrokenByMe => "broken_by_me",
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, "Not a status."),
    };

    /// <summary>Returns the text of an agreement intent.</summary>
    /// <remarks>
    /// <para>Purpose: Names the intent in a table, a prompt or a reply.</para>
    /// <para>When to use: When a intent is written.</para>
    /// <para>Expected outcome: The frozen word of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The intent.</param>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a intent.</exception>
    public static string Of(AgreementIntent value) => value switch
    {
        AgreementIntent.Keep => "keep",
        AgreementIntent.Opportunistic => "opportunistic",
        AgreementIntent.PlanToBreak => "plan_to_break",
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, "Not a intent."),
    };

    /// <summary>Returns the text of an agreement decision.</summary>
    /// <remarks>
    /// <para>Purpose: Names the decision in a table, a prompt or a reply.</para>
    /// <para>When to use: When a decision is written.</para>
    /// <para>Expected outcome: The frozen word of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The decision.</param>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a decision.</exception>
    public static string Of(AgreementDecision value) => value switch
    {
        AgreementDecision.Keep => "keep",
        AgreementDecision.Break => "break",
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, "Not a decision."),
    };

    /// <summary>Returns the text of an agreement standing.</summary>
    /// <remarks>
    /// <para>Purpose: Names the standing in a table, a prompt or a reply.</para>
    /// <para>When to use: When a standing is written.</para>
    /// <para>Expected outcome: The frozen word of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The standing.</param>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a standing.</exception>
    public static string Of(AgreementStanding value) => value switch
    {
        AgreementStanding.Proposed => "proposed",
        AgreementStanding.Active => "active",
        AgreementStanding.Ended => "ended",
        AgreementStanding.BrokenByThem => "broken_by_them",
        AgreementStanding.BrokenByMe => "broken_by_me",
        AgreementStanding.Expired => "expired",
        AgreementStanding.Lapsed => "lapsed",
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, "Not a standing."),
    };

    /// <summary>Reads the text of an agreement status.</summary>
    /// <remarks>
    /// <para>Purpose: Turns a stored or replied status back into a value.</para>
    /// <para>When to use: When a status is read.</para>
    /// <para>Expected outcome: The value, or null when none has the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text, or null.</param>
    public static AgreementStatus? TryParseStatus(string? text) => Enum.GetValues<AgreementStatus>().Cast<AgreementStatus?>().FirstOrDefault(value => string.Equals(Of(value!.Value), text, StringComparison.Ordinal));

    /// <summary>Reads the text of an agreement intent.</summary>
    /// <remarks>
    /// <para>Purpose: Turns a stored or replied intent back into a value.</para>
    /// <para>When to use: When a intent is read.</para>
    /// <para>Expected outcome: The value, or null when none has the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text, or null.</param>
    public static AgreementIntent? TryParseIntent(string? text) => Enum.GetValues<AgreementIntent>().Cast<AgreementIntent?>().FirstOrDefault(value => string.Equals(Of(value!.Value), text, StringComparison.Ordinal));

    /// <summary>Reads the text of an agreement decision.</summary>
    /// <remarks>
    /// <para>Purpose: Turns a stored or replied decision back into a value.</para>
    /// <para>When to use: When a decision is read.</para>
    /// <para>Expected outcome: The value, or null when none has the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text, or null.</param>
    public static AgreementDecision? TryParseDecision(string? text) => Enum.GetValues<AgreementDecision>().Cast<AgreementDecision?>().FirstOrDefault(value => string.Equals(Of(value!.Value), text, StringComparison.Ordinal));

    /// <summary>Returns the reading label of a kind.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>SIDE_AGREEMENT_KIND_LABELS</c>, which prompts and the chat use.</para>
    /// <para>When to use: When a kind is shown to a reader.</para>
    /// <para>Expected outcome: <c>Non-aggression</c> and its siblings.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind.</param>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a kind.</exception>
    public static string Label(AgreementKind kind) => kind switch
    {
        AgreementKind.NonAggression => "Non-aggression",
        AgreementKind.CeasefireInPlace => "Ceasefire in place",
        AgreementKind.NoEntryZone => "No-entry zone",
        AgreementKind.JointAction => "Joint action",
        AgreementKind.InformationSharing => "Information sharing",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not an agreement kind."),
    };

    /// <summary>Returns the reading label of an intent.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>SIDE_AGREEMENT_INTENT_LABELS</c>.</para>
    /// <para>When to use: When an intent is shown to a reader.</para>
    /// <para>Expected outcome: <c>keep</c>, <c>opportunistic</c> or <c>plan to break</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="intent">The intent.</param>
    /// <exception cref="ArgumentOutOfRangeException">The value is not an intent.</exception>
    public static string Label(AgreementIntent intent) => intent switch
    {
        AgreementIntent.Keep => "keep",
        AgreementIntent.Opportunistic => "opportunistic",
        AgreementIntent.PlanToBreak => "plan to break",
        _ => throw new ArgumentOutOfRangeException(nameof(intent), intent, "Not an agreement intent."),
    };

    /// <summary>Returns the text of a reason why a record was not made.</summary>
    /// <remarks>
    /// <para>Purpose: Names the cause in the limit note.</para>
    /// <para>When to use: When a limit note is written.</para>
    /// <para>Expected outcome: <c>over_limit</c> or <c>kind_unavailable</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cause">The cause.</param>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a cause.</exception>
    public static string Of(NotRecordedCause cause) => cause switch
    {
        NotRecordedCause.OverLimit => "over_limit",
        NotRecordedCause.KindUnavailable => "kind_unavailable",
        _ => throw new ArgumentOutOfRangeException(nameof(cause), cause, "Not a cause."),
    };

    /// <summary>Reads the text of a cause why a record was not made.</summary>
    /// <remarks>
    /// <para>Purpose: Turns a stored cause back into a value.</para>
    /// <para>When to use: When a limit note is read.</para>
    /// <para>Expected outcome: The cause, or null when none has the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text, or null.</param>
    public static NotRecordedCause? TryParseCause(string? text) => Enum.GetValues<NotRecordedCause>().Cast<NotRecordedCause?>().FirstOrDefault(value => string.Equals(Of(value!.Value), text, StringComparison.Ordinal));
}
