using AgentWars.Core.Logging;

namespace AgentWars.Core.Terrain;

/// <summary>The terrain cover rules, ported from the reference's <c>terrainCoverRules.ts</c>.</summary>
/// <remarks>
/// <para>Purpose: Cover lowers a shooter's hit number by the target's terrain. Forests give 2 and 1, mountains 2 and 0, wetlands 1 and 0, and every other category 0 and 0. Urban or rubble gives 2 and 1, a city 2 and 1, and rugged ground 2 and 0. Each column takes the largest value of all the sources that apply.</para>
/// <para>When to use: When resolving a shot or an air strike, and when showing the cover of a hex.</para>
/// <para>Expected outcome: Values of 0, 1 or 2. The rules only read, so nothing here changes state.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TerrainCoverRules
{
    /// <summary>The cover that urban and rubble cells give.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>URBAN_OR_RUBBLE_TERRAIN_COVER</c>.</para>
    /// <para>When to use: By <see cref="PairFor"/>.</para>
    /// <para>Expected outcome: 2 against ground and naval fire, 1 against air.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <summary>The cover that an urban or a rubble cell gives.</summary>
    /// <remarks>
    /// <para>Purpose: The battle rules name urban and rubble cells next to the terrain kinds.</para>
    /// <para>When to use: When the cover rule is written for a battle.</para>
    /// <para>Expected outcome: 2 against surface fire and 1 against an air strike.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly TerrainCoverPair UrbanOrRubble = new(2, 1);

    /// <summary>The cover that a city hex gives.</summary>
    /// <remarks>
    /// <para>Purpose: Matches the reference's literals for a city hex.</para>
    /// <para>When to use: By <see cref="PairFor"/>.</para>
    /// <para>Expected outcome: 2 against ground and naval fire, 1 against air.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly TerrainCoverPair City = new(2, 1);

    /// <summary>The ground and naval cover of a rugged hex.</summary>
    /// <remarks>
    /// <para>Purpose: Matches the reference's literal for a rugged hex, which gives no air cover.</para>
    /// <para>When to use: By <see cref="PairFor"/>.</para>
    /// <para>Expected outcome: 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int RuggedSurface = 2;

    /// <summary>Finds the cover that a category gives by itself.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>TERRAIN_COVER_BY_CATEGORY</c>.</para>
    /// <para>When to use: By <see cref="PairFor"/>.</para>
    /// <para>Expected outcome: The pair for the category.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="category">The terrain category.</param>
    public static TerrainCoverPair ForCategory(TacticalMovementCategory category) => category switch
    {
        TacticalMovementCategory.Forests => new TerrainCoverPair(2, 1),
        TacticalMovementCategory.Mountains => new TerrainCoverPair(2, 0),
        TacticalMovementCategory.Wetlands => new TerrainCoverPair(1, 0),
        _ => new TerrainCoverPair(0, 0),
    };

    /// <summary>Finds the cover of a place against both kinds of shooter.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>terrainCoverPairFor</c>. It reads the terrain category with the parent terrain <c>land</c>, then takes the larger value in each column across the terrain, urban or rubble, city and rugged sources.</para>
    /// <para>When to use: When the cover of a target is needed.</para>
    /// <para>Expected outcome: A pair of 0, 1 or 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="place">The target hex or cell.</param>
    public static TerrainCoverPair PairFor(TerrainCoverPlace place)
    {
        GameLog.Trace("Cover pair for kind {0}", place.TerrainKind);
        TerrainCoverPair terrain = ForCategory(TerrainCategories.FromTerrainKind(place.TerrainKind, "land"));
        TerrainCoverPair urban = place.IsUrban || place.IsRubble ? UrbanOrRubble : default;
        TerrainCoverPair city = place.IsCity ? City : default;
        int rugged = place.IsRugged ? RuggedSurface : 0;
        return new TerrainCoverPair(
            Math.Max(Math.Max(terrain.Surface, urban.Surface), Math.Max(city.Surface, rugged)),
            Math.Max(Math.Max(terrain.Air, urban.Air), city.Air));
    }

    /// <summary>Finds the cover of a place against one kind of shooter.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>terrainCoverFor</c>.</para>
    /// <para>When to use: When resolving one shot.</para>
    /// <para>Expected outcome: 0, 1 or 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="place">The target hex or cell.</param>
    /// <param name="shooter">Which column to read.</param>
    public static int CoverFor(TerrainCoverPlace place, TerrainCoverShooter shooter)
    {
        GameLog.Trace("Cover for kind {0} against {1}", place.TerrainKind, shooter);
        TerrainCoverPair pair = PairFor(place);
        return shooter == TerrainCoverShooter.Air ? pair.Air : pair.Surface;
    }

    /// <summary>Tells which cover column a unit type shoots against.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>terrainCoverShooterForUnitType</c>. Unit types stay text until they are ported.</para>
    /// <para>When to use: When resolving a shot by a unit.</para>
    /// <para>Expected outcome: <see cref="TerrainCoverShooter.Air"/> for exactly <c>air</c>, and <see cref="TerrainCoverShooter.Surface"/> for anything else.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unitType">The unit type name.</param>
    public static TerrainCoverShooter ShooterForUnitType(string unitType)
    {
        GameLog.Trace("Cover shooter for unit type {0}", unitType);
        return string.Equals(unitType, "air", StringComparison.Ordinal) ? TerrainCoverShooter.Air : TerrainCoverShooter.Surface;
    }
}
