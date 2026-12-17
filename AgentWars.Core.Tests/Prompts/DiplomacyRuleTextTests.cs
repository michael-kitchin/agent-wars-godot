using AgentWars.Core.Diplomacy;
using AgentWars.Core.Prompts;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Tests.Prompts;

/// <summary>Ports the text tests of the reference's agreement, message and hold fire rules, without the battle ones.</summary>
/// <remarks>
/// <para>Purpose: Pins the helper functions of the rule text: which kinds a bullet names, how the limits and the shape follow the offered kinds, and what the message block holds.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every case passes. The battle forms of these texts are compared with the recorded battle prompts by <c>ExportedBattlePromptTests</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class DiplomacyRuleTextTests
{
    /// <summary>The closing line of the message block.</summary>
    private const string Closing = "You answer messages in the diplomacy step, not in your orders. Apart from your propaganda, which every AI commander can read, nothing in your orders reply is sent to another side.";

    /// <summary>Builds the gates of a match with messages from AI commanders.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the block tests a mode and the offered kinds without a match.</para>
    /// <para>When to use: By the block tests.</para>
    /// <para>Expected outcome: Gates with the talk stage on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mode">The mode of messages.</param>
    /// <param name="agreements">Whether agreements are in play.</param>
    private static TalkGates Gates(SideMessageMode mode, bool agreements) => new()
    {
        TalkEnabled = true,
        Mode = mode,
        AgreementsEnabled = agreements,
        Kinds = [.. AgreementNames.Kinds],
        PactKinds = [.. AgreementNames.PactKinds],
        PromisesAllowed = agreements,
        Partners = [],
    };

    /// <summary>No bullet names a turn by number.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case "no bullet names a turn by number".</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No bullet matches "turn" followed by a digit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoBulletNamesATurnByNumber()
    {
        IEnumerable<string> all = [.. DiplomacyRuleText.PurposeBullets, DiplomacyRuleText.StandingsTalkBullet, .. DiplomacyRuleText.TalkBullets(AgreementNames.Kinds, false), .. DiplomacyRuleText.OrdersBullets];
        Assert.All(all, bullet => Assert.DoesNotMatch(@"turn \d", bullet));
    }

    /// <summary>The standings bullet is one line of its own.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case about the standings bullet.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One line, with no list marker, outside the purpose bullets.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheStandingsBulletIsOneLineOfItsOwn()
    {
        string bullet = DiplomacyRuleText.StandingsTalkBullet;
        Assert.False(bullet.StartsWith('-'));
        Assert.DoesNotContain('\n', bullet);
        Assert.DoesNotContain(bullet, DiplomacyRuleText.PurposeBullets);
        Assert.Equal("The Standings section ranks the sides still in the match by the city hexes each holds, counted by the game. When the match has a turn limit, that section says when the match ends and who would win if it ended now.", bullet);
    }

    /// <summary>The talk bullets name every kind, and the reply shape lists every status and intent.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Every kind, status and intent appears.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheTalkBulletsNameEveryKindAndTheShapeListsEveryStatusAndIntent()
    {
        string talk = string.Join('\n', DiplomacyRuleText.TalkBullets(AgreementNames.Kinds, false));
        Assert.All(AgreementNames.Kinds, kind => Assert.Contains(AgreementNames.Of(kind), talk, StringComparison.Ordinal));
        string shape = DiplomacyRuleText.ReplyShape(AgreementNames.Kinds);
        foreach (string word in new[] { "proposed", "active", "ended", "broken_by_them", "broken_by_me", "keep", "opportunistic", "plan_to_break" })
        {
            Assert.Contains(word, shape, StringComparison.Ordinal);
        }
    }

    /// <summary>The orders bullets say that units in one hex fight whatever was agreed.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Three bullets, one of which holds the phrase.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheOrdersBulletsSayUnitsInOneHexFightWhateverWasAgreed()
    {
        Assert.Equal(3, DiplomacyRuleText.OrdersBullets.Length);
        Assert.Contains(DiplomacyRuleText.OrdersBullets, bullet => bullet.Contains("whatever the two sides have agreed", StringComparison.Ordinal));
    }

    /// <summary>With all five kinds the talk bullets are the ten bullets, with no limits.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case "with no arguments the talk bullets are the ten bullets for all five kinds".</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Ten bullets, the kinds bullet names all kinds and no bullet holds the title of the limits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AllFiveKindsGiveTenBullets()
    {
        var bullets = DiplomacyRuleText.TalkBullets(AgreementNames.Kinds, false);
        Assert.Equal(10, bullets.Length);
        Assert.All(AgreementNames.Kinds, kind => Assert.Contains(AgreementNames.Of(kind), bullets[1], StringComparison.Ordinal));
        Assert.DoesNotContain("No other kind", bullets[1], StringComparison.Ordinal);
        Assert.DoesNotContain(bullets, bullet => bullet.Contains(DiplomacyRuleText.LimitsTitle, StringComparison.Ordinal));
    }

    /// <summary>The limits bullets follow the per-side limit and stay short.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Thirteen bullets, the added three follow the per-side limit, and the last one starts "To change an agreement".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheLimitsBulletsFollowThePerSideLimitAndStayShort()
    {
        var bullets = DiplomacyRuleText.TalkBullets(AgreementNames.Kinds, true);
        Assert.Equal(13, bullets.Length);
        int at = bullets.IndexOf(bullets.First(bullet => bullet.StartsWith("You may hold at most", StringComparison.Ordinal)));
        List<string> added = [.. bullets.Skip(at + 1).Take(3)];
        Assert.Equal(DiplomacyRuleText.TalkBullets(AgreementNames.Kinds, false), bullets.Where(bullet => !added.Contains(bullet)));
        Assert.Contains(DiplomacyRuleText.LimitsTitle, added[0], StringComparison.Ordinal);
        Assert.StartsWith("To change an agreement", bullets[^1], StringComparison.Ordinal);
        Assert.All(bullets, bullet => Assert.True(bullet.Length <= 600, bullet));
        Assert.All(added, bullet =>
        {
            Assert.True(bullet.Length <= 400, bullet);
            Assert.DoesNotMatch(@"turn \d", bullet);
        });
    }

    /// <summary>The kinds bullet names only the kinds in use.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One kind gives "The only kind is", and two kinds are joined with "and".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheKindsBulletNamesOnlyTheKindsInUse()
    {
        var only = DiplomacyRuleText.TalkBullets([AgreementKind.NonAggression], false);
        Assert.StartsWith("The only kind is non_aggression", only[1], StringComparison.Ordinal);
        Assert.EndsWith("No other kind of agreement can be recorded in this match.", only[1], StringComparison.Ordinal);
        foreach (AgreementKind kind in AgreementNames.Kinds.Where(value => value != AgreementKind.NonAggression))
        {
            Assert.DoesNotContain(only, bullet => bullet.Contains(AgreementNames.Of(kind), StringComparison.Ordinal));
        }

        Assert.StartsWith("The kinds are: non_aggression (neither side strikes the other or moves into the other's hexes) and joint_action (", DiplomacyRuleText.TalkBullets([AgreementKind.NonAggression, AgreementKind.JointAction], false)[1], StringComparison.Ordinal);
    }

    /// <summary>The reply shape and its rules follow the kinds in use.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The shape lists the kinds in use, and the rules drop the clauses of kinds that are not offered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheReplyShapeAndRulesFollowTheKindsInUse()
    {
        Assert.Contains("<non_aggression|joint_action>", DiplomacyRuleText.ReplyShape([AgreementKind.NonAggression, AgreementKind.JointAction]), StringComparison.Ordinal);
        Assert.Equal("Use the side codes from the Sides table. Any list may be empty. Leave zone empty. Set against to none.", DiplomacyRuleText.ReplyRules([AgreementKind.NonAggression]));
        Assert.Equal("Use the side codes from the Sides table and hex codes from your orders briefing. Any list may be empty. Leave zone empty unless kind is no_entry_zone. Set against to none unless kind is joint_action.", DiplomacyRuleText.ReplyRules(AgreementNames.Kinds));
    }

    /// <summary>The bullet that limits each kind to its purpose follows the kinds bullet.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case "the use-only-for-purpose bullet follows the kinds bullet".</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The third bullet is the reference's sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheUseOnlyForPurposeBulletFollowsTheKindsBullet()
    {
        Assert.Equal("Use each kind only for what its description says. Never write the terms of a different kind of deal into an agreement, such as a promise to stop fighting in an agreement that is only about sharing information. When no kind you can use fits a deal, there is nothing to record for it.", DiplomacyRuleText.TalkBullets(AgreementNames.Kinds, false)[2]);
    }

    /// <summary>The second limits bullet tells the commander how to replace a held agreement.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The bullet is among the thirteen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSecondLimitsBulletTellsHowToReplaceAHeldAgreement()
    {
        Assert.Contains("The game does not record a new agreement that would pass a limit in that table, and your next diplomacy step lists what was not recorded for that reason. When a kind is at its limit, do not seek it with another side unless you mean to replace one you hold. To replace one, set the status of your agreement of that kind with a current side to ended and record the new one in the same reply.", DiplomacyRuleText.TalkBullets(AgreementNames.Kinds, true));
    }

    /// <summary>The bullet about unavailable deals lists only the kinds that the match does not offer.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Null for all kinds, four phrases for one kind, and five for none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheUnavailableDealsBulletListsOnlyTheMissingKinds()
    {
        Assert.Null(DiplomacyRuleText.UnavailableDealsBullet(AgreementNames.Kinds));
        string sharing = DiplomacyRuleText.UnavailableDealsBullet([AgreementKind.InformationSharing]) ?? string.Empty;
        Assert.StartsWith("This match does not allow these deals between sides: pacts not to strike each other or enter each other's hexes, ceasefires that hold the current lines, zones that a side promises not to enter, and joint attacks on a third side. Do not propose", sharing, StringComparison.Ordinal);
        Assert.DoesNotContain("sharing what each side sees", sharing, StringComparison.Ordinal);
        Assert.EndsWith("Do not propose, ask for, or bargain for any of them, in your messages or anywhere else. When another side asks for one, decline it.", sharing, StringComparison.Ordinal);
        Assert.Contains("pacts not to strike each other or enter each other's hexes, ceasefires that hold the current lines, zones that a side promises not to enter, joint attacks on a third side, and sharing what each side sees.", DiplomacyRuleText.UnavailableDealsBullet([]), StringComparison.Ordinal);
    }

    /// <summary>With talk off the rule block is empty.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Empty with the talk stage off, and with the mode off. With it on, the block ends with the closing line, holds the trust lines and no digit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WithTalkOffTheBlockIsEmpty()
    {
        string on = SideMessageRuleText.Block(Gates(SideMessageMode.All, false));
        Assert.Equal(string.Empty, SideMessageRuleText.Block(Gates(SideMessageMode.All, true) with { TalkEnabled = false }));
        Assert.Equal(string.Empty, SideMessageRuleText.Block(Gates(SideMessageMode.Off, false)));
        Assert.EndsWith(Closing, on, StringComparison.Ordinal);
        Assert.Contains("A loss line in Recent Turn Notes, or in Recent Beat Notes during a battle, is a fact reported by the game", on, StringComparison.Ordinal);
        Assert.Contains("Read the cause before you call it an attack", on, StringComparison.Ordinal);
        Assert.Contains("\"Return fire\" means your units attacked first", on, StringComparison.Ordinal);
        Assert.DoesNotMatch(@"\d", on);
    }

    /// <summary>Agreement bullets are added only on request, after the trust bullets and before the closing line.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The three bullets follow the trust bullets and the closing line stays last.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AgreementBulletsFollowTheTrustBullets()
    {
        string with = SideMessageRuleText.Block(Gates(SideMessageMode.All, true));
        Assert.All(DiplomacyRuleText.OrdersBullets, bullet => Assert.Contains("    - " + bullet, with, StringComparison.Ordinal));
        Assert.EndsWith(Closing, with, StringComparison.Ordinal);
        Assert.True(with.IndexOf("A loss line in Recent Turn Notes", StringComparison.Ordinal) < with.IndexOf(DiplomacyRuleText.OrdersBullets[0], StringComparison.Ordinal));
        Assert.DoesNotMatch(@"\d", with);
    }

    /// <summary>The block for one partner names the one side, not each other side.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The line says "the one side you can exchange messages with".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheBlockForOnePartnerNamesTheOneSide()
    {
        TalkGates one = Gates(SideMessageMode.HumanOnly, false) with { Partners = [new SeatId(2)] };
        string block = SideMessageRuleText.Block(one);
        Assert.Contains("The Messages section of the situation shows the recent messages between you and the one side you can exchange messages with.", block, StringComparison.Ordinal);
        Assert.DoesNotContain("between you and each other side", block, StringComparison.Ordinal);
        Assert.EndsWith(Closing, block, StringComparison.Ordinal);
    }

    /// <summary>The hold fire paragraph is one line that names the field and the clear word.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the cases about the field paragraph, in its turn form.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The checks of the reference's first, third, fifth, sixth and seventh cases hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheHoldFireParagraphFollowsItsWording()
    {
        string withPromises = HoldAutomaticFireAgainstRuleText.Paragraph(new HoldFireWording(true, true));
        Assert.StartsWith("Optional \"holdAutomaticFireAgainst\": ", withPromises, StringComparison.Ordinal);
        Assert.Contains("[\"none\"]", withPromises, StringComparison.Ordinal);
        Assert.DoesNotContain('\n', withPromises);
        Assert.Contains("also on a turn you are not consulted for", withPromises, StringComparison.Ordinal);
        Assert.Contains("The one exception is a world-map hex that also holds a unit of a side you have not listed: automatic fire can pick that hex, and its hits can fall on units of a listed side there.", withPromises, StringComparison.Ordinal);
        Assert.Contains("List a side only to keep an agreement or a promise to hold fire toward it. A listed side can still fire at your units on its own, so listing a side you are fighting, or every side, gives up shots and protects nothing.", withPromises, StringComparison.Ordinal);
        Assert.Contains("Take a side off the list when that agreement ends or the side attacks you.", withPromises, StringComparison.Ordinal);
        Assert.Contains("The Messages section shows the stored list when it is not empty.", withPromises, StringComparison.Ordinal);

        string ownChoice = HoldAutomaticFireAgainstRuleText.Paragraph(new HoldFireWording(true, false));
        Assert.Contains("List a side only when you choose to leave its units alone.", ownChoice, StringComparison.Ordinal);
        Assert.Contains("Take a side off the list when the side attacks you.", ownChoice, StringComparison.Ordinal);
        Assert.DoesNotContain("agreement", ownChoice, StringComparison.Ordinal);
        Assert.DoesNotContain("promise", ownChoice, StringComparison.Ordinal);

        string messagesOff = HoldAutomaticFireAgainstRuleText.Paragraph(new HoldFireWording(false, false));
        Assert.Contains("The Side Records section shows the stored list when it is not empty.", messagesOff, StringComparison.Ordinal);
        Assert.DoesNotContain("Messages section", messagesOff, StringComparison.Ordinal);
    }

    /// <summary>The talk bullet for holding fire is one line that names the field.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case "the talk bullet is one line that names the field and carries no list marker".</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The bullet follows the promises flag in both forms.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheHoldFireTalkBulletIsOneLine()
    {
        foreach (bool promises in new[] { true, false })
        {
            string bullet = HoldAutomaticFireAgainstRuleText.TalkBullet(promises);
            Assert.Contains("\"holdAutomaticFireAgainst\"", bullet, StringComparison.Ordinal);
            Assert.False(bullet.StartsWith('-'));
            Assert.DoesNotContain('\n', bullet);
        }

        Assert.Contains("A promise to hold fire is kept only when", HoldAutomaticFireAgainstRuleText.TalkBullet(true), StringComparison.Ordinal);
        Assert.Contains("this match allows no deal to stop fighting, so do not offer or trade that as a promise.", HoldAutomaticFireAgainstRuleText.TalkBullet(false), StringComparison.Ordinal);
    }
}
