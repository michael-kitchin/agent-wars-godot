using AgentWars.Core.Geometry;

namespace AgentWars.Core.Battles.Start;

/// <summary>Where a missile's sub-units start in a battle.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>tacticalMissilePlacement.ts</c>. A missile starts on the cell where it was built when that cell is in the core, and may stand on urban or rubble cells only.</para>
/// <para>When to use: By <see cref="BattleStart"/> for a parent that is a missile.</para>
/// <para>Expected outcome: Pure functions of the cells.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class MissilePlacement
{
    /// <summary>Puts the cell where the missile was built first.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>missilePlacementCellOrder</c>.</para>
    /// <para>When to use: For each missile parent.</para>
    /// <para>Expected outcome: The ordered cells, with the birth cell moved to the front when it is in the core.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="birth">The cell where the missile was built, or null.</param>
    /// <param name="core">The core cells.</param>
    /// <param name="ordered">The ordered core cells.</param>
    public static List<HexCell> CellOrder(HexCell? birth, IReadOnlySet<HexCell> core, IReadOnlyList<HexCell> ordered)
    {
        ArgumentNullException.ThrowIfNull(core);
        ArgumentNullException.ThrowIfNull(ordered);
        return birth is { } cell && core.Contains(cell) ? [cell, .. ordered.Where(candidate => candidate != cell)] : [.. ordered];
    }
}
