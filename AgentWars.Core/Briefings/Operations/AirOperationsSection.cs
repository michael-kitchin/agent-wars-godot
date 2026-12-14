using System.Globalization;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Prompts;
using AgentWars.Core.State;
using AgentWars.Core.Text;
using AgentWars.Core.Units;

namespace AgentWars.Core.Briefings.Operations;

/// <summary>Writes the Air Operations Status section.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>briefingSectionsAirOps.ts</c>: one row for each air unit of the seat with its base, what it carries, which enemy units and infrastructure are in its strike range and where it could ferry, and a line about the enemy infrastructure in range.</para>
/// <para>When to use: Once for each briefing of a strategic consultation.</para>
/// <para>Expected outcome: The section text, or an empty text when the seat has no air unit.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AirOperationsSection
{
    /// <summary>The most ferry destinations named for one air unit.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the Ferry Destinations column short.</para>
    /// <para>When to use: By Destinations.</para>
    /// <para>Expected outcome: The number 8.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int MaxFerryDestinations = 8;

    /// <summary>Builds the section.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the seat's air units, the enemy's units and the infrastructure rows of the state.</para>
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
        MatchUnit[] mine = [.. state.Units.Where(unit => unit.Owner == own && unit.Type == UnitType.Air)];
        if (mine.Length == 0)
        {
            return string.Empty;
        }

        MatchUnit[] others = [.. view.Units.Where(unit => unit.Owner != own)];
        int enemyAir = others.Count(unit => unit.Type == UnitType.Air);
        HashSet<HexCell> owned = [.. state.Infrastructure.Where(pair => pair.Value.Airports > 0 && state.Control.GetValueOrDefault(pair.Key) == own && state.Control.ContainsKey(pair.Key)).Select(pair => pair.Key)];
        List<HashSet<HexCell>> envelopes = [];
        List<IReadOnlyList<object?>> rows = [];
        foreach (MatchUnit air in mine)
        {
            HashSet<HexCell> envelope = [.. HexGrid.Disk(air.Cell, CombatValues.AirStrikeRange).Where(view.Map.Hexes.ContainsKey)];
            envelopes.Add(envelope);
            (int urban, int airports, int seaports) = Strikeable(state, envelope, own);
            rows.Add(
            [
                Storage.StoredText.Of(air.Id),
                view.Codes.Code(air.Cell),
                AirCargoLabel.AirLabel(state, air.Id),
                state.Infrastructure.GetValueOrDefault(air.Cell).Airports > 0 ? "yes" : "no",
                state.Control.TryGetValue(air.Cell, out Owner holder) && holder == own ? "yes" : "no",
                others.Count(unit => envelope.Contains(unit.Cell)),
                urban,
                airports,
                seaports,
                Destinations(view, air, owned),
            ]);
        }

        int threatenedAirports = state.Infrastructure.Count(pair => pair.Value.Airports > 0 && IsEnemyHeld(state, pair.Key, own) && envelopes.Any(envelope => envelope.Contains(pair.Key)));
        int threatenedSeaports = state.Infrastructure.Count(pair => pair.Value.Seaports > 0 && IsEnemyHeld(state, pair.Key, own) && envelopes.Any(envelope => envelope.Contains(pair.Key)));
        string[] headers = ["Unit ID", "Base Hex", "Aboard", "Base Intact", "Base Controlled", "Enemy Unit Targets", "Strikeable Urban", "Strikeable Airports", "Strikeable Seaports", "Ferry Destinations"];
        return string.Join('\n', [
            HeadingText.TopLevel(SectionHeadings.AirOperationsStatus),
            string.Empty,
            string.Create(CultureInfo.InvariantCulture, $"Air units: yours={mine.Length}, enemy={enemyAir}."),
            string.Empty,
            .. MarkdownTables.Lines(headers, rows, ["—", "—", "—", "—", "—", "—", "—", "—", "—", "—"]),
            string.Empty,
            string.Create(CultureInfo.InvariantCulture, $"Enemy infrastructure in your current strike envelope: airports={threatenedAirports}, seaports={threatenedSeaports}."),
        ]);
    }

    /// <summary>Tells whether another side controls a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Counts Neutral as another side and an uncontrolled hex as nobody's.</para>
    /// <para>When to use: By Build and Strikeable.</para>
    /// <para>Expected outcome: True when the hex has a controller other than the seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="cell">The hex.</param>
    /// <param name="own">The seat's side.</param>
    private static bool IsEnemyHeld(MatchState state, HexCell cell, Owner own) => state.Control.TryGetValue(cell, out Owner holder) && holder != own;

    /// <summary>Counts the enemy held hexes in a strike envelope by kind of infrastructure.</summary>
    /// <remarks>
    /// <para>Purpose: Shows what an air unit could attack from where it stands.</para>
    /// <para>When to use: By Build, once for each air unit.</para>
    /// <para>Expected outcome: The number of hexes with urban cells, with airports and with seaports.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="envelope">The hexes within strike range.</param>
    /// <param name="own">The seat's side.</param>
    private static (int Urban, int Airports, int Seaports) Strikeable(MatchState state, HashSet<HexCell> envelope, Owner own)
    {
        int urban = 0;
        int airports = 0;
        int seaports = 0;
        foreach ((HexCell cell, HexInfrastructure infra) in state.Infrastructure)
        {
            if (!envelope.Contains(cell) || !IsEnemyHeld(state, cell, own))
            {
                continue;
            }

            urban += infra.UrbanCells > 0 ? 1 : 0;
            airports += infra.Airports > 0 ? 1 : 0;
            seaports += infra.Seaports > 0 ? 1 : 0;
        }

        return (urban, airports, seaports);
    }

    /// <summary>Lists the airports an air unit could ferry to.</summary>
    /// <remarks>
    /// <para>Purpose: Offers only airports the seat holds and the unit can reach, nearest first.</para>
    /// <para>When to use: By Build, once for each air unit.</para>
    /// <para>Expected outcome: Hex codes, at most the destination limit, or "none".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="air">The air unit.</param>
    /// <param name="airports">The airports the seat holds.</param>
    private static string Destinations(CommanderView view, MatchUnit air, HashSet<HexCell> airports)
    {
        System.Collections.Immutable.ImmutableHashSet<HexCell> reachable = FerryRoutes.Reachable(view.Map, view.State, air, airports);
        List<string> codes = [.. airports
            .Where(cell => cell != air.Cell && reachable.Contains(cell))
            .Select(cell => (Cell: cell, Distance: HexLines.Distance(air.Cell, cell) ?? int.MaxValue))
            .OrderBy(row => row.Distance)
            .ThenBy(row => row.Cell.ToString(), StringComparer.Ordinal)
            .Take(MaxFerryDestinations)
            .Select(row => view.Codes.Code(row.Cell))];
        return codes.Count > 0 ? string.Join(", ", codes) : "none";
    }
}
