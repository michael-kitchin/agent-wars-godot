namespace AgentWars.Presentation.Panels;

/// <summary>A tab of the console's rail.</summary>
/// <remarks>
/// <para>Purpose: Names the six tabs. After the playable map only Orders works, and the others show disabled.</para>
/// <para>When to use: By <see cref="ConsoleState"/> and the rail.</para>
/// <para>Expected outcome: One of six values, in rail order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum ConsoleTab
{
    /// <summary>The queued orders.</summary>
    /// <remarks>
    /// <para>Purpose: The only working tab.</para>
    /// <para>When to use: Always, but disabled while observing.</para>
    /// <para>Expected outcome: The four order groups.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Orders,

    /// <summary>The reports of resolved turns.</summary>
    /// <remarks>
    /// <para>Purpose: Comes with the console and panels work.</para>
    /// <para>When to use: Never yet.</para>
    /// <para>Expected outcome: Disabled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Reports,

    /// <summary>The commander settings.</summary>
    /// <remarks>
    /// <para>Purpose: Comes with the console and panels work.</para>
    /// <para>When to use: Never yet.</para>
    /// <para>Expected outcome: Disabled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Command,

    /// <summary>The build queues.</summary>
    /// <remarks>
    /// <para>Purpose: Comes with the console and panels work.</para>
    /// <para>When to use: Never yet.</para>
    /// <para>Expected outcome: Disabled.</para>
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
    /// <para>Purpose: Comes with the console and panels work.</para>
    /// <para>When to use: Never yet.</para>
    /// <para>Expected outcome: Disabled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Forces,
}
