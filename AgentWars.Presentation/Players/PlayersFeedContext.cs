namespace AgentWars.Presentation.Players;

/// <summary>What this client is, and the state of the match around it.</summary>
/// <remarks>
/// <para>Purpose: The facts that are not rows: this client's seat and role, the door, the turn and the stand-in.</para>
/// <para>When to use: In a <see cref="PlayersFeed"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="OwnSeat">This client's seat, or null when it holds none.</param>
/// <param name="Hosting">Whether this computer hosts the match.</param>
/// <param name="YouControl">Whether this client has the host's controls.</param>
/// <param name="Dedicated">Whether the host is a program with no player.</param>
/// <param name="DoorOpen">Whether the door is open, which only the hosting computer knows.</param>
/// <param name="JoinAddress">The address that other players join by, or null.</param>
/// <param name="Turn">The turn on screen.</param>
/// <param name="InBattle">Whether a tactical battle is on screen.</param>
/// <param name="StandIn">The stand-in commander's description, or null when none is set up. Only the hosting computer knows it, so a guest passes <see langword="true"/> in <paramref name="StandInUnknown"/>.</param>
/// <param name="StandInUnknown">Whether this client cannot tell if a stand-in is set up, and leaves the host to refuse.</param>
public sealed record PlayersFeedContext(
    int? OwnSeat,
    bool Hosting,
    bool YouControl,
    bool Dedicated,
    bool DoorOpen,
    string? JoinAddress,
    int Turn,
    bool InBattle,
    string? StandIn,
    bool StandInUnknown);
