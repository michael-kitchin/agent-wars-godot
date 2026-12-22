using AgentWars.Core.Logging;
using AgentWars.Host.Clients;
using AgentWars.Host.Hosting;

namespace AgentWars.Godot.Play;

/// <summary>A match that this player hosts from the game, through the game's own client.</summary>
/// <remarks>
/// <para>Purpose: The host player plays through the same messages as a guest, over the in-process transport that <see cref="HostedGame.AttachLocalAsync"/> gives, and keeps the commander controls, the keys and the activity log on this computer.</para>
/// <para>When to use: By the host lobby, which fills in the commander controls. Until then it is a thin shell with the requests of every session.</para>
/// <para>Expected outcome: Closing says goodbye to every guest, in every stage of the hosted game, and finishes the match file before the program ends, because <see cref="SeatRequestSession.Close"/> runs through <see cref="MatchSession.Closings"/>.</para>
/// <para>Exceptions: None from the members. <see cref="AttachAsync"/> throws what <see cref="HostedGame.AttachLocalAsync"/> throws.</para>
/// </remarks>
internal sealed class HostingMatchSession : SeatRequestSession
{
    /// <summary>The hosted game that this player runs.</summary>
    private readonly HostedGame _game;

    /// <summary>The client of the host player's own seat.</summary>
    private readonly SeatClient _client;

    /// <summary>The wait for the lobby's start, which builds the match when it comes.</summary>
    private Task _starter = Task.CompletedTask;

    /// <summary>Joins a hosted game and the client that plays in it.</summary>
    /// <remarks>
    /// <para>Purpose: Holds both so that closing the session closes the game.</para>
    /// <para>When to use: By <see cref="AttachAsync"/>.</para>
    /// <para>Expected outcome: A session.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="game">The hosted game.</param>
    /// <param name="client">The host player's client.</param>
    /// <param name="commanders">The commander controls of this computer, or null when there are none yet.</param>
    private HostingMatchSession(HostedGame game, SeatClient client, ICommanderControls? commanders)
    {
        _game = game;
        _client = client;
        Commanders = commanders;
    }

    /// <inheritdoc />
    public override ICommanderControls? Commanders { get; }

    /// <summary>The hosted game, for the door's controls.</summary>
    /// <remarks>
    /// <para>Purpose: The lobby's Open to players opens and closes the listener of this game.</para>
    /// <para>When to use: By the host's lobby controls.</para>
    /// <para>Expected outcome: The game that closing this session closes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HostedGame Game => _game;

    /// <inheritdoc />
    public override AgentWars.Host.Replay.MatchFileAccess? Files => _game.Run?.Files;

    /// <inheritdoc />
    protected override SeatClient? Client => _client;

    /// <summary>Attaches the host player's own client to a hosted game.</summary>
    /// <remarks>
    /// <para>Purpose: The one way to make the session. The client skips the gate and is never listed as a guest.</para>
    /// <para>When to use: After <see cref="HostedGame.BeginLobby"/> opened a lobby.</para>
    /// <para>Expected outcome: A session whose first update is on its way.</para>
    /// <para>Exceptions: What <see cref="HostedGame.AttachLocalAsync"/> throws.</para>
    /// </remarks>
    /// <param name="game">The hosted game, which the session closes.</param>
    /// <param name="commanders">The commander controls of this computer, or null.</param>
    /// <param name="cancellationToken">Cancels the attach.</param>
    public static async Task<HostingMatchSession> AttachAsync(HostedGame game, ICommanderControls? commanders, CancellationToken cancellationToken)
    {
        var client = new SeatClient(await game.AttachLocalAsync(cancellationToken).ConfigureAwait(false));
        var session = new HostingMatchSession(game, client, commanders);
        session._starter = session.WaitForStartAsync();
        return session;
    }

    /// <summary>Builds the match each time the lobby is started, until one is built.</summary>
    /// <remarks>
    /// <para>Purpose: The lobby only records a start. The game builds the match when something waits for it, as a dedicated host does. A start that could not be built returns to the lobby, so the wait goes on.</para>
    /// <para>When to use: Once, from <see cref="AttachAsync"/>.</para>
    /// <para>Expected outcome: Ends when a match was built or the game closes, which cancels the wait.</para>
    /// <para>Exceptions: None thrown. A close ends it quietly, and any other fault is logged by its type.</para>
    /// </remarks>
    private async Task WaitForStartAsync()
    {
        try
        {
            await Task.Yield();
            HostedRun? run;
            do
            {
                run = await _game.StartMatchAsync().ConfigureAwait(false);
            }
            while (run is null);
        }
        catch (Exception exception) when (exception is OperationCanceledException or ObjectDisposedException)
        {
            // The session closed while the lobby was open.
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            GameLog.Info("The wait for the lobby's start ended with a fault ({0})", exception.GetType().Name);
        }
    }

    /// <summary>Asks the hosted game to open the lobby of another match with the same people, seats and options.</summary>
    /// <remarks>
    /// <para>Purpose: The New match button of the results. The host's own client and every guest then read the lobby from their connections, and a new wait builds the next match when the lobby is started.</para>
    /// <para>When to use: After the match ended, on the main thread. The work runs through the closings that the program waits for.</para>
    /// <para>Expected outcome: The lobby opens, or nothing changes when the game cannot open one.</para>
    /// <para>Exceptions: None thrown. A close during the request ends it quietly.</para>
    /// </remarks>
    public void NewMatch() => MatchSession.Closings.Run(async () =>
    {
        try
        {
            if (_game.Run is { } run)
            {
                // The result arrives a moment before the match has put its players into the waiting room.
                await run.Running.ConfigureAwait(false);
            }

            if (await _game.NewMatchAsync().ConfigureAwait(false))
            {
                _starter = WaitForStartAsync();
            }
        }
        catch (Exception exception) when (exception is OperationCanceledException or ObjectDisposedException or InvalidOperationException)
        {
            GameLog.Info("New match was not opened ({0})", exception.GetType().Name);
        }
    });

    /// <inheritdoc />
    public override bool TryRead(out ClientUpdate? update) => TryReadHeld(out update) || _client.TryRead(out update);

    /// <inheritdoc />
    /// <remarks>The game closes before the client goes, so that the turn the host player left stays open in the file.</remarks>
    protected override async Task CloseAsync()
    {
        await _game.LeaveAsync(_client).ConfigureAwait(false);
        await _starter.ConfigureAwait(false);
    }
}
