using AgentWars.Core.Maps;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The birth country and area of a unit, as stored in the details key.</summary>
/// <remarks>
/// <para>Purpose: Carries what the <c>birth_*</c> columns merge and cannot undo.</para>
/// <para>When to use: By <see cref="OriginDetailConfig"/> and <see cref="UnitsTable"/>.</para>
/// <para>Expected outcome: A JSON object with a country and an area.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Country">The birth country, if any.</param>
/// <param name="Area">The origin area, if any.</param>
internal sealed record OriginDetail(BirthCountry? Country, OriginArea? Area);

/// <summary>The config key of the unit origin details.</summary>
/// <remarks>
/// <para>Purpose: Stores <c>unit_origin_details</c>, JSON of unit ID to its <see cref="BirthCountry"/> and <see cref="OriginArea"/>, for units that have either. The <c>birth_*</c> columns merge the two and have no subdivision, so they cannot be undone.</para>
/// <para>When to use: In <see cref="ConfigGroups.All"/> for the write. <see cref="UnitsTable"/> reads the key itself, because the group would run after the units.</para>
/// <para>Expected outcome: Each unit's country and area come back.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for unreadable JSON.</para>
/// </remarks>
internal sealed class OriginDetailConfig : IConfigGroup
{
    /// <summary>The key of the origin details.</summary>
    /// <remarks>
    /// <para>Purpose: Holds what the unit table's birth columns merge.</para>
    /// <para>When to use: When writing, and by <see cref="ReadDetails"/>.</para>
    /// <para>Expected outcome: A frozen name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Key = "unit_origin_details";

    /// <summary>Lists the key of the details.</summary>
    /// <remarks>
    /// <para>Purpose: Writes the details of the units that have a country or an area, with sorted keys.</para>
    /// <para>When to use: By <see cref="GameConfigTable"/>.</para>
    /// <para>Expected outcome: One key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state to store.</param>
    public IEnumerable<KeyValuePair<string, string>> Write(GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var details = new SortedDictionary<string, OriginDetail>(StringComparer.Ordinal);
        foreach (MatchUnit unit in state.Units.Where(unit => unit.Origin.Country is not null || unit.Origin.Area is not null))
        {
            details[StoredText.Of(unit.Id)] = new OriginDetail(unit.Origin.Country, unit.Origin.Area);
        }

        yield return new(Key, StoredJson.Write(details));
    }

    /// <summary>Does nothing, because <see cref="UnitsTable"/> reads this key.</summary>
    /// <remarks>
    /// <para>Purpose: Satisfies the interface.</para>
    /// <para>When to use: By <see cref="GameConfigTable"/>.</para>
    /// <para>Expected outcome: The state as it was.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="values">Every key.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state built so far.</param>
    public MatchState Read(IReadOnlyDictionary<string, string> values, GameMap map, MatchState state) => state;

    /// <summary>Reads the details by unit ID text.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the units table add countries and areas.</para>
    /// <para>When to use: By <see cref="UnitsTable"/>.</para>
    /// <para>Expected outcome: The details. A missing key means none.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The JSON cannot be read.</exception>
    /// <param name="reader">The reader on the file.</param>
    internal static IReadOnlyDictionary<string, OriginDetail> ReadDetails(RowReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        List<string> rows = reader.Query($"SELECT value FROM game_config WHERE key = '{Key}'", row => RowReader.Text(row, 0));
        return rows.Count == 0 ? new Dictionary<string, OriginDetail>() : StoredJson.Read<Dictionary<string, OriginDetail>>(rows[0]);
    }
}
