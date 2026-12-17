using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Logging;
using AgentWars.Core.Prompts;

namespace AgentWars.Core.Talk;

/// <summary>Writes the system message of a talk.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>buildTalkSystemText</c> of the reference for the turn form.</para>
/// <para>When to use: When a talk request is built.</para>
/// <para>Expected outcome: The instructions for the talk, with the rules of the match that the input names.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TalkSystemText
{
    /// <summary>Writes the system text.</summary>
    /// <remarks>
    /// <para>Purpose: Says what the talk step is for, where messages come from, what the seat may do, and the shape of the reply.</para>
    /// <para>When to use: Once for each talk.</para>
    /// <para>Expected outcome: The text. The agreements part appears only when a kind may be recorded, and the partners are named when the seat may not write to every side.</para>
    /// <para>Exceptions: An argument null exception when the input is null.</para>
    /// </remarks>
    /// <param name="input">The prompt input.</param>
    public static string Build(TalkPromptInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        GameLog.Trace("Writing the talk system text");
        ImmutableArray<AgreementKind> kinds = input.AgreementKinds;
        TalkBattleInput? battle = input.Battle;
        bool offered = battle is null && kinds.Length > 0;
        bool standings = battle is null && !string.IsNullOrEmpty(input.StandingsText);
        string purpose = Bullets(standings ? [.. DiplomacyRuleText.PurposeBullets, DiplomacyRuleText.StandingsTalkBullet] : DiplomacyRuleText.PurposeBullets);
        bool promises = battle?.PromisesAllowed ?? AgreementNames.PactKinds.Any(kinds.Contains);
        string holdBullet = $"- {HoldAutomaticFireAgainstRuleText.TalkBullet(promises)}";
        string agreementsBlock = battle is not null
            ? $"\n{(battle.AgreementsShown ? "Agreements and last beat" : "Last beat")}:\n{Bullets(DiplomacyRuleText.BattleTalkBullets(battle.AgreementsShown, promises))}\n{holdBullet}\n"
            : offered
                ? $"\nAgreements:\n{Bullets(DiplomacyRuleText.TalkBullets(kinds, !string.IsNullOrEmpty(input.AgreementLimitsText)))}\n{holdBullet}\n"
                : $"\nHolding automatic fire:\n{holdBullet}\n";
        string? unavailable = battle is null ? DiplomacyRuleText.UnavailableDealsBullet(kinds) : null;
        string notesTitle = battle is null ? SectionHeadings.RecentTurnNotes : SectionHeadings.RecentBeatNotes;
        string unavailableLine = unavailable is null ? string.Empty : $"\n- {unavailable}";
        string sameMessages = offered ? "the same messages and your agreements" : "the same messages";
        string replyRules = offered ? DiplomacyRuleText.ReplyRules(kinds) : "Use the side codes from the Sides table. Either list may be empty.";
        string sendBullet = SendBullet(input.MessagePartners);
        string stances = string.Join(", ", StanceNames.All.Select(StanceNames.Of));
        string stanceEnum = string.Join('|', StanceNames.All.Select(StanceNames.Of));
        int max = RelationshipScores.Max;
        string baseShape = $"\"messages\":[{{\"to\":\"<side code>\",\"text\":\"<message>\"}}],\"stances\":[{{\"toward\":\"<side code>\",\"stance\":\"<{stanceEnum}>\",\"trust\":<0-{max}>,\"threat\":<0-{max}>,\"reason\":\"<one sentence>\"}}]";
        string replyShape = offered ? $"{{{baseShape},{DiplomacyRuleText.ReplyShape(kinds)}}}" : $"{{{baseShape}}}";
        return $"You are the commander of {input.OwnSideLabel} in a turn-based war game. This step is for diplomacy only. You give no orders here. Your orders come in a separate step, right after this one, and that step will show you {sameMessages}.\n\n"
            + $"Why diplomacy matters:\n{purpose}\n\n"
            + $"Where messages come from:\n{Bullets(SideMessageRuleText.SourceBullets)}\n\n"
            + $"How far to trust a message:\n{Bullets(SideMessageRuleText.TrustBullets)}\n\n"
            + "What you may do in this step:\n"
            + $"- {sendBullet}\n"
            + "- You may threaten, bargain, propose, bluff, or lie. Nothing you say binds you, and nothing another commander says binds them.\n"
            + "- Send nothing when you have nothing worth saying. Silence costs nothing.\n"
            + $"- Set how you regard each side. A stance is your private view of one side: {stances}. With each stance give trust, from 0 to {max}, for how far you believe what that side tells you, and threat, from 0 to {max}, for how dangerous that side is to you now. No other commander is told your stance, trust, or threat. Base all three on what a side has done to you, as the loss lines in {notesTitle} and the Record column show, more than on what it says. Give a stance only for a side whose stance you want to set or change, with a reason of one short sentence.{unavailableLine}\n"
            + $"{agreementsBlock}\n"
            + $"Reply with one JSON object and nothing else:\n{replyShape}\n{replyRules}";
    }

    /// <summary>Writes the bullet about sending messages.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the commander whom it may write to and how long a message may be.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: With no partners every other side is meant. With one, the reference's words for its one human. With more, a wording of this port, because the reference has no such match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="partners">The only sides it may write to, or none when it may write to every side.</param>
    private static string SendBullet(ImmutableArray<TalkPartner> partners)
    {
        string length = $"A message is one or two sentences, at most {HumanDrafts.MaxChars} characters. Longer text is cut off.";
        string names = string.Join(", ", partners.Select(partner => $"{partner.Label} ({partner.Code})"));
        return partners.Length switch
        {
            0 => $"Send one short message to each other side. {length}",
            1 => $"Send one short message to {names}. In this match, that is the only side you can exchange messages with. {length}",
            _ => $"Send one short message to each of these sides: {names}. In this match, those are the only sides you can exchange messages with. {length}",
        };
    }

    /// <summary>Writes lines as a bullet list.</summary>
    /// <remarks>
    /// <para>Purpose: Every list of the prompt is a dash and a space before each line.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The lines joined by newlines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lines">The lines.</param>
    private static string Bullets(IEnumerable<string> lines) => string.Join('\n', lines.Select(line => $"- {line}"));
}
