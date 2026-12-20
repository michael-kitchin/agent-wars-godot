using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Host.Hosting;
using AgentWars.Presentation.Lobby;

namespace AgentWars.Godot.Play;

/// <summary>Opens the lobby of a match that this player hosts from the game.</summary>
/// <remarks>
/// <para>Purpose: Turns the new-game screen's defaults into the host's request, makes the hosted game, and attaches the host player's own client, all on a worker so that no frame waits for it.</para>
/// <para>When to use: When Host multiplayer is chosen on the title screen.</para>
/// <para>Expected outcome: A session whose lobby is open for the host player and, once the door opens, for others. The door stays shut until the player opens it.</para>
/// <para>Exceptions: None thrown to the caller, a failed start is a faulted task.</para>
/// </remarks>
internal static class HostedLobbyStart
{
    /// <summary>The seats of a new lobby: the host player, one more person and an AI seat.</summary>
    private static readonly ImmutableArray<NewLobbySeat> DefaultSeats = [new(true), new(true), new(false, CommanderName: string.Empty)];

    /// <summary>Starts the hosted game on a worker.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the map's summary, builds the request from the solo screen's model so that the options match what a solo match would start with, and attaches the host player.</para>
    /// <para>When to use: By the flow, once.</para>
    /// <para>Expected outcome: The task gives the session. On a failure the game is closed again.</para>
    /// <para>Exceptions: The task faults when the map cannot be read.</para>
    /// </remarks>
    /// <param name="packs">The folder of the map packs.</param>
    /// <param name="maps">The maps installed here.</param>
    /// <param name="matchesFolder">The folder of the match file, or null for the default one.</param>
    /// <param name="cancellationToken">Cancels the start.</param>
    public static Task<HostingMatchSession> BeginAsync(string packs, ImmutableArray<MapSummary> maps, string? matchesFolder, CancellationToken cancellationToken) =>
        Task.Run(async () =>
        {
            LobbyModel model = LobbyModel.Create(maps);
            MapSummary map = model.Map ?? throw new InvalidOperationException("No map is installed.");
            int seats = Math.Clamp(DefaultSeats.Length, 2, map.MaxSides);
            var request = new NewLobbyRequest(
                map,
                [.. DefaultSeats.Take(seats)],
                model.Options.ToMatchSettings(false),
                (uint)System.Security.Cryptography.RandomNumberGenerator.GetInt32(int.MaxValue),
                id => GameMapLoader.Load(packs, id),
                id => maps.FirstOrDefault(candidate => string.Equals(candidate.Id, id, StringComparison.Ordinal)),
                matchesFolder);
            var game = new HostedGame();
            try
            {
                HostedLobbies.BeginNew(game, request);
                return await HostingMatchSession.AttachAsync(game, null, cancellationToken).ConfigureAwait(false);
            }
            catch
            {
                await game.DisposeAsync().ConfigureAwait(false);
                throw;
            }
        }, CancellationToken.None);
}
