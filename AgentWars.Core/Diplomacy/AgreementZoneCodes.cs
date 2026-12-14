using System.Collections.Immutable;
using AgentWars.Core.Geometry;

namespace AgentWars.Core.Diplomacy;

/// <summary>Reads and writes the zone of a no-entry agreement.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>zoneCodesToH3</c> and <c>zoneH3ToCodes</c>.</para>
/// <para>When to use: When a reply is recorded or a ledger is shown.</para>
/// <para>Expected outcome: Pure functions.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AgreementZoneCodes
{
    /// <summary>Turns codes into the cells of a zone.</summary>
    /// <remarks>
    /// <para>Purpose: Each code is trimmed, upper-cased and looked up. An unknown code, a repeated cell, and any cell beyond the sixth are counted as dropped.</para>
    /// <para>When to use: When a reply names a zone.</para>
    /// <para>Expected outcome: The cells in the order given, and how many codes were dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="codes">The codes.</param>
    /// <param name="translator">The translator.</param>
    public static (ImmutableArray<HexCell> Cells, int Dropped) ToCells(IEnumerable<string> codes, ZoneCodeTranslator translator)
    {
        ArgumentNullException.ThrowIfNull(codes);
        ArgumentNullException.ThrowIfNull(translator);
        List<HexCell> cells = [];
        int dropped = 0;
        foreach (string code in codes)
        {
            HexCell? cell = translator.CodeToCell(code.Trim().ToUpperInvariant());
            if (cell is not { } found || cells.Contains(found) || cells.Count >= AgreementLimits.ZoneMaxHexes)
            {
                dropped++;
                continue;
            }

            cells.Add(found);
        }

        return ([.. cells], dropped);
    }

    /// <summary>Turns the cells of a zone into codes.</summary>
    /// <remarks>
    /// <para>Purpose: A cell without a code is skipped.</para>
    /// <para>When to use: When a ledger is shown.</para>
    /// <para>Expected outcome: The codes in the order of the cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The cells.</param>
    /// <param name="translator">The translator.</param>
    public static ImmutableArray<string> ToCodes(IEnumerable<HexCell> cells, ZoneCodeTranslator translator)
    {
        ArgumentNullException.ThrowIfNull(cells);
        ArgumentNullException.ThrowIfNull(translator);
        return [.. cells.Select(translator.CellToCode).OfType<string>()];
    }
}
