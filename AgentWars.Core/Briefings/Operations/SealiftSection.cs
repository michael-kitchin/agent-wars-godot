using System.Globalization;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Geometry;
using AgentWars.Core.Prompts;
using AgentWars.Core.State;
using AgentWars.Core.Text;
using AgentWars.Core.Units;

namespace AgentWars.Core.Briefings.Operations;

/// <summary>Writes the Naval Transport Status section.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>briefingSectionsSealift.ts</c>: one row for each ship of the seat with its hex, whether it sits in a controlled seaport, what it carries and the nearest hex where units may board.</para>
/// <para>When to use: Once for each briefing of a strategic consultation.</para>
/// <para>Expected outcome: The section text, or an empty text when the seat has no ship.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SealiftSection
{
    /// <summary>Builds the section.</summary>
    /// <remarks>
    /// <para>Purpose: Counts the slots that the cargo uses out of the four that a ship has.</para>
    /// <para>When to use: By the briefing.</para>
    /// <para>Expected outcome: The section text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    public static string Build(CommanderView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        MatchState state = view.State;
        Owner own = Owner.Of(view.Seat);
        MatchUnit[] ships = [.. state.Units.Where(unit => unit.Owner == own && unit.Type == UnitType.Naval)];
        if (ships.Length == 0)
        {
            return string.Empty;
        }

        MatchUnit[] land = [.. state.Units.Where(unit => unit.Owner == own && (unit.Type == UnitType.Infantry || unit.Type == UnitType.Armor))];
        MatchState known = KnownTransportState.Of(view);
        List<HexCell> boardable = [.. view.Map.Hexes.Keys.Where(cell => TransportHexes.CanBoard(view.Map, known, own, cell))];
        List<IReadOnlyList<object?>> rows = [];
        foreach (MatchUnit ship in ships)
        {
            MatchUnit[] aboard = [.. land.Where(unit => unit.Carrier == ship.Id)];
            int armor = aboard.Count(unit => unit.Type == UnitType.Armor);
            int infantry = aboard.Count(unit => unit.Type == UnitType.Infantry);
            rows.Add(
            [
                Storage.StoredText.Of(ship.Id),
                view.Codes.Code(ship.Cell),
                state.Control.TryGetValue(ship.Cell, out Owner holder) && holder == own ? "yes" : "no",
                state.Infrastructure.GetValueOrDefault(ship.Cell).Seaports > 0 ? "yes" : "no",
                string.Create(CultureInfo.InvariantCulture, $"infantry {infantry}, armor {armor}"),
                string.Create(CultureInfo.InvariantCulture, $"{CargoSlots.SlotsUsed(aboard.Select(unit => unit.Type))}/{CargoSlots.ShipSlots}"),
                NearestEmbark(view, ship.Cell, boardable),
            ]);
        }

        string[] headers = ["Unit ID", "Hex", "Your control", "Seaport Here", "Aboard", "Capacity Used", "Nearest Embark Hex"];
        return string.Join('\n', [HeadingText.TopLevel(SectionHeadings.NavalTransportStatus), string.Empty, .. MarkdownTables.Lines(headers, rows, ["—", "—", "—", "—", "—", "—", "—"])]);
    }

    /// <summary>Finds the closest hex where units may board a ship.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the commander where a ship can pick up units, using the shortest hop count that the unit assessment tool measures from the ship's hex.</para>
    /// <para>When to use: By <see cref="Build"/> once for each ship, with the hexes the seat may board from.</para>
    /// <para>Expected outcome: The hex name with its hex distance, or a dash when no hex may be boarded or none can be reached.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="from">The ship's hex.</param>
    /// <param name="boardable">The hexes where the seat may board.</param>
    private static string NearestEmbark(CommanderView view, HexCell from, List<HexCell> boardable)
    {
        if (boardable.Count == 0)
        {
            return "—";
        }

        Dictionary<HexCell, int> hops = AssessUnitTool.HopsFrom(from, boardable);
        (HexCell Cell, int Distance)? best = null;
        foreach (HexCell cell in boardable)
        {
            if (hops.TryGetValue(cell, out int distance) && (best is null || distance < best.Value.Distance))
            {
                best = (cell, distance);
            }
        }

        return best is { } found ? string.Create(CultureInfo.InvariantCulture, $"{view.Codes.Code(found.Cell)} at hex distance {found.Distance}") : "—";
    }
}
