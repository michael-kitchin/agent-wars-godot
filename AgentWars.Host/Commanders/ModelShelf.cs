using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.ModelCalls;

namespace AgentWars.Host.Commanders;

/// <summary>Holds the client that lists models, and the last list.</summary>
/// <remarks>
/// <para>Purpose: The commander popover shows the models that OpenRouter offers, with their efforts, prices and descriptions. One shelf owns the one client that asks, and the list that came back.</para>
/// <para>When to use: One per client process. Tests give it the address of a server on this machine.</para>
/// <para>Expected outcome: <see cref="Models"/> holds the last good list, and a failed or cancelled refresh keeps it. No error text holds a key.</para>
/// <para>Exceptions: None from the members, except the cancellation that <see cref="RefreshAsync"/> reports.</para>
/// </remarks>
public sealed class ModelShelf : IDisposable
{
    /// <summary>Guards the list, which a refresh replaces on another thread while the popover reads it.</summary>
    private readonly object _gate = new();

    /// <summary>The value behind <see cref="Models"/>: the last good list.</summary>
    private ImmutableArray<OpenRouterModel> _models = [];

    /// <summary>The client that lists the models and, later, calls them.</summary>
    /// <remarks>
    /// <para>Purpose: The same client serves the list and the seats that a model leads, so its notes on each model's quirks are shared.</para>
    /// <para>When to use: By <c>SeatLeads</c> when a match is wired.</para>
    /// <para>Expected outcome: A client that lives until the shelf is disposed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public OpenRouterClient Client { get; }

    /// <summary>The last list that came back.</summary>
    /// <remarks>
    /// <para>Purpose: The popover reads it without asking again.</para>
    /// <para>When to use: After a refresh.</para>
    /// <para>Expected outcome: Empty until a refresh succeeds, ordered by lower-cased name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<OpenRouterModel> Models
    {
        get
        {
            lock (_gate)
            {
                return _models;
            }
        }
    }

    /// <summary>Makes a shelf with a new client.</summary>
    /// <remarks>
    /// <para>Purpose: Starts with no list.</para>
    /// <para>When to use: Once, when the client starts.</para>
    /// <para>Expected outcome: A shelf that has called nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="address">The service's address, or null for OpenRouter. Tests give a loopback address.</param>
    public ModelShelf(Uri? address = null)
    {
        Client = new OpenRouterClient(address);
    }

    /// <summary>Asks for the model list again.</summary>
    /// <remarks>
    /// <para>Purpose: The refresh button of the popover.</para>
    /// <para>When to use: When the player asks, with a key.</para>
    /// <para>Expected outcome: A list result, whose error text has the key replaced by its placeholder. A good list replaces <see cref="Models"/>, and an error keeps the old one.</para>
    /// <para>Exceptions: <see cref="OperationCanceledException"/> when <paramref name="cancellationToken"/> is cancelled, with the old list kept.</para>
    /// </remarks>
    /// <param name="key">The key to ask with.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The result.</returns>
    public async Task<ModelListResult> RefreshAsync(ApiKey key, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(key);
        ModelListResult result = await Client.ListModelsAsync(key, cancellationToken).ConfigureAwait(false);
        if (result.Error is { } error)
        {
            GameLog.Info("The model list could not be loaded");
            return ModelListResult.Failure(key.Redact(error));
        }

        lock (_gate)
        {
            _models = result.Models ?? [];
        }

        GameLog.Info("The model list holds {0} models", result.Models?.Length ?? 0);
        return result;
    }

    /// <summary>Finds a model in the last list.</summary>
    /// <remarks>
    /// <para>Purpose: The popover needs the efforts and the description of the chosen model.</para>
    /// <para>When to use: When a model is shown.</para>
    /// <para>Expected outcome: The model, or null when it is not listed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="modelId">The model's ID.</param>
    /// <returns>The model, or null.</returns>
    public OpenRouterModel? Find(string modelId) =>
        Models.FirstOrDefault(model => string.Equals(model.Id, modelId, StringComparison.Ordinal));

    /// <summary>Ends the client.</summary>
    /// <remarks>
    /// <para>Purpose: Frees its connections.</para>
    /// <para>When to use: When the client program ends.</para>
    /// <para>Expected outcome: The client is disposed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose() => Client.Dispose();
}
