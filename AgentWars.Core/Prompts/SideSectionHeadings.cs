namespace AgentWars.Core.Prompts;

/// <summary>The titles of the sections about other sides, tables and the map legend.</summary>
/// <remarks>
/// <para>Purpose: Keeps those titles in one place.</para>
/// <para>When to use: Read by the briefing builders and the tests.</para>
/// <para>Expected outcome: Constants.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SideSectionHeadings
{
    /// <summary>The title <c>Side Records</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Side Records</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string SideRecords = "Side Records";

    /// <summary>The title of the section that shows the messages, stances and agreements of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Names the section for the rule texts that point to it.</para>
    /// <para>When to use: By the hold fire paragraph while messages are on.</para>
    /// <para>Expected outcome: The reference's title.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Messages = "Messages";

    /// <summary>The title <c>Broadcasts</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Broadcasts</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Broadcasts = "Broadcasts";
}
