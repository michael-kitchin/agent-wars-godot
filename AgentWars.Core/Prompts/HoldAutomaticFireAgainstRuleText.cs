using AgentWars.Core.Logging;

namespace AgentWars.Core.Prompts;

/// <summary>The paragraph that teaches the hold fire field.</summary>
/// <remarks>
/// <para>Purpose: Keeps the wording for a match without messages.</para>
/// <para>When to use: Read by the answer format.</para>
/// <para>Expected outcome: A static method.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HoldAutomaticFireAgainstRuleText
{
    /// <summary>Writes the hold fire paragraph for a match without messages.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches the field and its limits.</para>
    /// <para>When to use: Called when the answer format is written.</para>
    /// <para>Expected outcome: One paragraph for a turn that names the Side Records section.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static string Paragraph()
    {
        GameLog.Trace("Writing the hold automatic fire against paragraph");
        return "Optional \"holdAutomaticFireAgainst\": a list of side codes from the Sides table. Your units hold automatic fire against every side in this list. Automatic fire is this: a unit of yours that has a legal shot and no attack order from you fires on its own at the nearest enemy, also on a turn you are not consulted for. Against a listed side it does not. The one exception is a world-map hex that also holds a unit of a side you have not listed: automatic fire can pick that hex, and its hits can fall on units of a listed side there. Only automatic fire stops: your units still return fire, they still fight units in the same hex or cell, and an attack you order against a listed side still fires. List a side only when you choose to leave its units alone. A listed side can still fire at your units on its own, so listing a side you are fighting, or every side, gives up shots and protects nothing. Take a side off the list when the side attacks you. Against every other side, the nearest enemy is not always the best target, so keep ordering your own attacks. The list is stored and holds on the world map and in battles until you change it. A list of codes replaces the stored list. Send [\"none\"] to stop holding automatic fire against every side. Omit the field or send an empty list to keep the stored list. The " + SideSectionHeadings.SideRecords + " section shows the stored list when it is not empty. You cannot list Neutral or your own side.";
    }
}
