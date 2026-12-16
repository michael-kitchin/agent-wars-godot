namespace AgentWars.Presentation.Build;

/// <summary>Which build hexes the Build tab lists.</summary>
/// <remarks>
/// <para>Purpose: Narrows the Build tab's rows. All shows every build hex, and Hire shows every hex where the seat can hire.</para>
/// <para>When to use: By the Build tab's filter row and <see cref="BuildTabModel"/>.</para>
/// <para>Expected outcome: One value is chosen at a time.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum BuildTabFilter
{
    /// <summary>Every build hex.</summary>
    /// <remarks>
    /// <para>Purpose: The tab's first view.</para>
    /// <para>When to use: Chosen at the start and by its button.</para>
    /// <para>Expected outcome: Every build hex, and no hire-only hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    All,

    /// <summary>Build hexes that are building and not paused.</summary>
    /// <remarks>
    /// <para>Purpose: Finds the queues that are working.</para>
    /// <para>When to use: Chosen by its button.</para>
    /// <para>Expected outcome: The rows of kind Building.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Building,

    /// <summary>Build hexes whose queue is paused.</summary>
    /// <remarks>
    /// <para>Purpose: Finds the queues that need attention.</para>
    /// <para>When to use: Chosen by its button.</para>
    /// <para>Expected outcome: The rows of kind Paused.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Paused,

    /// <summary>Build hexes with nothing queued.</summary>
    /// <remarks>
    /// <para>Purpose: Finds the hexes that produce nothing.</para>
    /// <para>When to use: Chosen by its button.</para>
    /// <para>Expected outcome: The rows of kind Idle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Idle,

    /// <summary>Every hex where the seat can hire, including hire-only hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Finds where mercenaries can be hired.</para>
    /// <para>When to use: Chosen by its button.</para>
    /// <para>Expected outcome: Every row where the seat can hire.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Hire,
}
