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
        return new HostingMatchSession(game, client, commanders);
    }

    /// <inheritdoc />
    public override bool TryRead(out ClientUpdate? update) => _client.TryRead(out update);

    /// <inheritdoc />
    protected override async Task CloseAsync()
    {
        await _client.DisposeAsync().ConfigureAwait(false);
        await _game.CloseAsync().ConfigureAwait(false);
    }
}
