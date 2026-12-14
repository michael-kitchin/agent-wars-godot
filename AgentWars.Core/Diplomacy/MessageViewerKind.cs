namespace AgentWars.Core.Diplomacy;

/// <summary>Who is looking at a message.</summary>
/// <remarks>
/// <para>Purpose: Ports the viewer kinds of <c>sideMessages.ts</c>.</para>
/// <para>When to use: As the viewer of <see cref="SideMessageVisibility.IsVisibleTo"/>.</para>
/// <para>Expected outcome: One value for each kind of viewer.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum MessageViewerKind
{
    /// <summary>An AI commander reading its own talk.</summary>
    /// <remarks>
    /// <para>Purpose: An AI commander reading its own talk.</para>
    /// <para>When to use: As the kind of a viewer.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Commander,

    /// <summary>A human player reading a chat.</summary>
    /// <remarks>
    /// <para>Purpose: A human player reading a chat.</para>
    /// <para>When to use: As the kind of a viewer.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Player,

    /// <summary>A watcher who may read everything.</summary>
    /// <remarks>
    /// <para>Purpose: A watcher who may read everything.</para>
    /// <para>When to use: As the kind of a viewer.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Observer,
}
