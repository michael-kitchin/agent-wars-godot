namespace AgentWars.Host.Commanders;

/// <summary>The kind of a <see cref="CommanderNewsItem"/>.</summary>
/// <remarks>
/// <para>Purpose: Tells the client which member of the item to read.</para>
/// <para>When to use: Switch on it when an item is read.</para>
/// <para>Expected outcome: Status carries a status, Line a line of the activity log, and Stopped the sentence that says why planning stopped.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum CommanderNewsKind
{
    /// <summary>A commander's status changed.</summary>
    Status,

    /// <summary>A line of the activity log.</summary>
    Line,

    /// <summary>Planning stopped, with the reference's sentence.</summary>
    Stopped,
}
