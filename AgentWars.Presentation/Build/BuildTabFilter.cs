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
    All,

    /// <summary>Build hexes that are building and not paused.</summary>
    Building,

    /// <summary>Build hexes whose queue is paused.</summary>
    Paused,

    /// <summary>Build hexes with nothing queued.</summary>
    Idle,

    /// <summary>Every hex where the seat can hire, including hire-only hexes.</summary>
    Hire,
}
