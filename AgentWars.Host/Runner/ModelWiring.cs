using System.Collections.Immutable;
using AgentWars.Core.Commanders;
using AgentWars.Core.Consultations;
using AgentWars.Core.Logging;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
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
    private readonly OpenRouterClient? _client;

    private ModelWiring(OpenRouterClient? client, IReadOnlyDictionary<SeatId, ModelSeat> led, ImmutableArray<DoctrineChoice> doctrines)
    {
        _client = client;
        Led = led;
        Doctrines = doctrines;
    }

    public IReadOnlyDictionary<SeatId, ModelSeat> Led { get; }

    public ImmutableArray<DoctrineChoice> Doctrines { get; }

    public static async Task<ModelWiring> CreateAsync(RunnerOptions options, SeatList seats, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(seats);
        ModelOptions ai = options.Ai;
        Dictionary<SeatId, ModelSeat> led = [];
        DoctrineChoice[] doctrines = [.. seats.Seats.Select(_ => DoctrineChoice.Balanced)];
        if (!ai.UsesModel || options.AiKey is not { } key)
        {
            ApplyDoctrines(seats, ai, doctrines, led);
            return new ModelWiring(null, led, [.. doctrines]);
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
                    var model = new SeatModel(key, modelId, ai.Efforts.IsDefaultOrEmpty ? null : ai.Efforts[index], ai.Sorts.IsDefaultOrEmpty ? ProviderSort.Throughput : ai.Sorts[index]);
                    led[seat.Id] = new ModelSeat(new ModelCommander(client, model, new ConsultSettings()), ai.Consult);
                    GameLog.Info("{0} is led by the model {1}", seat.Id, modelId);
                }

                index++;
            }

            ApplyDoctrines(seats, ai, doctrines, led);
            return new ModelWiring(client, led, [.. doctrines]);
        }
        catch
        {
            client.Dispose();
            throw;
        }
    }

    public void Dispose() => _client?.Dispose();

    private static async Task LoadModelsAsync(OpenRouterClient client, ApiKey key, CancellationToken cancellationToken)
    {
        ModelListResult list = await client.ListModelsAsync(key, cancellationToken).ConfigureAwait(false);
        if (list.Error is { } problem)
        {
            GameLog.Info("The model list could not be loaded, so the baseline request profile is used: {0}", problem);
        }
    }

    // A seat that a model leads gets a random doctrine unless one is chosen, and a scripted seat keeps the balanced doctrine it always had.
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
