using AgentWars.Presentation.Players;

namespace AgentWars.Presentation.Panels;

/// <summary>Holds the facts that decide whether Save game and Load game may be used.</summary>
/// <remarks>
/// <para>Purpose: The client copies what it knows into this record, and <see cref="SaveLoadAvailability"/> decides.</para>
/// <para>When to use: Each time the game menu or the new-game screen is shown.</para>
/// <para>Expected outcome: A plain record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="MatchLoaded">Whether a match is loaded, running or finished.</param>
/// <param name="MatchOver">Whether the loaded match has ended.</param>
/// <param name="Resolving">Whether Ready or a beat is in flight or its playback runs.</param>
/// <param name="NewGameScreenOver">Whether the new-game screen is open over the match.</param>
/// <param name="Kind">Whether the match is solo, or this player is the guest or the host of a match between computers.</param>
/// <param name="ReplayOn">Whether the replay is on.</param>
public sealed record SaveLoadInput(bool MatchLoaded, bool MatchOver, bool Resolving, bool NewGameScreenOver, LeaveKind Kind, bool ReplayOn)
{
    /// <summary>Gets whether this computer hosts the network game of the match, also while no guest is connected.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="Kind"/> reads Solo for a hosted match until another human seat is held, so the host's own rules need this fact.</para>
    /// <para>When to use: Set by the client from its session.</para>
    /// <para>Expected outcome: False for solo play and for a guest.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Hosted { get; init; }

    /// <summary>Gets whether this computer hosts the match, by the flag or by holding guests.</summary>
    public bool IsHost => Hosted || Kind == LeaveKind.HostWithGuests;
}
