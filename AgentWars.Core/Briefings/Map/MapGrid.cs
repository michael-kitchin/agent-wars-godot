using System.Collections.Immutable;
using AgentWars.Core.Geometry;

namespace AgentWars.Core.Briefings.Map;

/// <summary>One positioned cell of the projected map grid.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>GridCell</c>. It couples a cell with its briefing code and its place in the sparse grid.</para>
/// <para>When to use: Produced by the grid projections and read by the renderer.</para>
/// <para>Expected outcome: A row that grows toward the south and a column that grows toward the east.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The map hex.</param>
/// <param name="Code">The two-character briefing code of the hex.</param>
/// <param name="Row">The zero-based row.</param>
/// <param name="Column">The zero-based column.</param>
/// <param name="Latitude">The latitude of the hex center in degrees.</param>
/// <param name="Longitude">The longitude of the hex center in degrees.</param>
public sealed record MapGridCell(HexCell Cell, string Code, int Row, int Column, double Latitude, double Longitude);

/// <summary>The sparse grid of one patch of the map.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>HexGrid</c>. It holds the occupied slots and the extents that pad the empty ones.</para>
/// <para>When to use: Passed from a projection to <see cref="MapRenderer"/>.</para>
/// <para>Expected outcome: The rows and columns bound every occupied slot.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cells">The occupied slots.</param>
/// <param name="Rows">The number of rows.</param>
/// <param name="Columns">One more than the highest column index.</param>
/// <param name="IndentFirstRow">True when the first row is the indented one, as in a window cut from a larger map.</param>
public sealed record MapGrid(ImmutableArray<MapGridCell> Cells, int Rows, int Columns, bool IndentFirstRow = false);

/// <summary>What the map shows about one hex.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>HexMapCellState</c>, strategic fields only. The fortified flag is left out until battles are ported.</para>
/// <para>When to use: Built for each drawn hex by <see cref="MapHexStates"/> and read by the renderer.</para>
/// <para>Expected outcome: Fog shows as a question mark and hides enemy counts.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record MapCellState
{
    /// <summary>Whether the hex is water.</summary>
    /// <remarks>
    /// <para>Purpose: Picks the background glyph of the hex in the drawn map.</para>
    /// <para>When to use: Set by <see cref="MapHexStates.Build"/> for the strategic map and by <see cref="Battles.Tools.BattleMapWindow"/> for a battle map; read by <see cref="MapRenderer.Render"/>.</para>
    /// <para>Expected outcome: True draws a dot for water; false draws an x for land.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool IsWater { get; init; }

    /// <summary>Whether the seat has seen or explored the hex.</summary>
    /// <remarks>
    /// <para>Purpose: Hides what fog keeps from the seat.</para>
    /// <para>When to use: Set by <see cref="MapHexStates.Build"/> for the strategic map and by <see cref="Battles.Tools.BattleMapWindow"/> for a battle map; read by <see cref="MapRenderer.Render"/>.</para>
    /// <para>Expected outcome: False draws a question mark in place of the hex's features, and the enemy count is zero; true on every hex when fog is off and on every battle cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool IsDiscovered { get; init; }

    /// <summary>Whether the hex holds an airport that the seat knows of.</summary>
    /// <remarks>
    /// <para>Purpose: Picks the airport glyph of the hex.</para>
    /// <para>When to use: Set by <see cref="MapHexStates.Build"/> for the strategic map and by <see cref="Battles.Tools.BattleMapWindow"/> for a battle map; read by <see cref="MapRenderer.Render"/>.</para>
    /// <para>Expected outcome: True draws A, or B with a seaport, upper case when the seat controls the hex; false on a battle cell that is rubble.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HasAirport { get; init; }

    /// <summary>Whether the hex holds a seaport that the seat knows of.</summary>
    /// <remarks>
    /// <para>Purpose: Picks the seaport glyph of the hex.</para>
    /// <para>When to use: Set by <see cref="MapHexStates.Build"/> for the strategic map and by <see cref="Battles.Tools.BattleMapWindow"/> for a battle map; read by <see cref="MapRenderer.Render"/>.</para>
    /// <para>Expected outcome: True draws S, or B with an airport, upper case when the seat controls the hex; false on a battle cell that is rubble.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HasSeaport { get; init; }

    /// <summary>The number of urban cells that the seat knows of on the hex.</summary>
    /// <remarks>
    /// <para>Purpose: Marks a city hex that holds no port or fortification.</para>
    /// <para>When to use: Set by <see cref="MapHexStates.Build"/> for the strategic map and by <see cref="Battles.Tools.BattleMapWindow"/> for a battle map; read by <see cref="MapRenderer.Render"/>.</para>
    /// <para>Expected outcome: Above zero draws U or u; a battle cell counts 1 when urban and not rubble, else 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int UrbanCount { get; init; }

    /// <summary>Whether the seat controls the hex, as far as it knows.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the hex's feature glyph upper case for the seat's own hexes.</para>
    /// <para>When to use: Set by <see cref="MapHexStates.Build"/> for the strategic map and by <see cref="Battles.Tools.BattleMapWindow"/> for a battle map; read by <see cref="MapRenderer.Render"/>; a battle map sets it from the control of the battle's hex for every cell.</para>
    /// <para>Expected outcome: True for upper case glyphs; false for a hex another side or nobody holds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool ControlledByOwn { get; init; }

    /// <summary>The number of the seat's own units on the hex.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the seat's presence, which covers the feature glyph.</para>
    /// <para>When to use: Set by <see cref="MapHexStates.Build"/> for the strategic map and by <see cref="Battles.Tools.BattleMapWindow"/> for a battle map; read by <see cref="MapRenderer.Render"/>.</para>
    /// <para>Expected outcome: Above zero draws a star, or a hash when enemy units are there too; zero draws no presence mark.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int OwnUnits { get; init; }

    /// <summary>The number of units of other sides that the seat sees on the hex.</summary>
    /// <remarks>
    /// <para>Purpose: Shows enemy presence, which covers the feature glyph.</para>
    /// <para>When to use: Set by <see cref="MapHexStates.Build"/> for the strategic map and by <see cref="Battles.Tools.BattleMapWindow"/> for a battle map; read by <see cref="MapRenderer.Render"/>.</para>
    /// <para>Expected outcome: Above zero draws a bang, or a hash with own units; zero on an undiscovered hex, whatever stands there.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int EnemyUnits { get; init; }

    /// <summary>Whether a fortification on the cell belongs to the seat.</summary>
    /// <remarks>
    /// <para>Purpose: Marks fortified cells on a battle map that holds no port.</para>
    /// <para>When to use: Set by <see cref="Battles.Tools.BattleMapWindow"/> only; read by <see cref="MapRenderer.Render"/>.</para>
    /// <para>Expected outcome: Null when the cell holds no fortification, and always on the strategic map; true draws F and false draws f.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool? FortifiedByOwn { get; init; }
}
