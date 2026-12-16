namespace AgentWars.Presentation.Panels;

/// <summary>A tab of the console's rail.</summary>
/// <remarks>
/// <para>Purpose: Names the six tabs. Orders, Reports, Command, Build and Forces work, and Players shows disabled.</para>
/// <para>When to use: By <see cref="ConsoleState"/> and the rail.</para>
/// <para>Expected outcome: One of six values, in rail order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum ConsoleTab
{
    /// <summary>The queued orders.</summary>
    /// <remarks>
    /// <para>Purpose: The seat's queued orders.</para>
    /// <para>When to use: Always, but disabled while observing.</para>
    /// <para>Expected outcome: The four order groups.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Orders,

    /// <summary>The reports of resolved turns.</summary>
    /// <remarks>
    /// <para>Purpose: The log of turn reports, messages and notices.</para>
    /// <para>When to use: Always.</para>
    /// <para>Expected outcome: The reports, newest first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Reports,

    /// <summary>The commander settings.</summary>
    /// <remarks>
    /// <para>Purpose: The commanders' cards and the activity log.</para>
    /// <para>When to use: Always.</para>
    /// <para>Expected outcome: The commanders' status and settings.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Command,

    /// <summary>The build queues.</summary>
    /// <remarks>
    /// <para>Purpose: Every queue the seat owns in one place, with production, credits and unit caps.</para>
    /// <para>When to use: While a seat plays, but not while observing or in a replay.</para>
    /// <para>Expected outcome: A card for each build hex, with filters.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Build,

    /// <summary>The players.</summary>
    /// <remarks>
    /// <para>Purpose: Comes with the console and panels work.</para>
    /// <para>When to use: Never yet.</para>
    /// <para>Expected outcome: Disabled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Players,

    /// <summary>The forces.</summary>
    /// <remarks>
    /// <para>Purpose: The seat's order of battle, grouped by unit type.</para>
    /// <para>When to use: While a seat plays, but not while observing or in a replay.</para>
    /// <para>Expected outcome: A row for each unit, with filters, search and sort.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Forces,
}
