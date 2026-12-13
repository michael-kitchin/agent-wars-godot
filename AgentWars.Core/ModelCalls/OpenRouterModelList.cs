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
    private static JsonElement Member(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out JsonElement value) ? value : default;

    /// <summary>Reads a boolean, or null for any other kind.</summary>
    private static bool? Flag(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        _ => null,
    };

    /// <summary>Reads an array of strings, trimmed, without blanks. Null when the value is not an array.</summary>
    private static ImmutableArray<string>? StringList(JsonElement element) =>
        element.ValueKind != JsonValueKind.Array
            ? null
            : [.. element.EnumerateArray()
                .Where(e => e.ValueKind == JsonValueKind.String)
                .Select(e => e.GetString()!.Trim())
                .Where(s => s.Length > 0)];

    /// <summary>Keeps a price as text when it is a finite number or a string that holds one.</summary>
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
