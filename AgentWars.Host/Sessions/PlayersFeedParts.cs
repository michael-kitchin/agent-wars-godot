using AgentWars.Host.Connections;

namespace AgentWars.Host.Sessions;

/// <summary>What <see cref="PlayersFeed"/> reads.</summary>
/// <remarks>
/// <para>Purpose: Keeps the feed's constructor short.</para>
/// <para>When to use: Made once, by the session.</para>
/// <para>Expected outcome: Every member is set.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record PlayersFeedParts
{
    /// <summary>Who holds each seat.</summary>
    public required SeatClaims Claims { get; init; }

    /// <summary>Who watches.</summary>
    public required Observers Observers { get; init; }

    /// <summary>The register of signed-in players.</summary>
    public required PlayerRegister Players { get; init; }

    /// <summary>Who may use the host's controls.</summary>
    public required HostControl Control { get; init; }

    /// <summary>The session's clock.</summary>
    public required TimeProvider Time { get; init; }

    /// <summary>Reads every attached client.</summary>
    public required Func<IReadOnlyList<ClientConnection>> Clients { get; init; }

    /// <summary>Posts a <see cref="FeedWake"/> to the loop, and never blocks.</summary>
    public required Action Wake { get; init; }
}
