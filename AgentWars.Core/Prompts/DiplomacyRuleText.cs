using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Prompts;

/// <summary>The rule text about agreements between sides.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>diplomacyRuleText.ts</c> of the reference, without its texts about battles. The words are the reference's, and a script copied the constants.</para>
/// <para>When to use: By the prompts of the orders step and of the diplomacy step, and by the answer format.</para>
/// <para>Expected outcome: Bullets and paragraphs that depend only on the offered kinds and on the limits of the match.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class DiplomacyRuleText
{
    /// <summary>The bullets that say what diplomacy is for.</summary>
    /// <remarks>
    /// <para>Purpose: The bullets that say what diplomacy is for.</para>
    /// <para>When to use: By the system prompt of the diplomacy step.</para>
    /// <para>Expected outcome: Three bullets, in the reference's words.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<string> PurposeBullets { get; } =
    [
        "Only one side can win this war. Diplomacy is one of your ways to be that side, alongside your orders.",
        "Use diplomacy to serve your war plan. Keep a front quiet so you can mass your forces elsewhere. Turn rivals against each other. Discourage sides from joining against you. Learn what others intend. Buy time.",
        "Other commanders judge you by what you do as well as by what you say. A broken promise makes your later promises worth less to that side, and to any side it warns.",
    ];

    /// <summary>The bullet about the Standings section.</summary>
    /// <remarks>
    /// <para>Purpose: The bullet about the Standings section.</para>
    /// <para>When to use: By the system prompt of the diplomacy step.</para>
    /// <para>Expected outcome: One bullet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string StandingsTalkBullet =
        "The Standings section ranks the sides still in the match by the city hexes each holds, counted by the game. When the match has a turn limit, that section says when the match ends and who would win if it ended now.";

    /// <summary>The title of the table of agreement limits.</summary>
    /// <remarks>
    /// <para>Purpose: The title of the table of agreement limits.</para>
    /// <para>When to use: By the texts that name the table.</para>
    /// <para>Expected outcome: The table's title.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string LimitsTitle =
        "Agreement limits";

    /// <summary>The title of the notes about what was not recorded.</summary>
    /// <remarks>
    /// <para>Purpose: The title of the notes about what was not recorded.</para>
    /// <para>When to use: By the texts that name the notes.</para>
    /// <para>Expected outcome: The notes' title.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NotRecordedTitle =
        "Not recorded in your last diplomacy step";

    /// <summary>The bullets about agreements in the orders prompt.</summary>
    /// <remarks>
    /// <para>Purpose: The bullets about agreements in the orders prompt.</para>
    /// <para>When to use: By the rule block of messages, while agreements are in play.</para>
    /// <para>Expected outcome: Three bullets, in the reference's words.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<string> OrdersBullets { get; } =
    [
        "Diplomacy is part of how you win. Plan with your stances and agreements in mind: a front covered by an agreement you mean to keep needs fewer units, and a side you rate as a high threat needs more.",
        "Each agreement listed in the Messages section is your own private record. The game does not enforce it, and keeping or breaking it is your decision. Weigh what you gain this turn against retaliation and lost trust.",
        "Units of two sides that end a turn in the same hex fight there, in melee or in a battle, whatever the two sides have agreed, and they fight again every turn until one side leaves or is destroyed. To keep an agreement, do not order units into a hex that side's units hold, and move your units out of a hex you share with them.",
    ];

    /// <summary>The count rules that both battle bullet lists quote.</summary>
    /// <remarks>
    /// <para>Purpose: Says what an attack shot is and that the count is a fact, in one place for both battle bullet lists.</para>
    /// <para>When to use: By <see cref="BattleTruceOrdersBullets"/> and <see cref="BattleLastBeatOrdersBullets"/>.</para>
    /// <para>Expected outcome: Five sentences, in the reference's words.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string BattleCountOrdersRules =
        "Attack shots are the ranged shots and air strikes a side's units fired, whether its commander ordered them or the units fired on their own. Return fire and anti-air are not attack shots and are not counted, so a side can destroy your units in a beat its count shows as zero. The loss lines show those losses. That count is a fact. Check it against what the other side told you: holding fire while the other side keeps shooting loses your units. To hold fire yourself, give no attack order against that side and list it in \"holdAutomaticFireAgainst\".";

    /// <summary>The bullets about a battle with agreements in the orders prompt.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a battle commander what the Messages section holds and what a shot count means.</para>
    /// <para>When to use: By the rule block of messages, in a battle between two commanders that may talk and make agreements.</para>
    /// <para>Expected outcome: Three bullets, in the reference's words.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<string> BattleTruceOrdersBullets { get; } =
    [
        "In a battle between two commanders, the Messages section lists your own agreements with the side you are fighting. They are your private record, the game does not enforce them, and you cannot make or change one during a battle. Hex codes inside an agreement are world-map codes.",
        $"The Messages section also gives the game's count of the attack shots each side fired last beat and whether there was melee. {BattleCountOrdersRules}",
        "What you told the other side this beat is in the Messages section. Orders that go against it are your choice, and the other side will see what your units did in its own loss lines and shot count.",
    ];

    /// <summary>The bullets about a battle without agreements in the orders prompt.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a battle commander what the Messages section holds when agreements are not shown in battle.</para>
    /// <para>When to use: By the rule block of messages, in a battle between two commanders that may talk but not make agreements.</para>
    /// <para>Expected outcome: Three bullets, in the reference's words; the last bullet is listed twice, as the reference lists it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<string> BattleLastBeatOrdersBullets { get; } =
    [
        $"In a battle between two commanders, from the second beat the Messages section gives the game's count of the attack shots each side fired last beat and whether there was melee. {BattleCountOrdersRules}",
        BattleTruceOrdersBullets[2],
    ];

    /// <summary>The count rules that both battle talk bullet lists quote.</summary>
    /// <remarks>
    /// <para>Purpose: Says what an attack shot is and how a promise to hold fire is checked, in one place for both talk bullet lists.</para>
    /// <para>When to use: By <see cref="BattleTruceTalkBullets"/> and <see cref="BattleLastBeatTalkBullets"/>.</para>
    /// <para>Expected outcome: Five sentences, in the reference's words. The last one speaks of a promise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string BattleCountTalkRules =
        "Attack shots are the ranged shots and air strikes a side's units fired, whether its commander ordered them or the units fired on their own. Return fire and anti-air are not attack shots and are not counted, so a side can destroy your units in a beat its count shows as zero. The loss lines show those losses. That count is a fact, and the other side sees its own copy. " + BattlePromiseCheckSentence;

    /// <summary>The sentence that tells how a promise to hold fire is checked.</summary>
    /// <remarks>
    /// <para>Purpose: It speaks of a promise, so <see cref="BattleTalkBullets"/> drops it when the match allows no such promise.</para>
    /// <para>When to use: By <see cref="BattleCountTalkRules"/> and <see cref="BattleTalkBullets"/>.</para>
    /// <para>Expected outcome: One sentence, the tail of the count rules.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string BattlePromiseCheckSentence = "A promise to hold fire is checked against that count on the next beat.";

    /// <summary>The bullets of the "Agreements and last beat" block of a battle's talk system text.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the talk stage what the agreements and the attack-shot count are.</para>
    /// <para>When to use: By <see cref="BattleTalkBullets"/>, when the match offers an agreement kind.</para>
    /// <para>Expected outcome: Two bullets, in the reference's words.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<string> BattleTruceTalkBullets { get; } =
    [
        "The Agreements and last beat section lists your own agreements with the side you are fighting. They are your private record, the game does not enforce them, and you cannot make or change one during a battle. Hex codes inside an agreement are world-map codes.",
        $"The same section gives the game's count of the attack shots each side fired last beat and whether there was melee. {BattleCountTalkRules}",
    ];

    /// <summary>The bullet of the "Last beat" block of a battle's talk system text.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the talk stage what the attack-shot count is, and nothing about agreements.</para>
    /// <para>When to use: By <see cref="BattleTalkBullets"/>, when the match offers no agreement kind.</para>
    /// <para>Expected outcome: One bullet, in the reference's words.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<string> BattleLastBeatTalkBullets { get; } =
    [
        $"From the second beat, the Last beat section gives the game's count of the attack shots each side fired last beat and whether there was melee. {BattleCountTalkRules}",
    ];

    /// <summary>Gives the bullets of the battle talk block.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>battleTalkBullets</c>. The count bullet ends with how a promise to hold fire is checked, which must not appear when the match allows no such promise.</para>
    /// <para>When to use: By the battle's talk system text.</para>
    /// <para>Expected outcome: The truce bullets when the battle has agreements, otherwise the last-beat bullet. Without promises each bullet loses its promise sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battleAgreements">Whether the match offers an agreement kind.</param>
    /// <param name="promisesAllowed">Whether a promise to hold fire is allowed.</param>
    public static ImmutableArray<string> BattleTalkBullets(bool battleAgreements, bool promisesAllowed)
    {
        ImmutableArray<string> lines = battleAgreements ? BattleTruceTalkBullets : BattleLastBeatTalkBullets;
        return promisesAllowed ? lines : [.. lines.Select(line => line.Replace(" " + BattlePromiseCheckSentence, string.Empty, StringComparison.Ordinal))];
    }

    /// <summary>The paragraph that describes the optional agreement decisions of an orders reply.</summary>
    /// <remarks>
    /// <para>Purpose: The paragraph that describes the optional agreement decisions of an orders reply.</para>
    /// <para>When to use: By the answer format of an orders prompt, while agreements are in play.</para>
    /// <para>Expected outcome: One paragraph.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string DecisionsParagraph =
        "\"agreementDecisions\": for an agreement listed as active in the Messages section, add {\"id\":<agreement id>,\"decision\":\"keep\" or \"break\",\"reason\":\"<one sentence>\"} to record whether you keep or break it this turn. Your next diplomacy step shows your decision. A decision does not change the agreement itself: to end it, change its status in your next diplomacy step. Always send \"agreementDecisions\", as [] only when you record no decision.";

    /// <summary>The description of a kind, in the words of the bullet that lists the kinds.</summary>
    /// <remarks>
    /// <para>Purpose: Says what a kind of agreement covers.</para>
    /// <para>When to use: By <see cref="KindsBullet"/>.</para>
    /// <para>Expected outcome: One description for each kind.</para>
    /// <para>Exceptions: An argument exception for a value that is not a kind.</para>
    /// </remarks>
    /// <param name="kind">The kind.</param>
    private static string Description(AgreementKind kind) => kind switch
    {
        AgreementKind.NonAggression => "non_aggression (neither side strikes the other or moves into the other's hexes)",
        AgreementKind.CeasefireInPlace => "ceasefire_in_place (neither side strikes the other, and both hold their current lines)",
        AgreementKind.NoEntryZone => "no_entry_zone (neither side moves into the hexes listed in zone)",
        AgreementKind.JointAction => "joint_action (both sides act against the side named in against)",
        AgreementKind.InformationSharing => "information_sharing (both sides tell each other what they see)",
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    /// <summary>The plain name of a kind, in the words of the bullet about deals that the match does not allow.</summary>
    /// <remarks>
    /// <para>Purpose: Says what a missing kind would have let the sides do.</para>
    /// <para>When to use: By <see cref="UnavailableDealsBullet"/>.</para>
    /// <para>Expected outcome: One phrase for each kind.</para>
    /// <para>Exceptions: An argument exception for a value that is not a kind.</para>
    /// </remarks>
    /// <param name="kind">The kind.</param>
    private static string PlainName(AgreementKind kind) => kind switch
    {
        AgreementKind.NonAggression => "pacts not to strike each other or enter each other's hexes",
        AgreementKind.CeasefireInPlace => "ceasefires that hold the current lines",
        AgreementKind.NoEntryZone => "zones that a side promises not to enter",
        AgreementKind.JointAction => "joint attacks on a third side",
        AgreementKind.InformationSharing => "sharing what each side sees",
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    /// <summary>The bullets about the limits on agreements.</summary>
    /// <remarks>
    /// <para>Purpose: Says how the table of limits is read and what the game does with an agreement that passes one.</para>
    /// <para>When to use: By <see cref="TalkBullets"/>, when the limits are shown.</para>
    /// <para>Expected outcome: Three bullets, in the reference's words.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ImmutableArray<string> LimitBullets { get; } =
    [
        "The Agreement limits table in the Your agreements section lists each kind you can use, how many sides you may hold it with at one time, the sides you hold it with now, and how many more sides you may add. A proposed agreement counts the same as an active one.",
        "The game does not record a new agreement that would pass a limit in that table, and your next diplomacy step lists what was not recorded for that reason. When a kind is at its limit, do not seek it with another side unless you mean to replace one you hold. To replace one, set the status of your agreement of that kind with a current side to ended and record the new one in the same reply.",
        "The limits can change during a match. When a limit drops, the game ends your agreements that no longer fit, starting with the ones that began earliest, and shows each as ended by the game.",
    ];

    /// <summary>Writes the bullet that lists the kinds that the match offers.</summary>
    /// <remarks>
    /// <para>Purpose: Lists the offered kinds with commas, and joins the last two with "and" when there are only two.</para>
    /// <para>When to use: By <see cref="TalkBullets"/>.</para>
    /// <para>Expected outcome: A sentence, which adds that no other kind can be recorded when some kind is not offered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kinds">The offered kinds.</param>
    private static string KindsBullet(IReadOnlyList<AgreementKind> kinds)
    {
        List<string> descriptions = [.. kinds.Select(Description)];
        string last = descriptions[^1];
        List<string> leading = descriptions[..^1];
        string joiner = leading.Count == 1 ? " and " : ", and ";
        string sentence = leading.Count == 0 ? $"The only kind is {last}." : $"The kinds are: {string.Join(", ", leading)}{joiner}{last}.";
        return kinds.Count < AgreementNames.Kinds.Count ? $"{sentence} No other kind of agreement can be recorded in this match." : sentence;
    }

    /// <summary>The bullets of the diplomacy step that describe agreements.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>sideAgreementTalkBullets</c>.</para>
    /// <para>When to use: By the system prompt of the diplomacy step, while agreements are in play.</para>
    /// <para>Expected outcome: Ten bullets, or thirteen with the limits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kinds">The offered kinds.</param>
    /// <param name="includeLimits">Whether to add the bullets about limits.</param>
    public static ImmutableArray<string> TalkBullets(IReadOnlyList<AgreementKind> kinds, bool includeLimits)
    {
        ArgumentNullException.ThrowIfNull(kinds);
        GameLog.Trace("Writing the agreement bullets for {0} kinds", kinds.Count);
        CultureInfo c = CultureInfo.InvariantCulture;
        List<string> bullets =
        [
            "An agreement is your private record of what you believe you and one other side have agreed to. That side keeps its own record, which may differ from yours. No other commander sees your record, and the game does not enforce any agreement.",
            KindsBullet(kinds),
            "Use each kind only for what its description says. Never write the terms of a different kind of deal into an agreement, such as a promise to stop fighting in an agreement that is only about sharing information. When no kind you can use fits a deal, there is nothing to record for it.",
            "Record an agreement when you propose one, or when you believe one has been made. Use status proposed until you believe the other side has accepted, then active. When an agreement ends early, set its status to ended, broken_by_them, or broken_by_me.",
            string.Create(c, $"An agreement covers the turns from the turn you record it through its endTurn, at most {AgreementLimits.MaxTurns} turns. After its endTurn it has expired. To continue it, record a new one."),
            string.Create(c, $"You may hold at most {AgreementLimits.MaxOpenPerSide} proposed or active agreements with any one side."),
        ];
        if (includeLimits)
        {
            bullets.AddRange(LimitBullets);
        }

        bullets.AddRange(
        [
            "intent is your private plan for an agreement: keep, opportunistic (keep it only while it serves you), or plan_to_break.",
            "Keeping an agreement lets you hold that front with fewer units and makes that side predictable. Breaking one can catch a thinly held front by surprise, and pays most when the gain is decisive. It can also bring retaliation, a reinforced front, warnings to other sides, and distrust of your later offers. Whether to keep or break an agreement is your decision.",
            "The section titled Your agreements shows each open agreement with the losses both ways since it began, and each recently closed one with how and when it ended. That record of losses comes from the game, not from either side.",
            "To change an agreement, send it again with its id and every field, changed or not. Use id 0 for a new agreement. You cannot change who an agreement is with, its kind, or the turn it began.",
        ]);
        return [.. bullets];
    }

    /// <summary>The bullet about the deals that the match does not allow.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>unavailableDealsBullet</c>.</para>
    /// <para>When to use: By the system prompts, when some kind is not offered.</para>
    /// <para>Expected outcome: The bullet, or null when every kind is offered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kinds">The offered kinds.</param>
    public static string? UnavailableDealsBullet(IReadOnlyList<AgreementKind> kinds)
    {
        ArgumentNullException.ThrowIfNull(kinds);
        List<string> names = [.. AgreementNames.Kinds.Where(kind => !kinds.Contains(kind)).Select(PlainName)];
        if (names.Count == 0)
        {
            return null;
        }

        string last = names[^1];
        List<string> leading = names[..^1];
        string list = leading.Count == 0 ? last : leading.Count == 1 ? $"{leading[0]} and {last}" : $"{string.Join(", ", leading)}, and {last}";
        return $"This match does not allow these deals between sides: {list}. Do not propose, ask for, or bargain for any of them, in your messages or anywhere else. When another side asks for one, decline it.";
    }

    /// <summary>The shape of the agreements entry of a diplomacy reply.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>sideAgreementReplyShape</c>.</para>
    /// <para>When to use: By the answer format of the diplomacy step.</para>
    /// <para>Expected outcome: One line that lists the offered kinds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kinds">The offered kinds.</param>
    public static string ReplyShape(IReadOnlyList<AgreementKind> kinds)
    {
        ArgumentNullException.ThrowIfNull(kinds);
        string statuses = string.Join('|', new[] { AgreementStatus.Proposed, AgreementStatus.Active, AgreementStatus.Ended, AgreementStatus.BrokenByThem, AgreementStatus.BrokenByMe }.Select(AgreementNames.Of));
        string intents = string.Join('|', new[] { AgreementIntent.Keep, AgreementIntent.Opportunistic, AgreementIntent.PlanToBreak }.Select(AgreementNames.Of));
        return $"\"agreements\":[{{\"id\":<agreement id, or 0 for a new one>,\"with\":\"<side code>\",\"kind\":\"<{string.Join('|', kinds.Select(AgreementNames.Of))}>\",\"terms\":\"<one sentence>\",\"zone\":[\"<hex code>\"],\"against\":\"<side code, or {AgreementLimits.NoThirdSide}>\",\"endTurn\":<turn number>,\"status\":\"<{statuses}>\",\"intent\":\"<{intents}>\",\"reason\":\"<one sentence>\"}}]";
    }

    /// <summary>The rules for the entries of an agreements reply.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>sideAgreementReplyRules</c>.</para>
    /// <para>When to use: By the answer format of the diplomacy step.</para>
    /// <para>Expected outcome: Four short sentences that depend on whether zones and joint actions are offered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kinds">The offered kinds.</param>
    public static string ReplyRules(IReadOnlyList<AgreementKind> kinds)
    {
        ArgumentNullException.ThrowIfNull(kinds);
        bool zones = kinds.Contains(AgreementKind.NoEntryZone);
        return string.Join(
            ' ',
            zones ? "Use the side codes from the Sides table and hex codes from your orders briefing." : "Use the side codes from the Sides table.",
            "Any list may be empty.",
            zones ? "Leave zone empty unless kind is no_entry_zone." : "Leave zone empty.",
            kinds.Contains(AgreementKind.JointAction) ? "Set against to none unless kind is joint_action." : "Set against to none.");
    }
}
