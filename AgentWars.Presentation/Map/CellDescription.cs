using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Map;

/// <summary>The one-line description of a selected hex.</summary>
/// <remarks>
/// <para>Purpose: Shows the hex ID, its terrain and the height at its center.</para>
/// <para>When to use: When the selection changes.</para>
/// <para>Expected outcome: Text with <c>\n</c> endings and invariant digits.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CellDescription
{
    /// <summary>Describes a hex.</summary>
    /// <remarks>
    /// <para>Purpose: The label text.</para>
    /// <para>When to use: After a click that selected a hex.</para>
    /// <para>Expected outcome: For example <c>831f9dfffffffff  Mountain  2,112 m</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="surface">The surface, for the height.</param>
    /// <param name="cell">The hex.</param>
    public static string Describe(GameMap map, MapSurface surface, HexCell cell)
    {
        string terrain = map.Hexes.TryGetValue(cell, out StrategicHex? hex)
            ? hex.Terrain.ToString()
            : map.TacticalCells.TryGetValue(cell, out TacticalCell tactical) ? tactical.Terrain.ToString() : "Off the map";
        TexelPoint texel = surface.Frame.TexelAt(HexGrid.Center(cell));
        int column = (int)Math.Floor(texel.Column);
        int row = Math.Clamp((int)Math.Floor(texel.Row), 0, surface.Frame.Rows - 1);
        column = surface.Frame.Wraps ? ((column % surface.Frame.Columns) + surface.Frame.Columns) % surface.Frame.Columns : Math.Clamp(column, 0, surface.Frame.Columns - 1);
        int meters = surface.MetersAt(column, row);
        return string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{cell}  {terrain}  {meters:N0} m");
    }
}
