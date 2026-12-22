using System.Text.Json.Nodes;

namespace AgentWars.Core.Tests.Support;

/// <summary>Reduces a difference in the stored operations of a commander to the fields that differ.</summary>
/// <remarks>
/// <para>Purpose: A reply that names another objective makes the engine start another operation, so the stored <c>operations</c> value of a commander differs from Electron's in the objective or the landing of one operation. The comparison reports the whole value. This type names the operations and the fields that differ, so a list can pin exactly those.</para>
/// <para>When to use: On the differences that a replay of a consultation or a turn found, before they are checked against a list.</para>
/// <para>Expected outcome: A line that names a changed operation field is replaced by one text for each differing field. Every other line is returned unchanged.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class StoredOperationDifferences
{
    private const string PortSide = "; only the port [";
    private const string ReferenceSide = "], only the reference [";

    /// <summary>Reduces the lines that differ only in stored operations.</summary>
    /// <remarks>
    /// <para>Purpose: See the type.</para>
    /// <para>When to use: Before <see cref="NamedDifferences.Check"/>.</para>
    /// <para>Expected outcome: The same lines in the same order, with each operations difference replaced by its field texts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lines">The differences found.</param>
    public static List<string> Reduce(IEnumerable<string> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        List<string> result = [];
        foreach (string line in lines)
        {
            result.AddRange(ReduceLine(line) ?? [line]);
        }

        return result;
    }

    private static List<string>? ReduceLine(string line)
    {
        int marker = line.IndexOf(": commander_config: the port has ", StringComparison.Ordinal);
        int standing = line.IndexOf(": standing_orders: the port has ", StringComparison.Ordinal);
        int port = line.IndexOf(PortSide, StringComparison.Ordinal);
        int reference = line.IndexOf(ReferenceSide, StringComparison.Ordinal);
        if ((marker < 0 && standing < 0) || port < Math.Max(marker, standing) || reference < port || !line.EndsWith(']'))
        {
            return null;
        }

        string portText = line[(port + PortSide.Length)..reference];
        string referenceText = line[(reference + ReferenceSide.Length)..^1];
        if (standing >= 0)
        {
            return StandingRows(line[..standing], portText, referenceText);
        }

        Dictionary<string, JsonNode?> ours = Rows(portText);
        Dictionary<string, JsonNode?> theirs = Rows(referenceText);
        string[] keys = ["operations", "operation_events", "operation_offers"];
        if (ours.Keys.Concat(theirs.Keys).Except(keys).Any())
        {
            return null;
        }

        List<string> found = [];
        foreach (string key in ours.Keys.Union(theirs.Keys).Order(StringComparer.Ordinal))
        {
            Walk(ours.GetValueOrDefault(key), theirs.GetValueOrDefault(key), string.Empty, $"{line[..marker]} {key}", found, key == "operations");
        }

        return found.Count == 0 ? null : found;
    }

    private static List<string> StandingRows(string label, string portText, string referenceText)
    {
        Dictionary<string, string> ours = KeyedRows(portText);
        Dictionary<string, string> theirs = KeyedRows(referenceText);
        return [.. ours.Keys.Union(theirs.Keys).Order(StringComparer.Ordinal).Select(unit => $"{label} standing_orders [{unit}]: port {ours.GetValueOrDefault(unit) ?? "none"}, reference {theirs.GetValueOrDefault(unit) ?? "none"}")];
    }

    private static Dictionary<string, string> KeyedRows(string text) =>
        text.Split("; ", StringSplitOptions.RemoveEmptyEntries).ToDictionary(row => row[..row.IndexOf('|', StringComparison.Ordinal)], row => row, StringComparer.Ordinal);

    private static Dictionary<string, JsonNode?> Rows(string text)
    {
        Dictionary<string, JsonNode?> rows = new(StringComparer.Ordinal);
        foreach (string row in text.Split("; ", StringSplitOptions.RemoveEmptyEntries))
        {
            int equals = row.IndexOf('=', StringComparison.Ordinal);
            if (equals > 0 && JsonNode.Parse(row[(equals + 1)..]) is { } value)
            {
                rows[row[..equals]] = value;
            }
        }

        return rows;
    }

    private static void Walk(JsonNode? port, JsonNode? reference, string path, string label, List<string> found, bool dropTopKey)
    {
        switch (port, reference)
        {
            case (JsonObject left, JsonObject right):
                foreach (string key in left.Select(pair => pair.Key).Union(right.Select(pair => pair.Key)).Order(StringComparer.Ordinal))
                {
                    Walk(left[key], right[key], dropTopKey && path.Length == 0 ? string.Empty : $"{path}.{key}", label, found, dropTopKey);
                }

                break;
            case (JsonArray left, JsonArray right):
                Dictionary<string, JsonNode?> byLeft = KeyedItems(left);
                Dictionary<string, JsonNode?> byRight = KeyedItems(right);
                foreach (string key in byLeft.Keys.Union(byRight.Keys).Order(StringComparer.Ordinal))
                {
                    Walk(byLeft.GetValueOrDefault(key), byRight.GetValueOrDefault(key), $"{path}[{key}]", label, found, dropTopKey);
                }

                break;
            default:
                if (!string.Equals(port?.ToJsonString(), reference?.ToJsonString(), StringComparison.Ordinal))
                {
                    found.Add($"{label} {path.TrimStart('.')}: port {port?.ToJsonString() ?? "none"}, reference {reference?.ToJsonString() ?? "none"}");
                }

                break;
        }
    }

    private static Dictionary<string, JsonNode?> KeyedItems(JsonArray items)
    {
        Dictionary<string, JsonNode?> keyed = new(StringComparer.Ordinal);
        for (int index = 0; index < items.Count; index++)
        {
            string key = items[index] is JsonObject record && record["id"] is { } id ? id.GetValue<string>() : index.ToString(System.Globalization.CultureInfo.InvariantCulture);
            keyed[key] = items[index];
        }

        return keyed;
    }
}
