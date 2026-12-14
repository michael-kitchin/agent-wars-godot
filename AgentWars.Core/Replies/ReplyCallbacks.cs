using System.Collections.Immutable;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AgentWars.Core.Text;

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
    /// <summary>The event names a subscription may use.</summary>
    /// <remarks>
    /// <para>Purpose: The reference accepts only these events, so a row with any other name is skipped.</para>
    /// <para>When to use: By <c>ReadCompact</c> and <c>ReadObject</c>.</para>
    /// <para>Expected outcome: A set of seven names, compared by ordinal text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly ImmutableHashSet<string> Vocabulary = ImmutableHashSet.Create(StringComparer.Ordinal, "turns", "unit_engaged", "unit_destroyed", "unit_arrived", "threat_escalation", "infrastructure_destroyed", "territory_changed");

    /// <summary>What a dot matches in a JavaScript pattern.</summary>
    /// <remarks>
    /// <para>Purpose: A dot stops at all four line terminators of JavaScript, and at the line feed only in .NET.</para>
    /// <para>When to use: In the patterns of this class, in place of a dot.</para>
    /// <para>Expected outcome: A character class.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string AnyInLine = @"[^\n\r\u2028\u2029]";

    /// <summary>Matches a compact subscription written like <c>name(argument)</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Models write <c>unit_destroyed(a2)</c>, and the reader needs the name and the argument apart.</para>
    /// <para>When to use: By <c>ReadCompact</c>, first.</para>
    /// <para>Expected outcome: A regular expression whose first group is the name and second group the argument.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@"^([a-z_]+)\((" + AnyInLine + @"*)\)\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Parenthesized();

    /// <summary>Matches a compact subscription written like <c>name: argument</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Models also write <c>turns: 3</c>, which the reference reads the same way as the parenthesized form.</para>
    /// <para>When to use: By <c>ReadCompact</c>, when the parenthesized form did not match.</para>
    /// <para>Expected outcome: A regular expression whose first group is the name and second group the argument.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@"^([a-z_]+)\s*:\s*(" + AnyInLine + @"+)\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Coloned();

    /// <summary>Matches a bracketed argument inside an event name.</summary>
    /// <remarks>
    /// <para>Purpose: An object row may carry an event such as <c>unit_destroyed(a2)</c> in its <c>event</c> field, and the name is what comes before the bracket.</para>
    /// <para>When to use: By <c>ReadObject</c>, to cut the bracket out of the name.</para>
    /// <para>Expected outcome: A regular expression that matches from the first opening bracket to the last closing one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@"\(" + AnyInLine + @"*\)", RegexOptions.CultureInvariant)]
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

    /// <summary>Reads a subscription written as a string.</summary>
    /// <remarks>
    /// <para>Purpose: Tries the parenthesized form and then the colon form, and keeps the row only when the name is in the vocabulary and its argument is usable.</para>
    /// <para>When to use: By <see cref="Callbacks"/> for each string row.</para>
    /// <para>Expected outcome: The subscription, or null for an empty text, an unknown form or name, or an argument the event cannot use.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The row, already trimmed.</param>
    /// <param name="context">The match facts.</param>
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

    /// <summary>Reads a subscription written as an object.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the <c>event</c> name, drops a bracket that came with it, and copies <c>params</c>, so the stored subscription does not share the reply's nodes. An <c>infrastructure_destroyed</c> event gets its hex written as a cell.</para>
    /// <para>When to use: By <see cref="Callbacks"/> for each object row.</para>
    /// <para>Expected outcome: The subscription, or null when the event is not in the vocabulary.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row as written.</param>
    /// <param name="context">The match facts.</param>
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

    /// <summary>Builds the parameters of a compact subscription from its argument.</summary>
    /// <remarks>
    /// <para>Purpose: Each event reads its argument differently: a positive number of turns, a side, a unit, or a hex with an optional kind.</para>
    /// <para>When to use: By <see cref="ReadCompact"/>, after the name is checked.</para>
    /// <para>Expected outcome: The parameter object, or null for a <c>turns</c> argument that is not a positive number. Whole turns only: the number is rounded down.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The event name.</param>
    /// <param name="arg">The argument text.</param>
    /// <param name="context">The match facts.</param>
    private static JsonObject? CompactParams(string name, string arg, ReplyContext context)
    {
        switch (name)
        {
            case "turns":
                return ReferenceNumbers.FromText(arg) is var number && double.IsFinite(number) && number > 0 ? new JsonObject { ["n"] = Math.Floor(number) } : null;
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

    /// <summary>Builds the parameters of an <c>infrastructure_destroyed</c> subscription.</summary>
    /// <remarks>
    /// <para>Purpose: The argument is a hex, or a target type (<c>urban</c>, <c>airport</c> or <c>seaport</c>) with an optional hex after a comma.</para>
    /// <para>When to use: By <see cref="CompactParams"/> for that event.</para>
    /// <para>Expected outcome: An object with <c>targetType</c> and <c>h3Index</c> as written, or only <c>h3Index</c>, or an empty object for an empty argument.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arg">The argument text.</param>
    /// <param name="context">The match facts.</param>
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

    /// <summary>Moves a hex written as <c>hex</c> into <c>h3Index</c>.</summary>
    /// <remarks>
    /// <para>Purpose: A model may name the hex field either way, and the stored subscription uses <c>h3Index</c>, with a map code turned into its cell.</para>
    /// <para>When to use: By <see cref="ReadObject"/> for an <c>infrastructure_destroyed</c> row.</para>
    /// <para>Expected outcome: The same object, changed in place. Left alone when it has no hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="parameters">The copied parameters of the row.</param>
    /// <param name="context">The match facts.</param>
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

    /// <summary>Turns a map code into the text of its cell.</summary>
    /// <remarks>
    /// <para>Purpose: Subscriptions match events by the cell text, while the model writes the short map code.</para>
    /// <para>When to use: By <see cref="Infrastructure"/> and <see cref="RewriteHex"/>.</para>
    /// <para>Expected outcome: The cell text when the code is on the map, else the text as written.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="raw">The code or cell text as written.</param>
    /// <param name="context">The match facts.</param>
    private static string HexText(string raw, ReplyContext context) => context.Codes.TryCell(raw) is { } cell ? cell.ToString() : raw;
}
