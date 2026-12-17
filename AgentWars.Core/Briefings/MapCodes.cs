using System.Collections.Frozen;
using System.Runtime.CompilerServices;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;

namespace AgentWars.Core.Briefings;

/// <summary>The two-character hex codes of one map, in both directions.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>briefing/map/hexCoordinates.ts</c> and <c>hexCodeTranslator.ts</c>, strategic mode only. Prompts name a hex by its code, and a model's tool arguments and replies name it the same way. The codes of a battle's cells are in <see cref="AgentWars.Core.Battles.BattleArea"/>.</para>
/// <para>When to use: Through <see cref="For"/>, which builds the table once for each loaded map.</para>
/// <para>Expected outcome: Every hex of the map has one code, and every code finds its hex.</para>
/// <para>Exceptions: <see cref="InvalidOperationException"/> from <see cref="Cell"/> and <see cref="Code"/> with the reference's sentences, so a tool can turn a wrong code into a message.</para>
/// </remarks>
public sealed class MapCodes
{
    /// <summary>The tables of the maps that are loaded, by map.</summary>
    /// <remarks>
    /// <para>Purpose: Builds each map's table once and lets it go with the map.</para>
    /// <para>When to use: By <see cref="For"/>.</para>
    /// <para>Expected outcome: One entry for each map that was asked for and still lives.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly ConditionalWeakTable<GameMap, MapCodes> Built = [];

    /// <summary>The code of each hex.</summary>
    /// <remarks>
    /// <para>Purpose: The outward direction.</para>
    /// <para>When to use: By <see cref="Code"/>.</para>
    /// <para>Expected outcome: Every hex of the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly FrozenDictionary<HexCell, string> _codes;

    /// <summary>The hex of each code.</summary>
    /// <remarks>
    /// <para>Purpose: The inward direction.</para>
    /// <para>When to use: By <see cref="Cell"/> and <see cref="TryCell"/>.</para>
    /// <para>Expected outcome: Every code that <see cref="_codes"/> holds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly FrozenDictionary<string, HexCell> _cells;

    /// <summary>Makes the table from the codes.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps both directions in step.</para>
    /// <para>When to use: By <see cref="For"/>.</para>
    /// <para>Expected outcome: A table.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="assigned">The code of each hex.</param>
    private MapCodes(FrozenDictionary<HexCell, string> assigned)
    {
        _codes = assigned;
        _cells = assigned.ToFrozenDictionary(pair => pair.Value, pair => pair.Key, StringComparer.Ordinal);
    }

    /// <summary>Gives the codes of a map.</summary>
    /// <remarks>
    /// <para>Purpose: One table for each map, shared by every consultation.</para>
    /// <para>When to use: When a briefing, a tool or a reply names hexes.</para>
    /// <para>Expected outcome: The table, built on the first call for the map.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the map is null.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    public static MapCodes For(GameMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        GameLog.Trace("Reading the hex codes of {0}", map.Profile.Id);
        return Built.GetValue(map, loaded => new MapCodes(HexCodes.For(loaded)));
    }

    /// <summary>Tells whether text is a code of this map.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>isValidHexCode</c>, for a check that must not throw.</para>
    /// <para>When to use: Before a reply's or a tool's code is used.</para>
    /// <para>Expected outcome: True for a code the map assigned, and false for anything else, lower case included.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="code">The text.</param>
    public bool IsValid(string? code) => TryCell(code) is not null;

    /// <summary>Finds the hex of a code.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>getH3IndexForCode</c>.</para>
    /// <para>When to use: When a model's text may hold a wrong code.</para>
    /// <para>Expected outcome: The hex, or null for a text that is not two capital letters or digits and for an unassigned code.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="code">The text.</param>
    public HexCell? TryCell(string? code) => code is not null && HasCodeShape(code) && _cells.TryGetValue(code, out HexCell cell) ? cell : null;

    /// <summary>Gives the hex of a code, or refuses it.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>codeToH3</c>.</para>
    /// <para>When to use: When a wrong code is a failure of the caller.</para>
    /// <para>Expected outcome: The hex.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> for a text of the wrong shape, and for a code the map did not assign.</para>
    /// </remarks>
    /// <param name="code">The text.</param>
    public HexCell Cell(string code)
    {
        ArgumentNullException.ThrowIfNull(code);
        if (!HasCodeShape(code))
        {
            throw new InvalidOperationException($"hex-code-translator: invalid hex code format \"{code}\"");
        }

        return _cells.TryGetValue(code, out HexCell cell) ? cell : throw new InvalidOperationException($"hex-code-translator: unknown hex code \"{code}\" for mode=strategic");
    }

    /// <summary>Gives the code of a hex.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>h3ToCode</c>.</para>
    /// <para>When to use: When a prompt or a tool answer names a hex.</para>
    /// <para>Expected outcome: Two characters.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the hex is not on the map.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    public string Code(HexCell cell) =>
        _codes.TryGetValue(cell, out string? code) ? code : throw new InvalidOperationException("hex-code-translator: no code for H3 in active context (mode=strategic)");

    /// <summary>Gives the code of a hex that may not be on the map.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a caller leave out an unknown hex without catching an exception.</para>
    /// <para>When to use: When the hex comes from a stored record.</para>
    /// <para>Expected outcome: Two characters, or null for a hex that is not on the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    public string? TryCode(HexCell cell) => _codes.GetValueOrDefault(cell);

    /// <summary>Tells whether text has the shape of a code.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>HEX_CODE_PATTERN</c>, <c>^[A-Z0-9]{2}$</c>. A regular expression in .NET lets a final newline pass, and JavaScript's does not, so the check is written out.</para>
    /// <para>When to use: By the lookups above.</para>
    /// <para>Expected outcome: True for exactly two capital letters or digits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    public static bool HasCodeShape(string text) => text.Length == 2 && text.All(character => character is >= 'A' and <= 'Z' or >= '0' and <= '9');
}
