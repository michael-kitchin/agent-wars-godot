namespace AgentWars.Presentation.Players;

/// <summary>What this client is, and the state of the match around it.</summary>
/// <remarks>
/// <para>Purpose: The facts that are not rows: this client's seat and role, the door, the turn and the stand-in.</para>
/// <para>When to use: In a <see cref="PlayersFeed"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record PlayersFeedContext
{
    /// <summary>This client's seat, or null when it holds none.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies this client's seat, or null when it holds none.</para>
    /// <para>When to use: Set it when a <see cref="PlayersFeedContext"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int? OwnSeat { get; init; }

    /// <summary>Whether this computer hosts the match.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether this computer hosts the match.</para>
    /// <para>When to use: Set it when a <see cref="PlayersFeedContext"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Hosting { get; init; }

    /// <summary>Whether this client has the host's controls.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether this client has the host's controls.</para>
    /// <para>When to use: Set it when a <see cref="PlayersFeedContext"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool YouControl { get; init; }

    /// <summary>Whether the host is a program with no player.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the host is a program with no player.</para>
    /// <para>When to use: Set it when a <see cref="PlayersFeedContext"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Dedicated { get; init; }

    /// <summary>Whether the door is open, which only the hosting computer knows.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the door is open, which only the hosting computer knows.</para>
    /// <para>When to use: Set it when a <see cref="PlayersFeedContext"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool DoorOpen { get; init; }

    /// <summary>The address that other players join by, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the address that other players join by, or null.</para>
    /// <para>When to use: Set it when a <see cref="PlayersFeedContext"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? JoinAddress { get; init; }

    /// <summary>The turn on screen.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the turn on screen.</para>
    /// <para>When to use: Set it when a <see cref="PlayersFeedContext"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Turn { get; init; }

    /// <summary>Whether a tactical battle is on screen.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether a tactical battle is on screen.</para>
    /// <para>When to use: Set it when a <see cref="PlayersFeedContext"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool InBattle { get; init; }

    /// <summary>The stand-in commander's description, or null when none is set up. Only the hosting computer knows it, so a guest passes <see langword="true"/> in <paramref name="StandInUnknown"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the stand-in commander's description, or null when none is set up. Only the hosting computer knows it, so a guest passes <see langword="true"/> in <paramref name="StandInUnknown"/>.</para>
    /// <para>When to use: Set it when a <see cref="PlayersFeedContext"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? StandIn { get; init; }

    /// <summary>Whether this client cannot tell if a stand-in is set up, and leaves the host to refuse.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether this client cannot tell if a stand-in is set up, and leaves the host to refuse.</para>
    /// <para>When to use: Set it when a <see cref="PlayersFeedContext"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool StandInUnknown { get; init; }
}
