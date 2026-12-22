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

    /// <summary>Reads a client's round trip, or null to read the one that its connection measured.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test give round trips to connections that have no heartbeat.</para>
    /// <para>When to use: Only in tests. The session leaves it null.</para>
    /// <para>Expected outcome: The round trip, or null when none is known.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<ClientConnection, TimeSpan?>? RoundTrips { get; init; }

    /// <summary>The rule for handing a seat to an AI commander, or null when the session has none yet.</summary>
    /// <remarks>
    /// <para>Purpose: Lets each row say whether the host would hand its seat over, from the one <see cref="SeatHandovers"/> that applies the request.</para>
    /// <para>When to use: Set by the session, as a callback because the handovers are made after the feed.</para>
    /// <para>Expected outcome: Rows carry <see cref="PlayerRow.CanHandToAi"/> true only for seats the rule accepts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<SeatHandovers?>? Handovers { get; init; }
}
