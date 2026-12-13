using System.Collections.Immutable;
using AgentWars.Core.Logging;

namespace AgentWars.Core.ModelCalls;

/// <summary>What the client knows about models, and what they have rejected.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>openRouterModelCapabilities.ts</c>. The reference kept its sets in module variables. Here an object holds them, owned by one client, so tests and hosts do not share them. All members are safe to call from several threads.</para>
/// <para>When to use: The client makes one and fills it from the model list.</para>
/// <para>Expected outcome: Pure checks for an unknown model assume that tools work.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ModelCapabilities
{
    /// <summary>Guards the remembered models and quirks.</summary>
    /// <remarks>
    /// <para>Purpose: Seats consult at the same time and share this memory.</para>
    /// <para>When to use: Around every read and write.</para>
    /// <para>Expected outcome: Held only for a moment and never across an await.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Lock _gate = new();

    /// <summary>The quirks, as pairs of quirk and model ID.</summary>
    /// <remarks>
    /// <para>Purpose: One set serves every quirk, so a new quirk needs no new field.</para>
    /// <para>When to use: By <see cref="Mark"/> and <see cref="Has"/>.</para>
    /// <para>Expected outcome: Only grows, for the life of the client.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly HashSet<(ModelQuirk Quirk, string ModelId)> _quirks = [];

    /// <summary>The models by ID.</summary>
    /// <remarks>
    /// <para>Purpose: Looked up for every call.</para>
    /// <para>When to use: By <see cref="Find"/>.</para>
    /// <para>Expected outcome: Replaced as a whole by <see cref="Remember"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Dictionary<string, OpenRouterModel> _models = new(StringComparer.Ordinal);

    /// <summary>Replaces the remembered models.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the last good list. Quirks are kept.</para>
    /// <para>When to use: After a model list call succeeds.</para>
    /// <para>Expected outcome: <see cref="Find"/> answers from the new list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="models">The listed models.</param>
    public void Remember(ImmutableArray<OpenRouterModel> models)
    {
        GameLog.Debug("Remembering {0} models", models.Length);
        var map = new Dictionary<string, OpenRouterModel>(StringComparer.Ordinal);
        foreach (OpenRouterModel model in models)
        {
            map[model.Id] = model;
        }

        lock (_gate)
        {
            _models = map;
        }
    }

    /// <summary>Finds a remembered model.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the capabilities of the model a seat plays with.</para>
    /// <para>When to use: When building a request profile.</para>
    /// <para>Expected outcome: The model, or null when the list has not named it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="modelId">The model ID.</param>
    public OpenRouterModel? Find(string modelId)
    {
        GameLog.Trace("Looking up model {0}", modelId);
        lock (_gate)
        {
            return _models.GetValueOrDefault(modelId);
        }
    }

    /// <summary>Remembers a quirk of a model.</summary>
    /// <remarks>
    /// <para>Purpose: A parameter that a model rejected is left out of later requests.</para>
    /// <para>When to use: After a rejection, as the one-time resends say.</para>
    /// <para>Expected outcome: <see cref="Has"/> is true for the pair.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="quirk">What the model did.</param>
    /// <param name="modelId">The model ID.</param>
    public void Mark(ModelQuirk quirk, string modelId)
    {
        GameLog.Debug("Marking {0} for model {1}", quirk, modelId);
        lock (_gate)
        {
            _quirks.Add((quirk, modelId));
        }
    }

    /// <summary>Tells whether a quirk is remembered.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the request builder skip what a model rejected.</para>
    /// <para>When to use: When building a body.</para>
    /// <para>Expected outcome: True after <see cref="Mark"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="quirk">What the model did.</param>
    /// <param name="modelId">The model ID.</param>
    public bool Has(ModelQuirk quirk, string modelId)
    {
        GameLog.Trace("Checking {0} for model {1}", quirk, modelId);
        lock (_gate)
        {
            return _quirks.Contains((quirk, modelId));
        }
    }

    /// <summary>Grants the no-tool-calling notice once for a model.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's notice that is shown once for each model.</para>
    /// <para>When to use: When a model without tool calling is first used.</para>
    /// <para>Expected outcome: True the first time for a model, false after.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="modelId">The model ID.</param>
    public bool RecordNoToolCallingNotice(string modelId)
    {
        GameLog.Debug("Recording the no-tool-calling notice for model {0}", modelId);
        lock (_gate)
        {
            return _quirks.Add((ModelQuirk.NoToolCallingNoticeGiven, modelId));
        }
    }

    /// <summary>Whether a model takes a response format. Both <c>response_format</c> and <c>structured_outputs</c> must be listed.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>supportsStructuredOutputs</c>.</para>
    /// <para>When to use: When resolving a request profile.</para>
    /// <para>Expected outcome: False for an unknown model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model, or null.</param>
    public static bool SupportsStructuredOutputs(OpenRouterModel? model) =>
        model is not null
        && model.SupportedParameters.Contains("response_format", StringComparer.Ordinal)
        && model.SupportedParameters.Contains("structured_outputs", StringComparer.Ordinal);

    /// <summary>Whether a model takes tools. An unknown model, or one that lists no parameters, is assumed to.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>supportsToolCalling</c>.</para>
    /// <para>When to use: When resolving a request profile.</para>
    /// <para>Expected outcome: True unless the model lists parameters without <c>tools</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model, or null.</param>
    public static bool SupportsToolCalling(OpenRouterModel? model) =>
        model is null || model.SupportedParameters.IsEmpty || model.SupportedParameters.Contains("tools", StringComparer.Ordinal);

    /// <summary>Whether a model takes <c>tool_choice</c>. An unknown model, or one that lists no parameters, is assumed to.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>supportsToolChoice</c>.</para>
    /// <para>When to use: When resolving a request profile.</para>
    /// <para>Expected outcome: True unless the model lists parameters without <c>tool_choice</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model, or null.</param>
    public static bool SupportsToolChoice(OpenRouterModel? model) =>
        model is null || model.SupportedParameters.IsEmpty || model.SupportedParameters.Contains("tool_choice", StringComparer.Ordinal);
}
