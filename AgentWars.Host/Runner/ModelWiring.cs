using System.Collections.Immutable;
using AgentWars.Core.Commanders;
using AgentWars.Core.Consultations;
using AgentWars.Core.Logging;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Host.Commanders;
using AgentWars.Host.Sessions;

namespace AgentWars.Host.Runner;

/// <summary>The model client and the model-led seats of one match.</summary>
/// <remarks>
/// <para>Purpose: Makes the one OpenRouter client of the match when a model is named, loads the model list once so each seat gets its request profile, and builds the commander of each model-led seat. A match with no model makes no client and no request.</para>
/// <para>When to use: Make one with <see cref="CreateAsync"/> before the session, and dispose it after the match.</para>
/// <para>Expected outcome: <see cref="Led"/> holds the seats a model leads, and <see cref="Doctrines"/> one choice for each seat.</para>
/// <para>Exceptions: An operation canceled exception when the token is canceled while the list loads.</para>
/// </remarks>
internal sealed class ModelWiring : IDisposable
{
    /// <summary>The match's model client.</summary>
    /// <remarks>
    /// <para>Purpose: Kept so it can be disposed after the match.</para>
    /// <para>When to use: By <see cref="Dispose"/>.</para>
    /// <para>Expected outcome: Null when no model is named.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly OpenRouterClient? _client;

    /// <summary>Keeps the parts.</summary>
    /// <remarks>
    /// <para>Purpose: Only <see cref="CreateAsync"/> makes one, because the model list has to load first.</para>
    /// <para>When to use: At the end of <see cref="CreateAsync"/>.</para>
    /// <para>Expected outcome: An object that owns the client.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client, or null when no model is named.</param>
    /// <param name="led">The seats that a model leads.</param>
    /// <param name="doctrines">The doctrine choice of each seat.</param>
    private ModelWiring(OpenRouterClient? client, IReadOnlyDictionary<SeatId, ModelSeat> led, ImmutableArray<DoctrineChoice> doctrines, IReadOnlyDictionary<SeatId, CommanderSetup> setups, CommanderStatusBoard board)
    {
        _client = client;
        Led = led;
        Doctrines = doctrines;
        Setups = setups;
        Board = board;
    }

    /// <summary>Gets the setup of every model-led seat.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the session's roster name each seat's model for the match file.</para>
    /// <para>When to use: Pass it on through the commander options.</para>
    /// <para>Expected outcome: One setup for each led seat, and none when no model leads.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyDictionary<SeatId, CommanderSetup> Setups { get; }

    /// <summary>Gets the board that counts the cost of each seat's model calls.</summary>
    /// <remarks>
    /// <para>Purpose: A console match has no screen, but the cost of each AI seat still goes into its statistics and its file.</para>
    /// <para>When to use: Pass it on through the commander options.</para>
    /// <para>Expected outcome: A board with no news, whose watchers are on every led seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CommanderStatusBoard Board { get; }

    /// <summary>Gets the model calls that the led seats use.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the roster put a changed setup to work.</para>
    /// <para>When to use: Pass it on through the commander options.</para>
    /// <para>Expected outcome: Null when no model leads.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IModelCalls? Calls => _client;

    /// <summary>The seats that a model leads.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the session which AI seats to consult a model for.</para>
    /// <para>When to use: When the session is made.</para>
    /// <para>Expected outcome: Empty when every AI seat is scripted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyDictionary<SeatId, ModelSeat> Led { get; }

    /// <summary>The doctrine choice of each seat.</summary>
    /// <remarks>
    /// <para>Purpose: Goes into the new match.</para>
    /// <para>When to use: When the match is made.</para>
    /// <para>Expected outcome: One entry for each seat in seat order, humans included.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<DoctrineChoice> Doctrines { get; }

    /// <summary>Makes the client and the commanders of a match.</summary>
    /// <remarks>
    /// <para>Purpose: The client is made only when a model is named, so a match without one sends no request. A model list that cannot be loaded leaves every model with the baseline profile.</para>
    /// <para>When to use: Once, before the session.</para>
    /// <para>Expected outcome: The wiring. The caller disposes it after the match.</para>
    /// <para>Exceptions: An operation canceled exception when the token is canceled while the list loads.</para>
    /// </remarks>
    /// <param name="options">The options of the match, with the key when a model is named.</param>
    /// <param name="seats">The seats of the match.</param>
    /// <param name="cancellationToken">Cancels the loading of the list.</param>
    public static async Task<ModelWiring> CreateAsync(RunnerOptions options, SeatList seats, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(seats);
        ModelOptions ai = options.Ai;
        Dictionary<SeatId, ModelSeat> led = [];
        Dictionary<SeatId, CommanderSetup> setups = [];
        var board = new CommanderStatusBoard(null, TimeProvider.System) { LogsFailures = true };
        DoctrineChoice[] doctrines = [.. seats.Seats.Select(_ => DoctrineChoice.Balanced)];
        if (!ai.UsesModel || options.AiKey is not { } key)
        {
            ApplyDoctrines(seats, ai, doctrines, led);
            return new ModelWiring(await StandInClientAsync(options.StandInKey, options.ModelServiceAddress, cancellationToken).ConfigureAwait(false), led, [.. doctrines], setups, board);
        }

        var client = new OpenRouterClient(options.ModelServiceAddress);
        try
        {
            await LoadModelsAsync(client, key, cancellationToken).ConfigureAwait(false);
            int index = 0;
            foreach (Seat seat in seats.Seats.Where(seat => seat.Kind == SeatKind.Ai))
            {
                if (ai.Models[index] is { } modelId)
                {
                    var setup = new CommanderSetup(key, modelId, ai.Efforts.IsDefaultOrEmpty ? null : ai.Efforts[index], ai.Sorts.IsDefaultOrEmpty ? ProviderSort.Throughput : ai.Sorts[index]);
                    led[seat.Id] = SeatLeads.Lead(client, setup, ai.Consult, new SeatWatcher(seat.Id, board));
                    setups[seat.Id] = setup;
                    GameLog.Info("{0} is led by the model {1}", seat.Id, modelId);
                }

                index++;
            }

            ApplyDoctrines(seats, ai, doctrines, led);
            return new ModelWiring(client, led, [.. doctrines], setups, board);
        }
        catch
        {
            client.Dispose();
            throw;
        }
    }

    /// <summary>Wires the models of a loaded match.</summary>
    /// <remarks>
    /// <para>Purpose: Builds a model seat for each setup that can plan, with one client, and keeps the setups that cannot plan, so that a stored model with no key is still named by the file.</para>
    /// <para>When to use: By the load of the console, after the seats' effective settings are known.</para>
    /// <para>Expected outcome: No client is made when no setup can plan. The doctrines are empty, because a loaded match keeps the stored ones.</para>
    /// <para>Exceptions: None of its own.</para>
    /// </remarks>
    /// <param name="setups">The setup of each AI seat that has a model, with the key or without.</param>
    /// <param name="mode">When the models are consulted.</param>
    /// <param name="address">The model service's address, or null for the real one.</param>
    /// <param name="cancellationToken">Cancels the model list's load.</param>
    public static async Task<ModelWiring> CreateLoadedAsync(IReadOnlyDictionary<SeatId, CommanderSetup> setups, ConsultMode mode, Uri? address, CancellationToken cancellationToken, ApiKey? standInKey = null)
    {
        ArgumentNullException.ThrowIfNull(setups);
        var board = new CommanderStatusBoard(null, TimeProvider.System) { LogsFailures = true };
        Dictionary<SeatId, ModelSeat> led = [];
        KeyValuePair<SeatId, CommanderSetup>[] able = [.. setups.Where(pair => pair.Value.CanPlan)];
        if (able.Length == 0)
        {
            return new ModelWiring(await StandInClientAsync(standInKey, address, cancellationToken).ConfigureAwait(false), led, [], setups, board);
        }

        var client = new OpenRouterClient(address);
        try
        {
            await LoadModelsAsync(client, able[0].Value.Key!, cancellationToken).ConfigureAwait(false);
            foreach ((SeatId seat, CommanderSetup setup) in able)
            {
                led[seat] = SeatLeads.Lead(client, setup, mode, new SeatWatcher(seat, board));
            }

            return new ModelWiring(client, led, [], setups, board);
        }
        catch
        {
            client.Dispose();
            throw;
        }
    }

    /// <summary>Disposes the client.</summary>
    /// <remarks>
    /// <para>Purpose: Closes its connections.</para>
    /// <para>When to use: After the match has ended.</para>
    /// <para>Expected outcome: No more calls can be made. Does nothing when there is no client.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <summary>Makes the model client that only the stand-in commander needs, when a stand-in model is named.</summary>
    /// <remarks>
    /// <para>Purpose: With no AI seat led by a model, the stand-in still needs a client to call its model.</para>
    /// <para>When to use: When no seat is led by a model at the start.</para>
    /// <para>Expected outcome: Null when there is no stand-in key, otherwise a client whose model list was asked for with that key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="key">The stand-in's key, or null.</param>
    /// <param name="address">The address of a model server for a test, or null.</param>
    /// <param name="cancellationToken">Cancels the request for the model list.</param>
    private static async Task<OpenRouterClient?> StandInClientAsync(ApiKey? key, Uri? address, CancellationToken cancellationToken)
    {
        if (key is null)
        {
            return null;
        }

        var client = new OpenRouterClient(address);
        try
        {
            await LoadModelsAsync(client, key, cancellationToken).ConfigureAwait(false);
            return client;
        }
        catch
        {
            client.Dispose();
            throw;
        }
    }

    public void Dispose() => _client?.Dispose();

    /// <summary>Loads the model list.</summary>
    /// <remarks>
    /// <para>Purpose: The request profile of each model comes from it.</para>
    /// <para>When to use: Once, before the first consultation.</para>
    /// <para>Expected outcome: The client remembers the models. A failure is logged and does not stop the match.</para>
    /// <para>Exceptions: An operation canceled exception when the token is canceled.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    /// <param name="key">The key.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    private static async Task LoadModelsAsync(OpenRouterClient client, ApiKey key, CancellationToken cancellationToken)
    {
        ModelListResult list = await client.ListModelsAsync(key, cancellationToken).ConfigureAwait(false);
        if (list.Error is { } problem)
        {
            GameLog.Info("The model list could not be loaded, so the baseline request profile is used: {0}", problem);
        }
    }

    /// <summary>Fills in the doctrine of each AI seat.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that a model leads gets a random doctrine unless one is chosen, and a scripted seat keeps the balanced doctrine it always had.</para>
    /// <para>When to use: After the led seats are known.</para>
    /// <para>Expected outcome: The entries of the AI seats are set, and those of human seats are left alone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seats">The seats of the match.</param>
    /// <param name="ai">The model options.</param>
    /// <param name="doctrines">One entry for each seat, changed in place.</param>
    /// <param name="led">The seats that a model leads.</param>
    private static void ApplyDoctrines(SeatList seats, ModelOptions ai, DoctrineChoice[] doctrines, Dictionary<SeatId, ModelSeat> led)
    {
        int index = 0;
        foreach (Seat seat in seats.Seats.Where(seat => seat.Kind == SeatKind.Ai))
        {
            DoctrineChoice? chosen = ai.Doctrines.IsDefaultOrEmpty ? null : ai.Doctrines[index];
            doctrines[seat.Id.Number - 1] = chosen ?? (led.ContainsKey(seat.Id) ? DoctrineChoice.Random : DoctrineChoice.Balanced);
            index++;
        }
    }
}
