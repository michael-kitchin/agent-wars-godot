using AgentWars.Core.Bonuses;
using AgentWars.Core.Maps;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The config keys of the four bonuses and the start month.</summary>
/// <remarks>
/// <para>Purpose: Stores <see cref="MatchSettings.Bonuses"/> under the reference's keys: an <c>_enabled</c> flag and a <c>_level</c> for each of <c>origin_bonus</c>, <c>terrain_bonus</c>, <c>weather_bonus</c> and <c>tech_bonus</c>, and <c>start_month</c>.</para>
/// <para>When to use: In <see cref="ConfigGroups.All"/> after <see cref="MatchSettingsConfig"/>, which makes the settings this group changes.</para>
/// <para>Expected outcome: The bonuses come back. A bonus that is off is stored with the level <c>low</c>, as in the reference, and the level is not read.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for a missing or unreadable key, or a month that is not 1 to 12.</para>
/// </remarks>
internal sealed class BonusConfig : IConfigGroup
{
    /// <summary>The key of the first month of the match.</summary>
    /// <remarks>
    /// <para>Purpose: The weather depends on the month.</para>
    /// <para>When to use: When writing and reading.</para>
    /// <para>Expected outcome: A frozen name from the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string StartMonthKey = "start_month";

    /// <summary>Lists the keys of the bonuses.</summary>
    /// <remarks>
    /// <para>Purpose: Writes the bonuses.</para>
    /// <para>When to use: By <see cref="GameConfigTable"/>.</para>
    /// <para>Expected outcome: Nine keys.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state to store.</param>
    public IEnumerable<KeyValuePair<string, string>> Write(GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        MatchBonuses bonuses = state.Settings.Bonuses;
        (string Name, BonusLevel Level)[] levels = [("origin", bonuses.Origin), ("terrain", bonuses.Terrain), ("weather", bonuses.Weather), ("tech", bonuses.Tech)];
        foreach ((string name, BonusLevel level) in levels)
        {
            yield return new(EnabledKey(name), ConfigValues.Text(level != BonusLevel.Off));
            yield return new(LevelKey(name), StoredCombatText.Of(level == BonusLevel.Off ? BonusLevel.Low : level));
        }

        yield return new(StartMonthKey, ConfigValues.Text(bonuses.StartMonth));
    }

    /// <summary>Reads the bonuses into the settings.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds the bonuses.</para>
    /// <para>When to use: By <see cref="GameConfigTable"/>.</para>
    /// <para>Expected outcome: The state with its bonuses.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">A key is missing or cannot be read, or the month is not 1 to 12.</exception>
    /// <param name="values">Every key.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state built so far.</param>
    public MatchState Read(IReadOnlyDictionary<string, string> values, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (ConfigValues.OptionalInt(values, StartMonthKey) is not (>= 1 and <= 12 and int month))
        {
            throw new MatchStorageException($"The match file has no month from 1 to 12 for '{StartMonthKey}'.");
        }

        var bonuses = new MatchBonuses(ReadLevel(values, "origin"), ReadLevel(values, "terrain"), ReadLevel(values, "weather"), ReadLevel(values, "tech"), month);
        return state with { Settings = state.Settings with { Bonuses = bonuses } };
    }

    /// <summary>Reads one bonus.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the flag and the level again.</para>
    /// <para>When to use: Once for each bonus.</para>
    /// <para>Expected outcome: <see cref="BonusLevel.Off"/> when the flag is off, otherwise the level.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">A key is missing or cannot be read.</exception>
    /// <param name="values">Every key.</param>
    /// <param name="name">The bonus, such as <c>origin</c>.</param>
    private static BonusLevel ReadLevel(IReadOnlyDictionary<string, string> values, string name) =>
        ConfigValues.RequireFlag(values, EnabledKey(name)) ? StoredCombatText.ParseBonusLevel(ConfigValues.Require(values, LevelKey(name))) : BonusLevel.Off;

    /// <summary>Names the flag of a bonus.</summary>
    /// <remarks>
    /// <para>Purpose: One place for the reference's pattern.</para>
    /// <para>When to use: When writing and reading.</para>
    /// <para>Expected outcome: A key such as <c>origin_bonus_enabled</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The bonus.</param>
    private static string EnabledKey(string name) => name + "_bonus_enabled";

    /// <summary>Names the level of a bonus.</summary>
    /// <remarks>
    /// <para>Purpose: One place for the reference's pattern.</para>
    /// <para>When to use: When writing and reading.</para>
    /// <para>Expected outcome: A key such as <c>origin_bonus_level</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The bonus.</param>
    private static string LevelKey(string name) => name + "_bonus_level";
}
