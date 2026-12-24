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
/// <param name="FullDetail">Whether the match file keeps every prompt, reply and random draw, from the launch option <c>full-detail=</c>.</param>
internal sealed record HostedLobbyPlan(string Packs, ImmutableArray<MapSummary> Maps, string? MatchesFolder, HostSetupSnapshot Setup, AgentWars.Host.Commanders.ModelShelf? Models, bool FullDetail);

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
            NewLobbyRequest request = RequestOf(plan, map, seats, model.Options.ToMatchSettings(false));
            var game = new HostedGame();
            try
            {
                HostedLobbies.BeginNew(game, request);
                return await HostingMatchSession.AttachAsync(game, new HostedCommanderControls(game), cancellationToken).ConfigureAwait(false);
            }
            catch
            {
                await game.DisposeAsync().ConfigureAwait(false);
                throw;
            }
        }, CancellationToken.None);

    /// <summary>Opens a lobby for a saved match, on a worker.</summary>
    /// <remarks>
    /// <para>Purpose: The host's Load saved match opens the file's match in a lobby, with the hand-overs that the host player chose, so guests can take the seats that are left open.</para>
    /// <para>When to use: When the load dialog is confirmed, or when <c>host=on</c> comes with <c>load=</c>.</para>
    /// <para>Expected outcome: The host's own client attached to a hosted game whose lobby shows the saved match. A refused file or map faults the task, and the game is disposed.</para>
    /// <para>Exceptions: Faults with the storage exception for a file that cannot be opened.</para>
    /// </remarks>
    /// <param name="plan">The map list, the folder and the shared parts.</param>
    /// <param name="file">The saved match's file.</param>
    /// <param name="handover">The seats to hand over.</param>
    /// <param name="keyOf">Gives the key of an AI seat, or null.</param>
    public static Task<HostingMatchSession> BeginLoadedAsync(HostedLobbyPlan plan, string file, LoadHandover handover, Func<AgentWars.Core.Seats.SeatId, AgentWars.Core.ModelCalls.ApiKey?> keyOf) =>
        Task.Run(async () =>
        {
            AgentWars.Core.Storage.MatchFileHeader header = AgentWars.Core.Storage.MatchFileInspector.Inspect(file);
            MapSummary summary = plan.Maps.FirstOrDefault(candidate => string.Equals(candidate.Id, header.MapId, StringComparison.Ordinal))
                ?? throw new AgentWars.Core.Storage.MatchStorageException(AgentWars.Core.Storage.MatchFileMessages.For(AgentWars.Core.Storage.MatchFileProblem.UnknownMap), AgentWars.Core.Storage.MatchFileProblem.UnknownMap);
            AgentWars.Core.Maps.GameMap map = GameMapLoader.Load(plan.Packs, summary.Id);
            string matches = AgentWars.Host.Saving.SavedMatch.FolderOf(plan.MatchesFolder);
            var request = new AgentWars.Host.Saving.MatchLoadRequest(
                file,
                matches,
                [.. handover.ToAi.Select(number => new AgentWars.Core.Seats.SeatId(number))],
                [.. handover.ToHuman.Select(number => new AgentWars.Core.Seats.SeatId(number))],
                _ => map)
            {
                Autosaves = new AgentWars.Core.Storage.AutosaveFolder(matches),
            };
            AgentWars.Host.Saving.OpenedMatch opened = await AgentWars.Host.Saving.SavedMatch.OpenAsync(request, CancellationToken.None).ConfigureAwait(false);
            var game = new HostedGame();
            try
            {
                try
                {
                    HostedLobbies.BeginLoaded(game, opened, summary, keyOf, RequestOf(plan, summary, [], opened.State.Settings));
                }
                catch
                {
                    // Once the lobby has begun, the game gives the file back itself.
                    await opened.DiscardAsync().ConfigureAwait(false);
                    throw;
                }

                return await HostingMatchSession.AttachAsync(game, new HostedCommanderControls(game), CancellationToken.None).ConfigureAwait(false);
            }
            catch
            {
                await game.DisposeAsync().ConfigureAwait(false);
                throw;
            }
        }, CancellationToken.None);

    /// <summary>Gathers what the host player's screen decides for the lobby's matches.</summary>
    /// <remarks>
    /// <para>Purpose: A new lobby and the lobby of a saved match read the commanders, the stand-in and the maps from the same place.</para>
    /// <para>When to use: By both starts.</para>
    /// <para>Expected outcome: A request whose callbacks read the screen's choices when a match is built.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="plan">What the start needs.</param>
    /// <param name="map">The lobby's map.</param>
    /// <param name="seats">The seats of a new lobby, or none for a saved match.</param>
    /// <param name="settings">The match settings.</param>
    private static NewLobbyRequest RequestOf(HostedLobbyPlan plan, MapSummary map, ImmutableArray<NewLobbySeat> seats, AgentWars.Core.State.MatchSettings settings) =>
        new()
        {
            Map = map,
            Seats = seats,
            Settings = settings,
            Seed = (uint)System.Security.Cryptography.RandomNumberGenerator.GetInt32(int.MaxValue),
            LoadMap = id => GameMapLoader.Load(plan.Packs, id),
            FindMap = id => plan.Maps.FirstOrDefault(candidate => string.Equals(candidate.Id, id, StringComparison.Ordinal)),
            MatchesFolder = plan.MatchesFolder,
            Models = plan.Models,
            CommanderFor = plan.Setup.CommanderFor,
            DoctrineFor = plan.Setup.DoctrineFor,
            StandInFor = plan.Setup.StandIn,
            FullDetail = plan.FullDetail,
        };
}
