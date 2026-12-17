using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Terrain;

namespace AgentWars.Core.Battles.Fire;

/// <summary>The terrain cover of a battle's cells.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>createTacticalTerrainCoverLookup</c> and <c>tacticalCellCoverPlace</c>. A cell's cover comes from its terrain kind and its urban and rubble flags, read from the battle's terrain, and from the shared table of <see cref="TerrainCoverRules"/>.</para>
/// <para>When to use: When the dice of an air strike or ranged fire in a battle subtract the cover of the target's cell.</para>
/// <para>Expected outcome: Pure functions of the battle's terrain.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleCover
{
    /// <summary>Describes what gives one battle cell its cover.</summary>
    /// <remarks>
    /// <para>Purpose: The cell's effective terrain kind (its own, else its hex's) with its urban and rubble flags. Rugged and city cover belong to the strategic map and do not apply.</para>
    /// <para>When to use: By <see cref="Of"/>, and by a briefing that names the source of cover.</para>
    /// <para>Expected outcome: The place.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The battle's terrain.</param>
    /// <param name="cell">The cell.</param>
    public static TerrainCoverPlace PlaceOf(TacticalTerrain terrain, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        return new TerrainCoverPlace
        {
            TerrainKind = TerrainKindNames.Of(terrain.KindAt(cell)),
            IsUrban = terrain.Flags.Urban.Contains(cell),
            IsRubble = terrain.Flags.Rubble.Contains(cell),
        };
    }

    /// <summary>Gives the cover that one kind of shooter faces at a cell.</summary>
    /// <remarks>
    /// <para>Purpose: The value a roll subtracts from the attacker's hit number.</para>
    /// <para>When to use: For each shot at a battle cell.</para>
    /// <para>Expected outcome: A number from 0 to 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The battle's terrain.</param>
    /// <param name="cell">The target's cell.</param>
    /// <param name="shooter">The column of the table the shot reads.</param>
    public static int Of(TacticalTerrain terrain, HexCell cell, TerrainCoverShooter shooter)
    {
        GameLog.Trace("Reading the cover of {0}", cell);
        return TerrainCoverRules.CoverFor(PlaceOf(terrain, cell), shooter);
    }

    /// <summary>Builds the lookup that a battle's dice read.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's lookup function, as a delegate over the terrain.</para>
    /// <para>When to use: Once for a battle's ranged phase or air strikes.</para>
    /// <para>Expected outcome: A function from cell and shooter column to cover.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The battle's terrain.</param>
    public static Func<HexCell, TerrainCoverShooter, int> Lookup(TacticalTerrain terrain)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        return (cell, shooter) => Of(terrain, cell, shooter);
    }
}
