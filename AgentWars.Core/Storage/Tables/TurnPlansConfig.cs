using AgentWars.Core.Maps;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The config key of the AI sides' plans for a turn that opened with a battle.</summary>
/// <remarks>
/// <para>Purpose: Stores <c>turn_plans</c>, JSON that holds the open turn and, for each seat whose plan the written state already holds, its orders. The key exists only for such a turn, so a file without it is complete and loads as before.</para>
/// <para>When to use: In <see cref="ConfigGroups.All"/>.</para>
/// <para>Expected outcome: <see cref="MatchState.TurnPlans"/> comes back unchanged. A missing key reads as null.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for unreadable JSON or an ID that is not one.</para>
/// </remarks>
internal sealed class TurnPlansConfig : IConfigGroup
{
    /// <summary>The key of the plans.</summary>
    /// <remarks>
    /// <para>Purpose: Names the setting.</para>
    /// <para>When to use: When writing and reading.</para>
    /// <para>Expected outcome: A frozen name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Key = "turn_plans";

    /// <inheritdoc />
    public IEnumerable<KeyValuePair<string, string>> Write(GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.TurnPlans is { } plans)
        {
            yield return new(Key, StoredJson.Write(plans));
        }
    }

    /// <inheritdoc />
    public MatchState Read(IReadOnlyDictionary<string, string> values, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(values);
        ArgumentNullException.ThrowIfNull(state);
        return values.TryGetValue(Key, out string? json) ? state with { TurnPlans = StoredJson.Read<TurnPlans>(json) } : state;
    }
}
