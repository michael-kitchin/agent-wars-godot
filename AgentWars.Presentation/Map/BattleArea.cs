using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;

namespace AgentWars.Presentation.Map;

/// <summary>The tactical cells of one battle.</summary>
/// <remarks>
/// <para>Purpose: The rule of <c>battle_footprint</c> in the pipeline: every tactical child of the strategic hex, plus each cell within three rings of one of them whose strategic parent is on the map. The cells are sorted by their text, ordinally.</para>
/// <para>When to use: When a battle opens.</para>
/// <para>Expected outcome: The same cells as the pipeline gives for the same hex and map.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleArea
{
    /// <summary>The rings of margin around the hex's children.</summary>
    /// <remarks>
    /// <para>Purpose: Matches <c>TACTICAL_BATTLE_MARGIN_RINGS</c> in the reference build.</para>
    /// <para>When to use: By <see cref="CellsFor(HexCell, IReadOnlySet{HexCell}, int)"/>.</para>
    /// <para>Expected outcome: 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MarginRings = 3;

    /// <summary>Gives the cells of a battle on a map.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the rule to a loaded map.</para>
    /// <para>When to use: When a battle opens.</para>
    /// <para>Expected outcome: The sorted cells.</para>
    /// <para>Exceptions: <see cref="ArgumentException"/> when the hex is not on the map.</para>
    /// </remarks>
    /// <param name="hex">The strategic hex that the battle opens from.</param>
    /// <param name="map">The loaded map.</param>
    public static ImmutableArray<HexCell> CellsFor(HexCell hex, GameMap map) =>
        CellsFor(hex, map.Hexes.Keys.ToHashSet(), map.Profile.Resolutions.Tactical);

    /// <summary>Gives the cells of a battle from the hexes that are on the map.</summary>
    /// <remarks>
    /// <para>Purpose: The rule itself, with no loaded map, so that it can be tested on small sets.</para>
    /// <para>When to use: By tests and by <see cref="CellsFor(HexCell, GameMap)"/>.</para>
    /// <para>Expected outcome: The sorted cells, always holding every child of the hex.</para>
    /// <para>Exceptions: <see cref="ArgumentException"/> when the hex is not on the map or the resolution is not finer than the hex.</para>
    /// </remarks>
    /// <param name="hex">The strategic hex.</param>
    /// <param name="onMap">The strategic hexes that are on the map.</param>
    /// <param name="tacticalResolution">The tactical resolution.</param>
    public static ImmutableArray<HexCell> CellsFor(HexCell hex, IReadOnlySet<HexCell> onMap, int tacticalResolution)
    {
        if (!onMap.Contains(hex))
        {
            throw new ArgumentException($"The battle hex {hex} is not on the map.", nameof(hex));
        }

        if (tacticalResolution <= hex.Resolution)
        {
            throw new ArgumentException($"Tactical resolution {tacticalResolution} is not finer than {hex}.", nameof(tacticalResolution));
        }

        ImmutableArray<HexCell> core = Core(hex, tacticalResolution);
        HashSet<HexCell> cells = [.. core];
        foreach (HexCell child in core)
        {
            foreach (HexCell near in HexGrid.Disk(child, MarginRings))
            {
                if (onMap.Contains(HexGrid.Parent(near, hex.Resolution)))
                {
                    cells.Add(near);
                }
            }
        }

        return [.. cells.OrderBy(cell => cell.ToString(), StringComparer.Ordinal)];
    }

    /// <summary>Gives the tactical children of a hex.</summary>
    /// <remarks>
    /// <para>Purpose: The core of a battle, which stays clear of fog.</para>
    /// <para>When to use: By the battle board and tests.</para>
    /// <para>Expected outcome: Every child at the resolution.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hex">The strategic hex.</param>
    /// <param name="tacticalResolution">The tactical resolution.</param>
    public static ImmutableArray<HexCell> Core(HexCell hex, int tacticalResolution) => HexGrid.Children(hex, tacticalResolution);
}
