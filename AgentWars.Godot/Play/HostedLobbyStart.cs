using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Host.Hosting;
using AgentWars.Presentation.Lobby;

namespace AgentWars.Godot.Play;

/// <summary>What a hosted lobby needs from this computer.</summary>
/// <remarks>
/// <para>Purpose: Bundles the packs, the installed maps, the folder of the match file, the host player's commander choices and the model list, so that the start takes few arguments.</para>
/// <para>When to use: Built by the join flow when the host player opens a lobby.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Packs">The folder of the map packs.</param>
/// <param name="Maps">The maps installed here.</param>
/// <param name="MatchesFolder">The folder of the match file, or null for the default one.</param>
/// <param name="Setup">The commander choices, copied for the host's threads.</param>
/// <param name="Models">The model list that AI commanders call, or null.</param>
internal sealed record HostedLobbyPlan(string Packs, ImmutableArray<MapSummary> Maps, string? MatchesFolder, HostSetupSnapshot Setup, AgentWars.Host.Commanders.ModelShelf? Models);

/// <summary>Opens the lobby that the host player of the game hosts.</summary>
/// <remarks>
/// <para>Purpose: Builds the hosted game with a lobby of a new match whose seats the host player edits: the host's seat, a second human seat and an AI seat, and closed seats up to the most that any installed map takes, which Add a seat opens.</para>
/// <para>When to use: When the host player opens a lobby from the title screen.</para>
/// <para>Expected outcome: A session that holds the host player's own client, the hosted game and the wait for the lobby's start.</para>
/// <para>Exceptions: <see cref="InvalidOperationException"/> when no map is installed.</para>
/// </remarks>
internal static class HostedLobbyStart
{
    /// <summary>The seats that a new lobby opens with.</summary>
    private static readonly ImmutableArray<NewLobbySeat> DefaultSeats = [new(true), new(true), new(false, CommanderName: string.Empty)];

    /// <summary>Begins the hosted game and its lobby.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the lobby on a worker, since reading the packs list can take a moment.</para>
    /// <para>When to use: Once for each lobby.</para>
    /// <para>Expected outcome: A session that waits for the start of the lobby.</para>
    /// <para>Exceptions: Faults the task when the lobby cannot be opened.</para>
    /// </remarks>
    /// <param name="plan">What the lobby needs from this computer.</param>
    /// <param name="cancellationToken">Cancels the start.</param>
    public static Task<HostingMatchSession> BeginAsync(HostedLobbyPlan plan, CancellationToken cancellationToken) =>
        Task.Run(async () =>
        {
            LobbyModel model = LobbyModel.Create(plan.Maps);
            MapSummary map = model.Map ?? throw new InvalidOperationException("No map is installed.");
            int live = Math.Clamp(DefaultSeats.Length, 2, map.MaxSides);
            int total = Math.Max(live, plan.Maps.Max(candidate => candidate.MaxSides));
            ImmutableArray<NewLobbySeat> seats = [.. DefaultSeats.Take(live), .. Enumerable.Repeat(new NewLobbySeat(true, Closed: true), total - live)];
            var request = new NewLobbyRequest(
                map,
                seats,
                model.Options.ToMatchSettings(false),
                (uint)System.Security.Cryptography.RandomNumberGenerator.GetInt32(int.MaxValue),
                id => GameMapLoader.Load(plan.Packs, id),
                id => plan.Maps.FirstOrDefault(candidate => string.Equals(candidate.Id, id, StringComparison.Ordinal)),
                plan.MatchesFolder)
            {
                Models = plan.Models,
                CommanderFor = plan.Setup.CommanderFor,
                DoctrineFor = plan.Setup.DoctrineFor,
                StandInFor = plan.Setup.StandIn,
            };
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
