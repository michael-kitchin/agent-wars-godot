using System.Globalization;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The config keys of the map, seed and match settings.</summary>
/// <remarks>
/// <para>Purpose: Stores <c>game_map_id</c>, <c>game_seed</c> (the full unsigned number), <c>game_size</c>, <c>fog_of_war_enabled</c>, <c>victory_rule</c> and, only when there is one, <c>turn_limit</c>.</para>
/// <para>When to use: First in <see cref="ConfigGroups.All"/>. The reader also checks <c>game_map_id</c> before it reads any table.</para>
/// <para>Expected outcome: The map ID, seed and settings come back.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for a missing or unreadable key.</para>
/// </remarks>
internal sealed class MatchSettingsConfig : IConfigGroup
{
    /// <summary>The key that names the map.</summary>
    /// <remarks>
    /// <para>Purpose: The reader checks the map before it reads any table, so it needs the same key.</para>
    /// <para>When to use: When writing the settings, and by <see cref="MatchStateReader"/>.</para>
    /// <para>Expected outcome: A frozen name from the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string MapKey = "game_map_id";

    /// <summary>The key of the step losses option.</summary>
    private const string StepLossesKey = "step_losses_enabled";

    /// <summary>Lists the keys of the settings.</summary>
    /// <remarks>
    /// <para>Purpose: Writes the settings.</para>
    /// <para>When to use: By <see cref="GameConfigTable"/>.</para>
    /// <para>Expected outcome: Six or seven keys.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state to store.</param>
    public IEnumerable<KeyValuePair<string, string>> Write(GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        yield return new(MapKey, state.MapId);
        yield return new("game_seed", state.Seed.ToString(CultureInfo.InvariantCulture));
        yield return new("game_size", StoredText.Of(state.Settings.Size));
        yield return new("fog_of_war_enabled", ConfigValues.Text(state.Settings.FogOfWar));
        yield return new(StepLossesKey, ConfigValues.Text(state.Settings.StepLosses));
        yield return new("victory_rule", StoredText.Of(state.Settings.Victory.Rule));
        if (state.Settings.Victory.TurnLimit is { } limit)
        {
            yield return new("turn_limit", ConfigValues.Text(limit));
        }
    }

    /// <summary>Reads the settings into the state.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds the map ID, seed and settings.</para>
    /// <para>When to use: By <see cref="GameConfigTable"/>.</para>
    /// <para>Expected outcome: The state with its settings.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">A stored value cannot be read.</exception>
    /// <param name="values">Every key.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state built so far.</param>
    public MatchState Read(IReadOnlyDictionary<string, string> values, GameMap map, MatchState state)
    {
        string seedText = ConfigValues.Require(values, "game_seed");
        if (!uint.TryParse(seedText, NumberStyles.None, CultureInfo.InvariantCulture, out uint seed))
        {
            throw new MatchStorageException($"The match file has '{seedText}' for 'game_seed', which is not a seed.");
        }

        var victory = new VictorySettings(StoredText.ParseVictoryRule(ConfigValues.Require(values, "victory_rule")), ConfigValues.OptionalInt(values, "turn_limit"));
        var settings = new MatchSettings(StoredText.ParseSize(ConfigValues.Require(values, "game_size")), victory, ConfigValues.RequireFlag(values, "fog_of_war_enabled"))
        {
            // A match saved before the option has no key and plays without it. A key that is there is read like every other flag.
            StepLosses = values.ContainsKey(StepLossesKey) && ConfigValues.RequireFlag(values, StepLossesKey),
        };
        return state with { MapId = ConfigValues.Require(values, MapKey), Seed = seed, Settings = settings };
    }
}
