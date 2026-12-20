using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Network;
using AgentWars.Core.Seats;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Runner;

/// <summary>Joins a hosted match as one scripted player.</summary>
/// <remarks>
/// <para>Purpose: The join mode. It connects to a host on this machine and plays one seat to the end.</para>
/// <para>When to use: Called by <see cref="MatchRunner"/>.</para>
/// <para>Expected outcome: A line such as <c>seat2 finished 10 turns</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class JoinMatch
{
    /// <summary>How long a joiner keeps looking for a host.</summary>
    /// <remarks>
    /// <para>Purpose: Lets either process start first.</para>
    /// <para>When to use: Passed to <see cref="SocketConnector.ConnectAsync"/>.</para>
    /// <para>Expected outcome: Thirty seconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(30);

    /// <summary>Connects and plays one seat.</summary>
    /// <remarks>
    /// <para>Purpose: Connects to the host, retrying until it listens, then plays the seat named in the options.</para>
    /// <para>When to use: Through <see cref="MatchRunner.RunAsync"/>, in join mode.</para>
    /// <para>Expected outcome: The number of turns played.</para>
    /// </remarks>
    /// <param name="options">The parsed options, which name the seat and the port.</param>
    /// <param name="cancellationToken">Ends the joiner early.</param>
    /// <exception cref="TimeoutException">No host answered within the limit.</exception>
    /// <exception cref="InvalidOperationException">The options name no seat, or the host rejected a request.</exception>
    /// <exception cref="IOException">The connection ended before the match did.</exception>
    /// <exception cref="FormatException">The host sent a line that is not a message.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public static async Task<int> RunAsync(RunnerOptions options, CancellationToken cancellationToken)
    {
        GameLog.Debug("Joining port {0} as {1}", options.Port, options.JoinSeat);
        SeatId seat = options.JoinSeat ?? throw new InvalidOperationException("The join mode needs a seat.");
        HostAddress address = options.Network.Address ?? new HostAddress("127.0.0.1", options.Port);
        var attempt = new SignInAttempt($"Seat {seat.Number}", options.Network.Password, PackFolders.InstalledMapIds(options), null);
        await using var connection = new RemoteConnection(address, attempt, new RemoteConnectionOptions { FirstConnectTimeout = ConnectTimeout });
        RemoteState state = await connection.ConnectAsync(cancellationToken).ConfigureAwait(false);
        if (state.Stage == RemoteStage.Ended)
        {
            // The sentence names no address, and what the host sent in it was cleaned and shortened, so it can be shown as it is.
            throw new JoinRefusedException(state.Message);
        }

        return await LoggedPlayer.PlayAsync(connection, seat, mapId => PackFolders.Load(options, mapId), (mapId, homeSeat) => HomeFor(options, mapId, homeSeat), cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Gives the home that a seat asks for in a lobby.</summary>
    /// <remarks>
    /// <para>Purpose: A scripted player that sits in a lobby takes the home with the seat's own number, as the tests of the lobby do.</para>
    /// <para>When to use: When the lobby shows a seat without a home.</para>
    /// <para>Expected outcome: The home's ID, or null when the map's summary cannot be read or has no such home, so that the host decides.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="options">The options, for the pack folder.</param>
    /// <param name="mapId">The map.</param>
    /// <param name="seat">The seat.</param>
    private static string? HomeFor(RunnerOptions options, string mapId, SeatId seat)
    {
        try
        {
            MapSummary summary = GameMapLoader.ReadSummary(PackFolders.Find(options), mapId);
            return seat.Number >= 1 && seat.Number <= summary.Homes.Length ? summary.Homes[seat.Number - 1].Id : null;
        }
        catch (Exception exception) when (exception is InvalidDataException or IOException or UnauthorizedAccessException or DirectoryNotFoundException)
        {
            GameLog.Info("The homes of the map could not be read ({0})", exception.GetType().Name);
            return null;
        }
    }
}
