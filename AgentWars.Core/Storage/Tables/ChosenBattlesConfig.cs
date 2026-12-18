using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The config key of the battles that were chosen and not yet fought.</summary>
/// <remarks>
/// <para>Purpose: Stores <c>chosen_battles</c>, a JSON list of the hexes in the order that the battles wait.</para>
/// <para>When to use: In <see cref="ConfigGroups.All"/>.</para>
/// <para>Expected outcome: <see cref="MatchState.ChosenBattles"/> comes back unchanged. A missing key reads as no waiting battle.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for unreadable JSON or a cell that is not one.</para>
/// </remarks>
internal sealed class ChosenBattlesConfig : IConfigGroup
{
    /// <summary>The key of the waiting battles.</summary>
    /// <remarks>
    /// <para>Purpose: Names the setting.</para>
    /// <para>When to use: When writing and reading.</para>
    /// <para>Expected outcome: A frozen name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Key = "chosen_battles";

    /// <summary>Lists the key of the waiting battles.</summary>
    /// <remarks>
    /// <para>Purpose: Writes the hexes, in order.</para>
    /// <para>When to use: By <see cref="GameConfigTable"/>.</para>
    /// <para>Expected outcome: One pair, or none when no battle waits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state to store.</param>
    public IEnumerable<KeyValuePair<string, string>> Write(GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (!state.ChosenBattles.IsDefaultOrEmpty)
        {
            yield return new(Key, StoredJson.Write(state.ChosenBattles.Select(StoredText.Of).ToArray()));
        }
    }

    /// <summary>Reads the waiting battles.</summary>
    /// <remarks>
    /// <para>Purpose: Puts the hexes back into the state.</para>
    /// <para>When to use: By <see cref="GameConfigTable"/>.</para>
    /// <para>Expected outcome: The state with its waiting battles.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for a value that cannot be read.</para>
    /// </remarks>
    /// <param name="values">Every stored setting.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state built so far.</param>
    public MatchState Read(IReadOnlyDictionary<string, string> values, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(values);
        ArgumentNullException.ThrowIfNull(state);
        return values.TryGetValue(Key, out string? json)
            ? state with { ChosenBattles = [.. StoredJson.Read<string[]>(json).Select(StoredText.ParseCell)] }
            : state;
    }
}
