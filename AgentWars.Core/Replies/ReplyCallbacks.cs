using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace AgentWars.Core.Replies;

/// <summary>Reads the <c>callbacks</c> and <c>memoryUpdates</c> lists.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>normalizeCallbacks</c> and <c>normalizeMemoryUpdates</c>. Both are lenient: a row that cannot be read is skipped without a reason.</para>
/// <para>When to use: By <see cref="ReplyReader"/>.</para>
/// <para>Expected outcome: The rows in order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static partial class ReplyCallbacks
{
    private static readonly ImmutableHashSet<string> Vocabulary = ImmutableHashSet.Create(StringComparer.Ordinal, "turns", "unit_engaged", "unit_destroyed", "unit_arrived", "threat_escalation", "infrastructure_destroyed", "territory_changed");

    [GeneratedRegex(@"^([a-z_]+)\((.*)\)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Parenthesized();

    [GeneratedRegex(@"^([a-z_]+)\s*:\s*(.+)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Coloned();

    [GeneratedRegex(@"\(.*\)", RegexOptions.CultureInvariant)]
    private static partial Regex Bracketed();

    /// <summary>Reads the event subscriptions.</summary>
    /// <remarks>
    /// <para>Purpose: A row is a string such as <c>unit_destroyed(a2)</c> or <c>turns: 3</c>, or an object with <c>event</c> and <c>params</c>. An event outside the vocabulary is skipped.</para>
    /// <para>When to use: Once for each reply.</para>
    /// <para>Expected outcome: The subscriptions in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="raw">The field as written.</param>
    /// <param name="context">The match facts.</param>
    public static ImmutableArray<ParsedCallback> Callbacks(JsonNode? raw, ReplyContext context)
    {
        ImmutableArray<ParsedCallback>.Builder output = ImmutableArray.CreateBuilder<ParsedCallback>();
        if (raw is not JsonArray array)
        {
            return [];
        }

        foreach (JsonNode? item in array)
        {
            if (JsValues.Text(item) is { } text)
            {
                if (ReadCompact(ReplyJsonText.JsTrim(text), context) is { } compact)
                {
                    output.Add(compact);
                }
            }
            else if (item is JsonObject row && ReadObject(row, context) is { } subscription)
            {
                output.Add(subscription);
            }
        }

        return output.ToImmutable();
    }

    /// <summary>Reads the memory writes and deletes.</summary>
    /// <remarks>
    /// <para>Purpose: A row needs a key. Its action is <c>write</c> or <c>delete</c>, and a row with content and no action is a write. The content is <c>content</c>, or else <c>value</c>.</para>
    /// <para>When to use: Once for each reply.</para>
    /// <para>Expected outcome: The updates in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="raw">The field as written.</param>
    public static ImmutableArray<MemoryUpdate> MemoryUpdates(JsonNode? raw)
    {
        ImmutableArray<MemoryUpdate>.Builder output = ImmutableArray.CreateBuilder<MemoryUpdate>();
        if (raw is not JsonArray array)
        {
            return [];
        }

        foreach (JsonObject row in array.OfType<JsonObject>())
        {
            string key = JsValues.Text(row["key"]) ?? string.Empty;
            if (key.Length == 0)
            {
                continue;
            }

            string content = JsValues.Text(row["content"]) ?? JsValues.Text(row["value"]) ?? string.Empty;
            string? action = JsValues.Text(row["action"]) is "write" or "delete" ? JsValues.Text(row["action"]) : (content.Length > 0 ? "write" : null);
            if (action is null)
            {
                continue;
            }

            string? tier = JsValues.Text(row["tier"]) is "persistent" or "stored" ? JsValues.Text(row["tier"]) : null;
            output.Add(action == "write" ? new MemoryUpdate(true, key, content, tier) : new MemoryUpdate(false, key, string.Empty, null));
        }

        return output.ToImmutable();
    }

    private static ParsedCallback? ReadCompact(string text, ReplyContext context)
    {
        if (text.Length == 0)
        {
            return null;
        }

        Match match = Parenthesized().Match(text);
        if (!match.Success)
        {
            match = Coloned().Match(text);
        }

        if (!match.Success)
        {
            return null;
        }

        string name = ReplyJsonText.JsTrim(match.Groups[1].Value);
        return Vocabulary.Contains(name) && CompactParams(name, ReplyJsonText.JsTrim(match.Groups[2].Value), context) is { } parameters ? new ParsedCallback(name, parameters) : null;
    }

    private static ParsedCallback? ReadObject(JsonObject row, ReplyContext context)
    {
        string name = JsValues.Trimmed(row["event"]);
        if (name.Contains('(', StringComparison.Ordinal))
        {
            string stripped = ReplyJsonText.JsTrim(Bracketed().Replace(name, string.Empty, 1));
            name = stripped.Length > 0 ? stripped : name;
        }

        if (!Vocabulary.Contains(name))
        {
            return null;
        }

        JsonObject parameters = row["params"] is JsonObject given ? (JsonObject)given.DeepClone() : [];
        return new ParsedCallback(name, name == "infrastructure_destroyed" ? RewriteHex(parameters, context) : parameters);
    }

    private static JsonObject? CompactParams(string name, string arg, ReplyContext context)
    {
        switch (name)
        {
            case "turns":
                return double.TryParse(arg, NumberStyles.Float, CultureInfo.InvariantCulture, out double number) && double.IsFinite(number) && number > 0 ? new JsonObject { ["n"] = Math.Floor(number) } : null;
            case "unit_destroyed":
                return new JsonObject { ["side"] = arg };
            case "unit_engaged" or "unit_arrived" or "threat_escalation":
                return new JsonObject { ["unitId"] = arg };
            case "infrastructure_destroyed":
                return Infrastructure(arg, context);
            default:
                return [];
        }
    }

    private static JsonObject Infrastructure(string arg, ReplyContext context)
    {
        string[] pieces = [.. arg.Split(',').Select(ReplyJsonText.JsTrim).Where(piece => piece.Length > 0)];
        string first = pieces.Length > 0 ? pieces[0] : string.Empty;
        string second = pieces.Length > 1 ? pieces[1] : string.Empty;
        if (first is "urban" or "airport" or "seaport")
        {
            JsonObject kind = new() { ["targetType"] = first };
            if (second.Length > 0)
            {
                kind["h3Index"] = HexText(second, context);
            }

            return kind;
        }

        return first.Length > 0 ? new JsonObject { ["h3Index"] = HexText(first, context) } : [];
    }

    private static JsonObject RewriteHex(JsonObject parameters, ReplyContext context)
    {
        string hex = JsValues.Text(parameters["hex"]) ?? JsValues.Text(parameters["h3Index"]) ?? string.Empty;
        if (hex.Length == 0)
        {
            return parameters;
        }

        parameters.Remove("hex");
        parameters["h3Index"] = HexText(hex, context);
        return parameters;
    }

    private static string HexText(string raw, ReplyContext context) => context.Codes.TryCell(raw) is { } cell ? cell.ToString() : raw;
}
