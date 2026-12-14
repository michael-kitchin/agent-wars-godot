using System.Collections.Immutable;
using AgentWars.Core.Briefings;
using AgentWars.Core.Geometry;

namespace AgentWars.Core.Diplomacy;

/// <summary>Turns hex codes into cells and back for a zone.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>ZoneCodeTranslator</c>: the two directions, so that tests can use a small map of two cells.</para>
/// <para>When to use: By <see cref="AgreementZoneCodes"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="CodeToCell">Reads a code, or returns null for an unknown one.</param>
/// <param name="CellToCode">Writes a code, or returns null for an unknown cell.</param>
public sealed record ZoneCodeTranslator(Func<string, HexCell?> CodeToCell, Func<HexCell, string?> CellToCode)
{
    /// <summary>The translator of a map.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>STRATEGIC_ZONE_CODE_TRANSLATOR</c>: a code is trimmed and upper-cased, and an unknown or malformed one is null, never an exception.</para>
    /// <para>When to use: When a reply is recorded or a ledger is shown.</para>
    /// <para>Expected outcome: A translator over the codes of the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="codes">The codes of the map.</param>
    public static ZoneCodeTranslator For(MapCodes codes)
    {
        ArgumentNullException.ThrowIfNull(codes);
        return new ZoneCodeTranslator(code => codes.TryCell(code.Trim().ToUpperInvariant()), codes.TryCode);
    }
}
