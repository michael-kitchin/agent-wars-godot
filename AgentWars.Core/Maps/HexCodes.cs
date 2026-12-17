using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Maps;

/// <summary>Gives each hex of a map the two-character code that briefings, prompts and tooltips use for it.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>src/shared/hexLlmCodeAssignment.ts</c>. The hexes are sorted from north to south by the latitude of their centers, then from west to east by longitude, then by the cell's text, and the one at position i gets the characters i / 36 and i % 36 of <c>ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789</c>. It belongs in the core because the prompts of the AI commanders need the same codes as the client's tooltips.</para>
/// <para>When to use: Once for each loaded map.</para>
/// <para>Expected outcome: A table that holds every hex of the map once, with distinct codes.</para>
/// <para>Exceptions: <see cref="InvalidOperationException"/> when a map has more hexes than the 1,296 that two characters can name.</para>
/// </remarks>
public static class HexCodes
{
    /// <summary>The characters of a code, in order.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's alphabet.</para>
    /// <para>When to use: By <see cref="IndexToCode"/>.</para>
    /// <para>Expected outcome: Thirty-six characters.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

    /// <summary>Assigns the codes of a map.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the table once.</para>
    /// <para>When to use: When a map is loaded.</para>
    /// <para>Expected outcome: A code for each hex of the map.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when there are more hexes than codes.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    public static FrozenDictionary<HexCell, string> For(GameMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        GameLog.Debug("Assigning hex codes on {0}", map.Profile.Id);
        if (map.Hexes.Count > Alphabet.Length * Alphabet.Length)
        {
            throw new InvalidOperationException($"{map.Profile.Id} has too many hexes for two-character codes.");
        }

        ImmutableArray<HexCell> ordered = StableOrder(map.Hexes.Keys);
        return ordered.Select((cell, index) => KeyValuePair.Create(cell, IndexToCode(index))).ToFrozenDictionary();
    }

    /// <summary>Puts cells in the order that gives them their codes.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>sortCellsForStableLlmCodes</c>, shared by the strategic codes and the codes of a battle's cells.</para>
    /// <para>When to use: Before codes are given out by position.</para>
    /// <para>Expected outcome: The cells from north to south, then west to east, then by the cell's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The cells, in any order.</param>
    public static ImmutableArray<HexCell> StableOrder(IEnumerable<HexCell> cells)
    {
        ArgumentNullException.ThrowIfNull(cells);
        return
        [
            .. cells
                .Select(cell => (Cell: cell, Center: HexGrid.Center(cell)))
                .OrderByDescending(row => row.Center.Latitude)
                .ThenBy(row => row.Center.Longitude)
                .ThenBy(row => row.Cell.ToString(), StringComparer.Ordinal)
                .Select(row => row.Cell),
        ];
    }

    /// <summary>Turns a position into a code.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>indexToCode</c>.</para>
    /// <para>When to use: By <see cref="For"/> and by the codes of a battle's cells.</para>
    /// <para>Expected outcome: Two characters.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> for a position below zero or above 1,295, with the reference's sentence.</para>
    /// </remarks>
    /// <param name="index">The position, from zero to 1,295.</param>
    public static string IndexToCode(int index)
    {
        if (index < 0 || index >= Alphabet.Length * Alphabet.Length)
        {
            throw new InvalidOperationException($"hexLlmCodeAssignment: code index out of range ({index})");
        }

        return string.Create(CultureInfo.InvariantCulture, $"{Alphabet[index / Alphabet.Length]}{Alphabet[index % Alphabet.Length]}");
    }
}
