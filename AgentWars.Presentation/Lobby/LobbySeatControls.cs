namespace AgentWars.Presentation.Lobby;

/// <summary>What this client may do with one seat.</summary>
/// <remarks>
/// <para>Purpose: The role rules of the lobby, worked out once, so that the screen enables a control by reading a flag.</para>
/// <para>When to use: In a <see cref="LobbySeatRow"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record LobbySeatControls
{
    /// <summary>Take this open human seat.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies take this open human seat.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatControls"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanTake { get; init; }

    /// <summary>Give up this seat, which is the client's own.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies give up this seat, which is the client's own.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatControls"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanLeave { get; init; }

    /// <summary>Pick the home region of this seat.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies pick the home region of this seat.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatControls"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanPickHome { get; init; }

    /// <summary>Change the name of the player of this seat.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies change the name of the player of this seat.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatControls"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanRename { get; init; }

    /// <summary>Swap Human, AI and closed.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies swap Human, AI and closed.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatControls"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanChangeKind { get; init; }

    /// <summary>Only the swap of a human seat to an AI seat, as in a loaded match.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies only the swap of a human seat to an AI seat, as in a loaded match.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatControls"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanHandToAi { get; init; }

    /// <summary>Set the commander of this AI seat.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies set the commander of this AI seat.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatControls"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanSetCommander { get; init; }

    /// <summary>Release this seat from its away player.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies release this seat from its away player.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatControls"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanRelease { get; init; }

    /// <summary>Remove the connected or away player of this seat.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies remove the connected or away player of this seat.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatControls"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanRemove { get; init; }
}
