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
    /// <summary>True for a water hex, false for land.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies true for a water hex, false for land.</para>
    /// <para>When to use: Set it when a <see cref="MapCellState"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool IsWater { get; init; }

    /// <summary>False for a hex under fog that the seat has not seen.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies false for a hex under fog that the seat has not seen.</para>
    /// <para>When to use: Set it when a <see cref="MapCellState"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool IsDiscovered { get; init; }

    /// <summary>True when the hex holds an airport.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies true when the hex holds an airport.</para>
    /// <para>When to use: Set it when a <see cref="MapCellState"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HasAirport { get; init; }

    /// <summary>True when the hex holds a seaport.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies true when the hex holds a seaport.</para>
    /// <para>When to use: Set it when a <see cref="MapCellState"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HasSeaport { get; init; }

    /// <summary>The number of urban cells.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the number of urban cells.</para>
    /// <para>When to use: Set it when a <see cref="MapCellState"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int UrbanCount { get; init; }

    /// <summary>True when the seat controls the hex.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies true when the seat controls the hex.</para>
    /// <para>When to use: Set it when a <see cref="MapCellState"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool ControlledByOwn { get; init; }

    /// <summary>The number of the seat's own units on the hex.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the number of the seat's own units on the hex.</para>
    /// <para>When to use: Set it when a <see cref="MapCellState"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int OwnUnits { get; init; }

    /// <summary>The number of other units the seat sees on the hex.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the number of other units the seat sees on the hex.</para>
    /// <para>When to use: Set it when a <see cref="MapCellState"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int EnemyUnits { get; init; }

    /// <summary>Null when the cell holds no fortification, otherwise whether it belongs to the seat. Only battle maps set it.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies null when the cell holds no fortification, otherwise whether it belongs to the seat. Only battle maps set it.</para>
    /// <para>When to use: Set it when a <see cref="MapCellState"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool? FortifiedByOwn { get; init; }
}
