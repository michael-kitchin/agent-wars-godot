using AgentWars.Core.Maps;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The config key of what decides which AI sides a load asks.</summary>
/// <remarks>
/// <para>Purpose: Stores <c>consult_basis</c>, JSON that holds the open turn, the facts of the last turn for each seat that a model led, and the sides that the open battle's next beat leaves alone. A file without the key loads as before and asks every led side.</para>
/// <para>When to use: In <see cref="ConfigGroups.All"/>.</para>
/// <para>Expected outcome: <see cref="MatchState.ConsultBasis"/> comes back unchanged. An empty basis writes no key.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for unreadable JSON or an ID that is not one.</para>
/// </remarks>
internal sealed class ConsultBasisConfig : IConfigGroup
{
    /// <summary>The key of the basis.</summary>
    /// <remarks>
    /// <para>Purpose: Names the setting.</para>
    /// <para>When to use: When writing and reading.</para>
    /// <para>Expected outcome: A frozen name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Key = "consult_basis";

    /// <inheritdoc />
    public IEnumerable<KeyValuePair<string, string>> Write(GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.ConsultBasis is { IsEmpty: false } basis)
        {
            yield return new(Key, StoredJson.Write(basis));
        }
    }

    /// <inheritdoc />
    public MatchState Read(IReadOnlyDictionary<string, string> values, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(values);
        ArgumentNullException.ThrowIfNull(state);
        return values.TryGetValue(Key, out string? json) ? state with { ConsultBasis = StoredJson.Read<ConsultBasis>(json) } : state;
    }
}
