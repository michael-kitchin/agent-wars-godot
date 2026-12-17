using AgentWars.Core.Diplomacy;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Prompts;

/// <summary>The paragraph that teaches the hold fire field.</summary>
/// <remarks>
/// <para>Purpose: Keeps the wording of the field in a match with messages and in one without.</para>
/// <para>When to use: Read by the answer format, and by the system prompt of the diplomacy step.</para>
/// <para>Expected outcome: Static methods.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HoldAutomaticFireAgainstRuleText
{
    /// <summary>Writes the hold fire paragraph of the answer format.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches the field and its limits. Ports <c>buildHoldAutomaticFireAgainstParagraph</c>, for a turn.</para>
    /// <para>When to use: Called when the answer format is written.</para>
    /// <para>Expected outcome: One paragraph. With no wording it is the paragraph of a match without messages: it names the Side Records section and speaks of no promise. While promises are allowed it says to list a side to keep an agreement or a promise, and while the Messages section is shown it names that section.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="wording">What the paragraph may say, or null for the wording of a match without messages.</param>
    /// <param name="period">The word for one round of play, turn or beat.</param>
    public static string Paragraph(HoldFireWording? wording = null, string period = "turn")
    {
        GameLog.Trace("Writing the hold automatic fire against paragraph");
        bool promises = wording?.PromisesAllowed ?? false;
        string listWhen = promises ? "List a side only to keep an agreement or a promise to hold fire toward it." : "List a side only when you choose to leave its units alone.";
        string removeWhen = promises ? "Take a side off the list when that agreement ends or the side attacks you." : "Take a side off the list when the side attacks you.";
        string listSection = wording?.MessagesSectionShown ?? false ? SideSectionHeadings.Messages : SideSectionHeadings.SideRecords;
        return "Optional \"holdAutomaticFireAgainst\": a list of side codes from the Sides table. Your units hold automatic fire against every side in this list. Automatic fire is this: a unit of yours that has a legal shot and no attack order from you fires on its own at the nearest enemy, also on a " + period + " you are not consulted for. Against a listed side it does not. The one exception is a world-map hex that also holds a unit of a side you have not listed: automatic fire can pick that hex, and its hits can fall on units of a listed side there. Only automatic fire stops: your units still return fire, they still fight units in the same hex or cell, and an attack you order against a listed side still fires. "
            + listWhen
            + " A listed side can still fire at your units on its own, so listing a side you are fighting, or every side, gives up shots and protects nothing. "
            + removeWhen
            + " Against every other side, the nearest enemy is not always the best target, so keep ordering your own attacks. The list is stored and holds on the world map and in battles until you change it. A list of codes replaces the stored list. Send [\"none\"] to stop holding automatic fire against every side. Omit the field or send an empty list to keep the stored list. The "
            + listSection
            + " section shows the stored list when it is not empty. You cannot list Neutral or your own side.";
    }

    /// <summary>Writes the bullet of the diplomacy step about holding automatic fire.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>holdAutomaticFireAgainstTalkBullet</c>. Says how a promise to hold fire is kept, or that the match allows none.</para>
    /// <para>When to use: By the system prompt of the diplomacy step.</para>
    /// <para>Expected outcome: One bullet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="promisesAllowed">Whether a promise to hold fire is allowed.</param>
    public static string TalkBullet(bool promisesAllowed)
    {
        string middle = promisesAllowed
            ? "A promise to hold fire is kept only when your orders give no attack against that side and list it in \"holdAutomaticFireAgainst\"."
            : "You can stop that against a side by listing it in \"holdAutomaticFireAgainst\", but this match allows no deal to stop fighting, so do not offer or trade that as a promise.";
        return $"Your units fire on their own at the nearest enemy in range when you give them no attack order. {middle} You set that list in your orders step, not here. The Holding automatic fire section, when present, shows the sides you hold automatic fire against.";
    }
}
