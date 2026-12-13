using AgentWars.Core.Maps;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage;

/// <summary>One group of keys in the <c>game_config</c> table.</summary>
/// <remarks>
/// <para>Contract: Each group owns its keys and is registered by one line in <c>ConfigGroups.All</c>.</para>
/// <para>Contract: <see cref="Write"/> returns every key and value of the group for the state. <see cref="Read"/> takes all stored keys and the state built so far, and returns the state with the group's part set.</para>
/// <para>Contract: Implementations throw <see cref="MatchStorageException"/> for a missing or unreadable required key.</para>
/// </remarks>
internal interface IConfigGroup
{
    /// <summary>Lists the keys and values of the state.</summary>
    /// <remarks><para>Contract: Texts are invariant-culture. Optional keys are left out when they have no value.</para></remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state to store.</param>
    IEnumerable<KeyValuePair<string, string>> Write(GameMap map, MatchState state);

    /// <summary>Adds the group's part to a state.</summary>
    /// <remarks><para>Contract: Returns the given state with this group's part set.</para></remarks>
    /// <param name="values">Every key of the table.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state built so far.</param>
    MatchState Read(IReadOnlyDictionary<string, string> values, GameMap map, MatchState state);
}
