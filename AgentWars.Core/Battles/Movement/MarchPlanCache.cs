using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Randomness;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Movement;

/// <summary>One question to the march plan cache.</summary>
/// <remarks>
/// <para>Purpose: Holds the arguments of the reference's <c>planTacticalMarchWithSessionCache</c> that vary from one march to the next.</para>
/// <para>When to use: Build one for each planned march.</para>
/// <para>Expected outcome: A value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record MarchQuery
{
    /// <summary>The cell the march starts in.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the cell the march starts in.</para>
    /// <para>When to use: Set it when a <see cref="MarchQuery"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell From { get; init; }

    /// <summary>The goal.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the goal.</para>
    /// <para>When to use: Set it when a <see cref="MarchQuery"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell To { get; init; }

    /// <summary>The type the unit marches as.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the type the unit marches as.</para>
    /// <para>When to use: Set it when a <see cref="MarchQuery"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required UnitType MoveType { get; init; }

    /// <summary>The movement points of the beat.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the movement points of the beat.</para>
    /// <para>When to use: Set it when a <see cref="MarchQuery"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double Budget { get; init; }

    /// <summary>The cells the mover may march over.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the cells the mover may march over.</para>
    /// <para>When to use: Set it when a <see cref="MarchQuery"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required MarchSet Set { get; init; }

    /// <summary>The weather that applies to the mover.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the weather that applies to the mover.</para>
    /// <para>When to use: Set it when a <see cref="MarchQuery"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required MarchWeather Weather { get; init; }

    /// <summary>The terrain bonus category of the mover, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the terrain bonus category of the mover, or null.</para>
    /// <para>When to use: Set it when a <see cref="MarchQuery"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required TacticalMovementCategory? Bonus { get; init; }
}

/// <summary>A memory of the last march plans of one battle.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>tacticalMovementPlanningCache.ts</c>. A beat asks for the same march several times, once for each check and preview. The cache keeps the last 64 plans, and drops them all when the battle, its beat or its terrain changes. It changes no answer.</para>
/// <para>When to use: Create one for each battle runner and pass it to every march plan of that battle. It is not static, because several matches can share a process.</para>
/// <para>Expected outcome: The same plan that <see cref="MarchPlanner.Plan"/> would give.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MarchPlanCache
{
    /// <summary>The number of plans the cache keeps.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>MAX_PLAN_MEMO_ENTRIES</c>.</para>
    /// <para>When to use: In tests that fill the cache.</para>
    /// <para>Expected outcome: 64.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxEntries = 64;

    /// <summary>The kept plans, the least recently used first.</summary>
    /// <remarks>
    /// <para>Purpose: A hit moves the entry to the end, and a miss drops the oldest when the cache is full.</para>
    /// <para>When to use: By <see cref="Plan"/> only.</para>
    /// <para>Expected outcome: At most <see cref="MaxEntries"/> plans.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly OrderedDictionary<string, MarchPlan> _memo = [];

    /// <summary>The identity of the terrain the kept plans were made on.</summary>
    /// <remarks>
    /// <para>Purpose: A different identity clears the plans.</para>
    /// <para>When to use: By <see cref="Plan"/> only.</para>
    /// <para>Expected outcome: The battle id, the beat and the terrain signature.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private string _terrainKey = string.Empty;

    /// <summary>Gets the number of kept plans.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test see the limit and the clearing.</para>
    /// <para>When to use: In tests.</para>
    /// <para>Expected outcome: Zero to <see cref="MaxEntries"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Count => _memo.Count;

    /// <summary>Plans a march, from the memory when the same march was planned on the same terrain.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>planTacticalMarchWithSessionCache</c>.</para>
    /// <para>When to use: For every march plan of a battle.</para>
    /// <para>Expected outcome: The plan, kept for the next ask.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle, which names the beat.</param>
    /// <param name="terrain">The battle's terrain.</param>
    /// <param name="query">The march.</param>
    public MarchPlan Plan(Battle battle, TacticalTerrain terrain, MarchQuery query)
    {
        ArgumentNullException.ThrowIfNull(battle);
        ArgumentNullException.ThrowIfNull(terrain);
        ArgumentNullException.ThrowIfNull(query);
        string terrainKey = $"{battle.Id}|{battle.Beat}|{terrain.Signature}";
        if (!string.Equals(terrainKey, _terrainKey, StringComparison.Ordinal))
        {
            GameLog.Trace("The march plan cache starts over for battle {0}", battle.Id);
            _terrainKey = terrainKey;
            _memo.Clear();
        }

        string key = KeyOf(query);
        if (_memo.TryGetValue(key, out MarchPlan? hit))
        {
            _memo.Remove(key);
            _memo[key] = hit;
            return hit;
        }

        var context = new MarchStepContext(terrain, query.MoveType, query.Set, new MarchEnds(query.From, query.To), query.Weather, query.Bonus);
        MarchPlan fresh = MarchPlanner.Plan(context, query.Budget);
        while (_memo.Count >= MaxEntries)
        {
            _memo.RemoveAt(0);
        }

        _memo[key] = fresh;
        return fresh;
    }

    /// <summary>Builds the memory key of a march.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's key: both cells, the type, the budget, the set, the weather when on, the tags and the bonus category.</para>
    /// <para>When to use: By <see cref="Plan"/> only.</para>
    /// <para>Expected outcome: A text that differs whenever the answer could.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="query">The march.</param>
    private static string KeyOf(MarchQuery query)
    {
        ImmutableArray<HexCell> cells = query.Set.Cells;
        string set = $"S{cells.Length}:{StableHash.Of(string.Concat(cells.Select(cell => cell.ToString())))}";
        string weather = query.Weather.Enabled ? query.Weather.State?.ToString() ?? string.Empty : string.Empty;
        string tags = string.Join(',', query.Weather.Tags);
        return string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{query.From}|{query.To}|{query.MoveType}|{query.Budget}|{set}|{weather}|{tags}|tb:{query.Bonus}");
    }
}
