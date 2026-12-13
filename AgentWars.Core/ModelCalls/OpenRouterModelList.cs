using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using AgentWars.Core.Logging;

namespace AgentWars.Core.ModelCalls;

/// <summary>Parses, filters and sorts OpenRouter's model list.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>mapOpenRouterModelRow</c>, <c>buildOpenRouterModelList</c> and <c>openRouterBatchModelId</c> as pure functions. Nothing here throws for a body of the wrong shape.</para>
/// <para>When to use: By the client, on the <c>data</c> array of a model list reply.</para>
/// <para>Expected outcome: The models of the reference, in its order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class OpenRouterModelList
{
    /// <summary>Whether a model ID names a batch model, which the list leaves out.</summary>
    /// <remarks>
    /// <para>Purpose: Batch models cannot be used for interactive calls.</para>
    /// <para>When to use: When filtering the list.</para>
    /// <para>Expected outcome: True when the ID ends with <c>:batch</c>, ignoring case.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="modelId">The model ID.</param>
    public static bool IsBatchModelId(string modelId)
    {
        GameLog.Trace("Checking for a batch model id {0}", modelId);
        return modelId.EndsWith(":batch", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Builds the list from the rows of a reply.</summary>
    /// <remarks>
    /// <para>Purpose: Drops rows without an ID and batch models, and sorts by name (or ID when there is no name). The comparison is the lower-case text with <see cref="StringComparer.InvariantCulture"/> in a stable sort, because the reference uses <c>localeCompare</c>. It is the one place that is not ordinal.</para>
    /// <para>When to use: After parsing a model list reply.</para>
    /// <para>Expected outcome: The listed models.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The elements of the <c>data</c> array.</param>
    public static ImmutableArray<OpenRouterModel> Build(IEnumerable<JsonElement> rows)
    {
        GameLog.Debug("Building the model list");
        ImmutableArray<OpenRouterModel> models =
        [
            .. rows.Select(MapRow)
                .OfType<OpenRouterModel>()
                .Where(m => !IsBatchModelId(m.Id))
                .OrderBy(m => (m.Name ?? m.Id).ToLowerInvariant(), StringComparer.InvariantCulture),
        ];
        GameLog.Debug("Model list built with {0} models", models.Length);
        return models;
    }

    /// <summary>Maps one row, or returns null when it has no usable ID.</summary>
    /// <remarks>
    /// <para>Purpose: Coerces each field the way the reference does, so a wrongly typed field is left out and never fails the row.</para>
    /// <para>When to use: For each element of the list.</para>
    /// <para>Expected outcome: The model, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    public static OpenRouterModel? MapRow(JsonElement row)
    {
        GameLog.Trace("Mapping a model row");
        if (row.ValueKind != JsonValueKind.Object || Member(row, "id") is not { ValueKind: JsonValueKind.String } idElement)
        {
            return null;
        }

        string id = idElement.GetString() ?? string.Empty;
        if (id.Length == 0)
        {
            return null;
        }

        JsonElement pricing = Member(row, "pricing");
        JsonElement topProvider = Member(row, "top_provider");
        string? name = Member(row, "name") is { ValueKind: JsonValueKind.String } n ? n.GetString() : null;
        string? description = Member(row, "description") is { ValueKind: JsonValueKind.String } d ? d.GetString()!.Trim() : null;
        return new OpenRouterModel
        {
            Id = id,
            Name = string.IsNullOrWhiteSpace(name) ? null : name,
            Description = string.IsNullOrEmpty(description) ? null : description,
            PromptPrice = Price(Member(pricing, "prompt")),
            CompletionPrice = Price(Member(pricing, "completion")),
            Reasoning = MapReasoning(Member(row, "reasoning")),
            SupportedParameters = StringList(Member(row, "supported_parameters")) ?? [],
            MaxCompletionTokens = TokenLimit(Member(topProvider, "max_completion_tokens")),
        };
    }

    /// <summary>Maps the <c>reasoning</c> object, or returns null when it holds nothing usable.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a null <c>supported_efforts</c> apart from a missing one, because they mean the opposite.</para>
    /// <para>When to use: By <see cref="MapRow"/>.</para>
    /// <para>Expected outcome: The reasoning facts of the row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ModelReasoning? MapReasoning(JsonElement raw)
    {
        if (raw.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        JsonElement effortElement = Member(raw, "default_effort");
        string? effort = effortElement.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null
            ? null
            : effortElement.ToString().Trim();
        if (effort is { Length: 0 })
        {
            effort = null;
        }

        bool? enabled = Flag(Member(raw, "default_enabled"));
        bool? mandatory = Flag(Member(raw, "mandatory"));
        JsonElement efforts = Member(raw, "supported_efforts");
        bool everyEffort = efforts.ValueKind == JsonValueKind.Null;
        ImmutableArray<string>? listed = everyEffort ? null : StringList(efforts);
        if (effort is null && enabled is null && mandatory is null && !everyEffort && listed is null)
        {
            return null;
        }

        return new ModelReasoning
        {
            DefaultEffort = effort,
            DefaultEnabled = enabled,
            Mandatory = mandatory,
            SupportedEfforts = listed ?? [],
            OffersEveryEffort = everyEffort,
        };
    }

    /// <summary>Reads a member, or gives an undefined element when it is missing.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a read go on without a check for each field.</para>
    /// <para>When to use: For every object member.</para>
    /// <para>Expected outcome: The value, or an element of kind <see cref="JsonValueKind.Undefined"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static JsonElement Member(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out JsonElement value) ? value : default;

    /// <summary>Reads a boolean, or null for any other kind.</summary>
    /// <remarks>
    /// <para>Purpose: Another type must not count as false.</para>
    /// <para>When to use: For the reasoning flags.</para>
    /// <para>Expected outcome: True, false or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static bool? Flag(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        _ => null,
    };

    /// <summary>Reads an array of strings, trimmed, without blanks. Null when the value is not an array.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the usable entries of a list that also has others.</para>
    /// <para>When to use: For the parameters and the efforts.</para>
    /// <para>Expected outcome: The texts in their order, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ImmutableArray<string>? StringList(JsonElement element) =>
        element.ValueKind != JsonValueKind.Array
            ? null
            : [.. element.EnumerateArray()
                .Where(e => e.ValueKind == JsonValueKind.String)
                .Select(e => e.GetString()!.Trim())
                .Where(s => s.Length > 0)];

    /// <summary>Keeps a price as text when it is a finite number or a string that holds one.</summary>
    /// <remarks>
    /// <para>Purpose: The service sends text, but a number is valid too.</para>
    /// <para>When to use: For both prices.</para>
    /// <para>Expected outcome: Invariant text for a number, trimmed text for a string, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static string? Price(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Number)
        {
            string raw = element.GetRawText();
            if (raw.Contains('e', StringComparison.OrdinalIgnoreCase)
                && decimal.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out decimal plain))
            {
                // JavaScript writes small numbers without an exponent, and so does this.
                return plain.ToString(CultureInfo.InvariantCulture);
            }

            return raw;
        }

        if (element.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        string trimmed = element.GetString()!.Trim();
        return trimmed.Length > 0
            && double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out double value)
            && double.IsFinite(value)
            ? trimmed
            : null;
    }

    /// <summary>Reads a positive token limit, rounding down, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Zero, negative and other values mean that no limit is known.</para>
    /// <para>When to use: For the provider's largest reply.</para>
    /// <para>Expected outcome: A positive whole number, at most the largest int, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static int? TokenLimit(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Number || !element.TryGetDouble(out double value) || !double.IsFinite(value))
        {
            return null;
        }

        double floored = Math.Floor(value);
        return floored > 0 ? (int)Math.Min(floored, int.MaxValue) : null;
    }
}
