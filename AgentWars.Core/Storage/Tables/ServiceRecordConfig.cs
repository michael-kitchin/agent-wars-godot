using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.Maps;
using AgentWars.Core.Service;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Storage.Tables;

/// <summary>Stores each unit's service record.</summary>
/// <remarks>
/// <para>Purpose: Keeps <c>unit_service_records</c>, a JSON object of unit id to the members of its record that hold something, in the ordinal order of the ids.</para>
/// <para>When to use: By the match tables, with the other config groups.</para>
/// <para>Expected outcome: A missing row reads as no records, which covers a file and a history frame from before records.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for a value that cannot be read.</para>
/// </remarks>
internal sealed class ServiceRecordConfig : IConfigGroup
{
    /// <summary>The key of the records.</summary>
    private const string Key = "unit_service_records";

    /// <inheritdoc />
    public IEnumerable<KeyValuePair<string, string>> Write(GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var records = new JsonObject();
        foreach ((string unit, ServiceRecord record) in state.ServiceRecords.Select(pair => (Unit: pair.Key.ToString(), pair.Value)).OrderBy(pair => pair.Unit, StringComparer.Ordinal))
        {
            JsonObject stored = JsonSerializer.SerializeToNode(record, StoredJson.Options)!.AsObject();
            if (record.Honors.IsEmpty)
            {
                stored.Remove(JsonNamingPolicy.CamelCase.ConvertName(nameof(ServiceRecord.Honors)));
            }

            if (record.FormerSeats.IsEmpty)
            {
                stored.Remove(JsonNamingPolicy.CamelCase.ConvertName(nameof(ServiceRecord.FormerSeats)));
            }

            records[unit] = stored;
        }

        yield return new(Key, records.ToJsonString(StoredJson.Options));
    }

    /// <inheritdoc />
    public MatchState Read(IReadOnlyDictionary<string, string> values, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(values);
        ArgumentNullException.ThrowIfNull(state);
        if (!values.TryGetValue(Key, out string? json))
        {
            return state;
        }

        ImmutableSortedDictionary<UnitId, ServiceRecord>.Builder records = ImmutableSortedDictionary.CreateBuilder<UnitId, ServiceRecord>();
        foreach ((string unit, ServiceRecord record) in StoredJson.Read<Dictionary<string, ServiceRecord>>(json))
        {
            records[StoredText.ParseUnit(unit)] = record ?? throw new MatchStorageException("The match file holds an empty service record.");
        }

        return state with { ServiceRecords = records.ToImmutable() };
    }
}
