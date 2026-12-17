using System.Text;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Briefings.Map;

/// <summary>The drawing of one patch, with the features its unit markers hid.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>HexAsciiMapResult</c>.</para>
/// <para>When to use: Returned by <see cref="MapRenderer.Render"/>.</para>
/// <para>Expected outcome: Two text lines for each grid row.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Text">The drawing.</param>
/// <param name="Displaced">The code and glyph of each feature that a unit marker covers, in drawing order.</param>
public sealed record RenderedMap(string Text, IReadOnlyList<(string Code, string Feature)> Displaced);

/// <summary>Draws a grid as text.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>hexMapRenderer.ts</c>. Each hex shows its code above a terrain glyph and an overlay glyph.</para>
/// <para>When to use: By the operational map and the <c>get_map</c> tool.</para>
/// <para>Expected outcome: The reference's text, byte for byte.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MapRenderer
{
    /// <summary>The overlay glyph of a hex with nothing to show.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>emptyOverlayGlyph</c>.</para>
    /// <para>When to use: By the overlay choice.</para>
    /// <para>Expected outcome: A hyphen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string EmptyOverlay = "-";

    /// <summary>Draws a grid.</summary>
    /// <remarks>
    /// <para>Purpose: Odd rows are indented by one space, empty slots are two spaces, and each line loses its trailing spaces.</para>
    /// <para>When to use: Once for each patch.</para>
    /// <para>Expected outcome: The drawing and the displaced features.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when a drawn hex has no state.</para>
    /// </remarks>
    /// <param name="grid">The grid.</param>
    /// <param name="states">What the map shows about each hex.</param>
    public static RenderedMap Render(MapGrid grid, IReadOnlyDictionary<HexCell, MapCellState> states)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(states);
        GameLog.Debug("Drawing a grid of {0} rows and {1} columns", grid.Rows, grid.Columns);
        Dictionary<(int Row, int Column), MapGridCell> occupied = [];
        foreach (MapGridCell cell in grid.Cells)
        {
            occupied[(cell.Row, cell.Column)] = cell;
        }

        List<(string Code, string Feature)> displaced = [];
        List<string> lines = [];
        for (int row = 0; row < grid.Rows; row++)
        {
            StringBuilder top = new();
            StringBuilder bottom = new();
            if (grid.IndentFirstRow ? row % 2 == 0 : row % 2 == 1)
            {
                top.Append(' ');
                bottom.Append(' ');
            }

            for (int column = 0; column < grid.Columns; column++)
            {
                if (!occupied.TryGetValue((row, column), out MapGridCell? cell))
                {
                    top.Append("  ");
                    bottom.Append("  ");
                }
                else
                {
                    MapCellState state = states.TryGetValue(cell.Cell, out MapCellState? found) ? found : throw new InvalidOperationException($"hex-map-renderer: missing HexMapCellState for {cell.Cell}");
                    string? presence = Presence(state);
                    string structure = Structure(state);
                    if (presence is not null && structure != "?" && structure != EmptyOverlay)
                    {
                        displaced.Add((cell.Code, structure));
                    }

                    top.Append(cell.Code);
                    bottom.Append(state.IsWater ? '.' : 'x').Append(presence ?? structure);
                }

                if (column < grid.Columns - 1)
                {
                    top.Append(' ');
                    bottom.Append(' ');
                }
            }

            lines.Add(top.ToString().TrimEnd());
            lines.Add(bottom.ToString().TrimEnd());
        }

        return new RenderedMap(string.Join('\n', lines), displaced);
    }

    /// <summary>Picks the overlay glyph for a hex's features.</summary>
    /// <remarks>
    /// <para>Purpose: Capital letters mark what the seat controls. An undiscovered hex is a question mark.</para>
    /// <para>When to use: By <see cref="Render"/>.</para>
    /// <para>Expected outcome: One glyph.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The hex's state.</param>
    private static string Structure(MapCellState state)
    {
        if (!state.IsDiscovered)
        {
            return "?";
        }

        bool upper = state.ControlledByOwn;
        return (state.HasAirport, state.HasSeaport) switch
        {
            (true, true) => upper ? "B" : "b",
            (true, false) => upper ? "A" : "a",
            (false, true) => upper ? "S" : "s",
            (false, false) when state.FortifiedByOwn is { } fortified => fortified ? "F" : "f",
            _ => state.UrbanCount > 0 ? (upper ? "U" : "u") : EmptyOverlay,
        };
    }

    /// <summary>Picks the glyph for the units on a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Units cover the structure glyph.</para>
    /// <para>When to use: By <see cref="Render"/>.</para>
    /// <para>Expected outcome: A hash for both sides, a star for own units, a bang for others, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The hex's state.</param>
    private static string? Presence(MapCellState state) => (state.OwnUnits > 0, state.EnemyUnits > 0) switch
    {
        (true, true) => "#",
        (true, false) => "*",
        (false, true) => "!",
        _ => null,
    };
}
