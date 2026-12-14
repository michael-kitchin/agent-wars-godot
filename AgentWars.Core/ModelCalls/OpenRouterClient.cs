using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Logging;

namespace AgentWars.Core.ModelCalls;

/// <summary>The one type that the AI commander uses to reach OpenRouter.</summary>
/// <remarks>
/// <para>Purpose: Sends chat requests with a seat's own key and lists models. It keeps one <see cref="KeyLimits"/> for each key and one <see cref="ModelCapabilities"/>, so what one key or model teaches stays with it. HTTP and network failures are described in the result and never thrown. Cancellation throws <see cref="OperationCanceledException"/>.</para>
/// <para>When to use: Make one for the host, and dispose it at the end.</para>
/// <para>Expected outcome: Safe to call from several threads.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class OpenRouterClient : IDisposable, Consultations.IModelCalls
{
    /// <summary>The address of the real service, used when no other is given.</summary>
    /// <remarks>
    /// <para>Purpose: The one place that names the service.</para>
    /// <para>When to use: By the constructor. Tests always pass their own loopback address.</para>
    /// <para>Expected outcome: An address that ends with a slash.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly Uri DefaultBaseAddress = new("https://openrouter.ai/api/v1/");

    /// <summary>The text of a model list body that is not JSON.</summary>
    /// <remarks>
    /// <para>Purpose: A player reads it when the list cannot be shown.</para>
    /// <para>When to use: By <see cref="ListModelsAsync"/>.</para>
    /// <para>Expected outcome: A fixed text that quotes nothing from the body.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string ListNotJson = "OpenRouter model list was not valid JSON.";

    /// <summary>The text of a reply that is not JSON.</summary>
    /// <remarks>
    /// <para>Purpose: Same text as the reference.</para>
    /// <para>When to use: By <see cref="SendAsync"/>, after a 2xx reply.</para>
    /// <para>Expected outcome: A fixed text that quotes nothing from the body.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string ReplyNotJson = "AI response was not valid JSON. Please try again.";

    /// <summary>The limits of each key.</summary>
    /// <remarks>
    /// <para>Purpose: What one seat's account lacks must not limit another seat.</para>
    /// <para>When to use: By <see cref="LimitsOf"/>.</para>
    /// <para>Expected outcome: One entry for each key that was used.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ConcurrentDictionary<ApiKey, KeyLimits> _limits = new();

    /// <summary>The client's own memory of models and what they rejected.</summary>
    /// <remarks>
    /// <para>Purpose: Belongs to the client and not to static state, so several hosts and tests in one process stay apart.</para>
    /// <para>When to use: For every call, and after a list.</para>
    /// <para>Expected outcome: Empty until the first list or rejection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ModelCapabilities _capabilities = new();

    /// <summary>The clock for the limits.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test move past the out-of-credits window.</para>
    /// <para>When to use: When limits for a key are made.</para>
    /// <para>Expected outcome: The system's clock in a program.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly TimeProvider _time;

    /// <summary>The HTTP client, which the transport and the list call share.</summary>
    /// <remarks>
    /// <para>Purpose: Connections are reused, and one client can serve every seat because each request carries its own key.</para>
    /// <para>When to use: For every request.</para>
    /// <para>Expected outcome: Disposed with this client.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly HttpClient _http = OpenRouterHttp.CreateClient();

    /// <summary>Sends chat bodies.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the retry rules.</para>
    /// <para>When to use: By <see cref="SendCoreAsync"/>.</para>
    /// <para>Expected outcome: Posts to <c>chat/completions</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ChatTransport _transport;

    /// <summary>Sends the list request.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the list the same time limits as a chat attempt, without the retry rules.</para>
    /// <para>When to use: By <see cref="ListModelsAsync"/>.</para>
    /// <para>Expected outcome: One attempt for each list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ChatAttempt _listAttempt;

    /// <summary>Where the model list is.</summary>
    /// <remarks>
    /// <para>Purpose: Built once from the base address.</para>
    /// <para>When to use: By <see cref="ListModelsAsync"/>.</para>
    /// <para>Expected outcome: The address that ends with <c>models</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Uri _modelsAddress;

    /// <summary>Makes a client.</summary>
    /// <remarks>
    /// <para>Purpose: Sets where to send, how long to wait and which clock to use.</para>
    /// <para>When to use: Once for the host. Tests pass a local address and short limits.</para>
    /// <para>Expected outcome: A client with no remembered limits or models.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="baseAddress">The service address, or null for OpenRouter's. Chat goes to <c>chat/completions</c> and the list to <c>models</c>.</param>
    /// <param name="timings">The time limits, or null for the reference's.</param>
    /// <param name="time">The clock, or null for the system's.</param>
    public OpenRouterClient(Uri? baseAddress = null, ModelCallTimings? timings = null, TimeProvider? time = null)
    {
        GameLog.Info("Creating an OpenRouter client for {0}", baseAddress ?? DefaultBaseAddress);
        Uri root = baseAddress ?? DefaultBaseAddress;
        if (!root.AbsolutePath.EndsWith('/'))
        {
            root = new Uri(root.AbsoluteUri + "/");
        }

        ModelCallTimings useTimings = timings ?? new ModelCallTimings();
        _time = time ?? TimeProvider.System;
        _modelsAddress = new Uri(root, "models");
        _transport = new ChatTransport(_http, new Uri(root, "chat/completions"), useTimings);
        _listAttempt = new ChatAttempt(_http, useTimings);
    }

    /// <summary>Sends a chat request with a seat's own key.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the body from the request and the model's profile, sends it, resends once where the reference does, and parses the reply. The request is copied before the first await.</para>
    /// <para>When to use: For each model call of a seat.</para>
    /// <para>Expected outcome: A completion, or an error text. While the key is out of credits, the credits error comes back without a request.</para>
    /// </remarks>
    /// <exception cref="OperationCanceledException">The caller cancelled.</exception>
    /// <param name="model">The seat's key, model and choices.</param>
    /// <param name="request">The messages and options.</param>
    /// <param name="cancellationToken">The caller's token.</param>
    public Task<ChatResult> SendAsync(SeatModel model, ChatRequest request, CancellationToken cancellationToken)
    {
        GameLog.Debug("Chat call {0} for model {1}", request.Label, model.ModelId);
        ChatRequest snapshot = request.Snapshot();
        return SendCoreAsync(model, snapshot, cancellationToken);
    }

    /// <summary>Tells what is known about a model.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a consultation write its prompt for what the model supports and what it refused before.</para>
    /// <para>When to use: Once at the start of a consultation.</para>
    /// <para>Expected outcome: The profile and the two remembered quirks. A model that is not listed gets the baseline profile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The seat's key, model and choices.</param>
    public Consultations.ModelFacts FactsOf(SeatModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        GameLog.Debug("Reading the facts of model {0}", model.ModelId);
        return new Consultations.ModelFacts(
            RequestProfile.Resolve(_capabilities.Find(model.ModelId), model.Effort, model.Sort),
            _capabilities.Has(ModelQuirk.SituationMessagesJoined, model.ModelId),
            _capabilities.Has(ModelQuirk.StructuredOutputsRejected, model.ModelId));
    }

    /// <summary>Lists the models and remembers them.</summary>
    /// <remarks>
    /// <para>Purpose: Fills the capabilities that the request profile reads. It uses the same time limits as a chat attempt and does not retry. A failed call leaves the remembered models as they were.</para>
    /// <para>When to use: When a player enters a key, and before the first call of a match.</para>
    /// <para>Expected outcome: The listed models. A body without a <c>data</c> array is an empty list.</para>
    /// </remarks>
    /// <exception cref="OperationCanceledException">The caller cancelled.</exception>
    /// <param name="key">The key to list with.</param>
    /// <param name="cancellationToken">The caller's token.</param>
    public async Task<ModelListResult> ListModelsAsync(ApiKey key, CancellationToken cancellationToken)
    {
        GameLog.Debug("Listing models");
        cancellationToken.ThrowIfCancellationRequested();
        using HttpRequestMessage request = OpenRouterHeaders.ModelsRequest(_modelsAddress, key);
        AttemptResult result = await _listAttempt.RunAsync(request, cancellationToken).ConfigureAwait(false);
        if (result.Failure is { } failure)
        {
            GameLog.Error(new HttpRequestException(key.Redact(failure)), "The model list call ended as {0}", result.Outcome);
        }

        switch (result.Outcome)
        {
            case ModelCallOutcome.Cancelled:
                throw new OperationCanceledException(cancellationToken);
            case ModelCallOutcome.Timeout:
                return ModelListResult.Failure("OpenRouter model list timed out.");
            case ModelCallOutcome.StreamStall:
                return ModelListResult.Failure("OpenRouter model list stalled.");
            case ModelCallOutcome.Network:
                return ModelListResult.Failure("OpenRouter model list could not be reached.");
        }

        if (result.Outcome == ModelCallOutcome.Http)
        {
            return ModelListResult.Failure(result.Status == 401 ? "Invalid API key" : string.Create(System.Globalization.CultureInfo.InvariantCulture, $"API error: {result.Status}"));
        }

        try
        {
            using JsonDocument document = ReplyJson.Parse(result.Body);
            ImmutableArray<OpenRouterModel> models = document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty("data", out JsonElement data)
                && data.ValueKind == JsonValueKind.Array
                    ? OpenRouterModelList.Build(data.EnumerateArray().ToList())
                    : [];
            _capabilities.Remember(models);
            return ModelListResult.Success(models);
        }
        catch (JsonException exception)
        {
            GameLog.Error(exception, "The model list body was not valid JSON");
            return ModelListResult.Failure(ListNotJson);
        }
    }

    /// <summary>Finds a model that the last successful list named.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the AI commander read a model's capabilities without owning the memory.</para>
    /// <para>When to use: After <see cref="ListModelsAsync"/>.</para>
    /// <para>Expected outcome: The model, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="modelId">The model ID.</param>
    public OpenRouterModel? FindModel(string modelId)
    {
        GameLog.Trace("Finding model {0}", modelId);
        return _capabilities.Find(modelId);
    }

    /// <summary>Forgets what a key has taught the client.</summary>
    /// <remarks>
    /// <para>Purpose: A player who enters the key again must reach OpenRouter at once.</para>
    /// <para>When to use: When a key is entered again.</para>
    /// <para>Expected outcome: The key's remembered reply size and empty-account note are gone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="key">The key.</param>
    public void ForgetLimits(ApiKey key)
    {
        GameLog.Debug("Forgetting the limits of a key");
        if (_limits.TryGetValue(key, out KeyLimits? limits))
        {
            limits.Clear();
        }
    }

    /// <summary>The memory of models that this client keeps, for tests that need to read it.</summary>
    /// <remarks>
    /// <para>Purpose: A test can check what a rejection taught the client.</para>
    /// <para>When to use: Only in tests.</para>
    /// <para>Expected outcome: The live object, and not a copy.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal ModelCapabilities Capabilities => _capabilities;

    /// <summary>Gives the limits that one key has taught the client.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the limits when a key is first used.</para>
    /// <para>When to use: For every call, and in tests.</para>
    /// <para>Expected outcome: The same object for equal keys.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal KeyLimits LimitsOf(ApiKey key) => _limits.GetOrAdd(key, _ => new KeyLimits(_time));

    /// <summary>Releases the HTTP client.</summary>
    /// <remarks>
    /// <para>Purpose: Closes the pooled connections.</para>
    /// <para>When to use: When the host ends.</para>
    /// <para>Expected outcome: The client can no longer send.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose()
    {
        GameLog.Info("Disposing the OpenRouter client");
        _http.Dispose();
    }

    /// <summary>Runs one chat call on a copied request.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the awaits apart from <see cref="SendAsync"/>, which must copy the request first.</para>
    /// <para>When to use: By <see cref="SendAsync"/>.</para>
    /// <para>Expected outcome: The completion, or an error text with its status.</para>
    /// </remarks>
    /// <exception cref="OperationCanceledException">The caller cancelled.</exception>
    private async Task<ChatResult> SendCoreAsync(SeatModel model, ChatRequest snapshot, CancellationToken cancellationToken)
    {
        KeyLimits limits = LimitsOf(model.Key);
        if (limits.IsOutOfCredits)
        {
            GameLog.Debug("Chat call {0} skipped, the key is out of credits", snapshot.Label);
            return ChatResult.Failure(OpenRouterErrorText.InsufficientCredits);
        }

        RequestProfile profile = RequestProfile.Resolve(_capabilities.Find(model.ModelId), model.Effort, model.Sort);
        var exchange = new ChatExchange(_transport, _capabilities, limits, model, snapshot, profile);
        ChatReply reply = await exchange.RunAsync(cancellationToken).ConfigureAwait(false);
        if (reply.Error is { } error)
        {
            return ChatResult.Failure(error, reply.Status);
        }

        ChatCompletion? completion = ChatCompletion.Parse(reply.Body);
        return completion is null ? ChatResult.Failure(ReplyNotJson, reply.Status) : ChatResult.Success(completion);
    }
}
