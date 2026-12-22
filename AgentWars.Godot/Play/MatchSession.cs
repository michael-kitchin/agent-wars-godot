using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Host.Clients;
using AgentWars.Host.Runner;

namespace AgentWars.Godot.Play;

/// <summary>One match that this client hosts and plays in its own process.</summary>
/// <remarks>
/// <para>Purpose: Owns the <see cref="LocalMatch"/> and the <see cref="SeatClient"/> that talks to it, so no widget touches either. The requests are those of <see cref="SeatRequestSession"/>, and the commander controls are the match's own.</para>
/// <para>When to use: Started by the game client after the map has loaded, and closed on every way back to the new-game screen or on exit.</para>
/// <para>Expected outcome: The first update is the opening view. A failed send is logged once and shows up as a closed connection.</para>
/// <para>Exceptions: None from the members. <see cref="StartAsync"/> throws what <see cref="LocalMatch.StartAsync"/> throws.</para>
/// </remarks>
internal sealed class MatchSession : SeatRequestSession
{
    /// <summary>The running match.</summary>
    private readonly LocalMatch _match;

    /// <summary>The client that pairs views with playbacks.</summary>
    private readonly SeatClient _client;

    /// <summary>Wraps a started match.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the match and its client.</para>
    /// <para>When to use: By <see cref="StartAsync"/> and <see cref="LoadAsync"/>.</para>
    /// <para>Expected outcome: A session.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="match">The match.</param>
    /// <param name="client">The client.</param>
    private MatchSession(LocalMatch match, SeatClient client)
    {
        _match = match;
        _client = client;
        Commanders = new LocalCommanderControls(match);
    }

    /// <summary>The matches of this program that are still closing.</summary>
    /// <remarks>
    /// <para>Purpose: A quit waits for them, also for a match that the player left just before, and for a hosted or joined match that is saying goodbye.</para>
    /// <para>When to use: By <see cref="SeatRequestSession.Close"/> and <see cref="ProgramExit"/>.</para>
    /// <para>Expected outcome: One object for the whole program.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static PendingClosings Closings { get; } = new();

    /// <inheritdoc />
    public override ICommanderControls? Commanders { get; }

    /// <inheritdoc />
    public override AgentWars.Host.Replay.MatchFileAccess? Files => _match.Files;

    /// <inheritdoc />
    protected override SeatClient? Client => _client;

    /// <summary>Starts a match and takes the human seat, or observes.</summary>
    /// <remarks>
    /// <para>Purpose: The client's one way to begin a match. It shares the map that the caller has loaded, and takes the seat that the request gives to a person.</para>
    /// <para>When to use: On a worker thread, after the map and its terrain are ready.</para>
    /// <para>Expected outcome: A session whose first update is on its way.</para>
    /// <para>Exceptions: Whatever <see cref="LocalMatch.StartAsync"/> throws, such as an argument exception for two humans.</para>
    /// </remarks>
    /// <param name="request">The seats, the seed and the match folder.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="observe">Whether every seat is scripted and this client only watches.</param>
    /// <param name="cancellationToken">Cancels the start.</param>
    public static async Task<MatchSession> StartAsync(LocalMatchRequest request, GameMap map, bool observe, CancellationToken cancellationToken)
    {
        LocalMatch match = await LocalMatch.StartAsync(request, map, cancellationToken).ConfigureAwait(false);
        return await TakeSeatAsync(match, observe ? null : HumanSeatOf(request)).ConfigureAwait(false);
    }

    /// <summary>Goes on with a saved match and takes its seat.</summary>
    /// <remarks>
    /// <para>Purpose: Loads the match, then claims the seat of its human player. A match with no human seat is observed.</para>
    /// <para>When to use: In the background, after the file was opened.</para>
    /// <para>Expected outcome: A running session. The match owns the database and disposes it, also when this call fails.</para>
    /// <para>Exceptions: The load's exceptions, such as an argument exception for more than one active human seat.</para>
    /// </remarks>
    /// <param name="load">The opened match and its commanders.</param>
    /// <param name="cancellationToken">Cancels the start.</param>
    public static async Task<MatchSession> LoadAsync(LocalMatchLoad load, CancellationToken cancellationToken)
    {
        LocalMatch match = await LocalMatch.LoadAsync(load, cancellationToken).ConfigureAwait(false);
        return await TakeSeatAsync(match, match.HumanSeat).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public override bool TryRead(out ClientUpdate? update) => _client.TryRead(out update);

    /// <inheritdoc />
    /// <remarks>The match ends before the client goes, so that the turn the player left stays open in the file.</remarks>
    protected override Task CloseAsync() => _match.LeaveAsync(_client);

    /// <summary>Names the seat that a request gives to a person.</summary>
    /// <remarks>
    /// <para>Purpose: The seat comes from the request and not from a fixed number, so a request may seat the person anywhere.</para>
    /// <para>When to use: By <see cref="StartAsync"/>.</para>
    /// <para>Expected outcome: The number of the first human seat, counted from one, or null for a request with none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The request.</param>
    private static SeatId? HumanSeatOf(LocalMatchRequest request)
    {
        ImmutableArray<SeatRequest> seats = request.Seats;
        for (int index = 0; index < seats.Length; index++)
        {
            if (seats[index].Kind == SeatKind.Human)
            {
                return new SeatId(index + 1);
            }
        }

        return null;
    }

    /// <summary>Joins a client to a started match, claiming a seat or observing.</summary>
    /// <remarks>
    /// <para>Purpose: Both ways of beginning a match end the same way, and a failure must free the match.</para>
    /// <para>When to use: By <see cref="StartAsync"/> and <see cref="LoadAsync"/>.</para>
    /// <para>Expected outcome: A session. On a failure the client and the match are disposed and the exception is rethrown.</para>
    /// <para>Exceptions: Whatever the first request throws.</para>
    /// </remarks>
    /// <param name="match">The started match.</param>
    /// <param name="seat">The seat to claim, or null to observe.</param>
    private static async Task<MatchSession> TakeSeatAsync(LocalMatch match, SeatId? seat)
    {
        var client = new SeatClient(match.Client);
        try
        {
            if (seat is { } own)
            {
                await client.ClaimAsync(own).ConfigureAwait(false);
            }
            else
            {
                await client.ObserveAsync(null).ConfigureAwait(false);
            }
        }
        catch
        {
            await client.DisposeAsync().ConfigureAwait(false);
            await match.DisposeAsync().ConfigureAwait(false);
            throw;
        }

        return new MatchSession(match, client);
    }
}
