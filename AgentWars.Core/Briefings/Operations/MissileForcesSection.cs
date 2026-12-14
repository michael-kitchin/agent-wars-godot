using System.Globalization;
using AgentWars.Core.Geometry;
using AgentWars.Core.Production;
using AgentWars.Core.Prompts;
using AgentWars.Core.State;
using AgentWars.Core.Text;
using AgentWars.Core.Units;

namespace AgentWars.Core.Briefings.Operations;

/// <summary>Writes the Missile Forces section and the launch attention bullet.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>briefingSectionsMissiles.ts</c>: the seat's missiles, the launch range and the explored enemy hexes that a missile can reach, best first.</para>
/// <para>When to use: Once for each briefing of a strategic consultation.</para>
/// <para>Expected outcome: The section text, or an empty text when the seat has no missile.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MissileForcesSection
{
    /// <summary>The targets listed.</summary>
    public const int TargetLimit = 8;

    /// <summary>The line that says no target is in range.</summary>
    public const string NoTargetsLine = "No explored enemy hex with infrastructure is in range of your missiles.";

    private sealed record Reach(UnitId Id, HexCell Cell, HashSet<HexCell> Cells);

    private sealed record Target(HexCell Cell, string Owner, int Urban, int Airports, int Seaports, string Fortified, int EnemyAir, string InRange);

    /// <summary>Writes the rules line.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>missileForcesRulesLine</c>.</para>
    /// <para>When to use: By the section.</para>
    /// <para>Expected outcome: The sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rangeHexes">The launch range.</param>
    public static string RulesLine(int rangeHexes) => string.Create(CultureInfo.InvariantCulture, $"Missile rules: launch range {rangeHexes} hexes from the missile's hex; one launch per missile, then it is gone.");

    /// <summary>Builds the section.</summary>
    /// <remarks>
    /// <para>Purpose: Lists the missiles by ID and the targets that at least one can reach.</para>
    /// <para>When to use: By the briefing.</para>
    /// <para>Expected outcome: The section text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    public static string Build(CommanderView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        List<Reach> reaches = Reaches(view);
        if (reaches.Count == 0)
        {
            return string.Empty;
        }

        string missiles = string.Join('\n', MarkdownTables.Lines(["Unit ID", "Hex"], [.. reaches.Select(row => (IReadOnlyList<object?>)[Storage.StoredText.Of(row.Id), view.Codes.Code(row.Cell)])], ["—", "—"]));
        List<Target> targets = Targets(view, reaches);
        string block = targets.Count == 0
            ? NoTargetsLine
            : string.Join('\n', MarkdownTables.Lines(["Target", "Owner", "City Cells", "Airports", "Seaports", "Fortified", "Enemy Air Based", "In Range Of"], [.. targets.Select(target => (IReadOnlyList<object?>)[view.Codes.Code(target.Cell), target.Owner, target.Urban, target.Airports, target.Seaports, target.Fortified, target.EnemyAir, target.InRange])], ["—", "—", "—", "—", "—", "—", "—", "—"]));
        return string.Join('\n', [HeadingText.TopLevel(SectionHeadings.MissileForces), string.Empty, RulesLine(view.Map.Profile.Rules.MissileRangeHexes), string.Empty, missiles, string.Empty, block]);
    }

    /// <summary>Writes the attention bullet that names the best missile target.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatMissileLaunchAttention</c>.</para>
    /// <para>When to use: By the attention flags.</para>
    /// <para>Expected outcome: The bullet without its dash, or null when no target is in range.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    public static string? LaunchAttention(CommanderView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        List<Reach> reaches = Reaches(view);
        Target? first = reaches.Count == 0 ? null : Targets(view, reaches).FirstOrDefault();
        if (first is null)
        {
            return null;
        }

        string target = view.Codes.Code(first.Cell);
        if (first.Urban == 0)
        {
            return $"Missiles: {first.InRange} can launch. Best target: {target}, a {first.Owner} airport or seaport. Add a missileLaunches entry.";
        }

        return string.Create(CultureInfo.InvariantCulture, $"Missiles: {first.InRange} can launch. Best target: {target}, a {first.Owner} city with {first.Urban} {(first.Urban == 1 ? "city cell" : "city cells")}. Add a missileLaunches entry.");
    }

    private static List<Reach> Reaches(CommanderView view)
    {
        Owner own = Owner.Of(view.Seat);
        int range = view.Map.Profile.Rules.MissileRangeHexes;
        return [.. view.State.Units
            .Where(unit => unit.Owner == own && unit.Type == UnitType.Missile)
            .OrderBy(unit => Storage.StoredText.Of(unit.Id), StringComparer.Ordinal)
            .Select(unit => new Reach(unit.Id, unit.Cell, [.. HexGrid.Disk(unit.Cell, range)]))];
    }

    private static List<Target> Targets(CommanderView view, List<Reach> reaches)
    {
        MatchState state = view.State;
        Owner own = Owner.Of(view.Seat);
        return [.. state.Infrastructure
            .Where(pair => pair.Value.UrbanCells > 0 || pair.Value.Airports > 0 || pair.Value.Seaports > 0)
            .Where(pair => state.Control.TryGetValue(pair.Key, out Owner holder) && holder.Seat is not null && holder != own)
            .Where(pair => view.Perspective.Explored.Contains(pair.Key))
            .Select(pair => (Cell: pair.Key, Infra: pair.Value, InRange: reaches.Where(missile => missile.Cells.Contains(pair.Key)).ToList()))
            .Where(item => item.InRange.Count > 0)
            .OrderByDescending(item => item.Infra.UrbanCells)
            .ThenByDescending(item => item.Infra.Airports)
            .ThenByDescending(item => item.Infra.Seaports)
            .ThenBy(item => item.Cell.ToString(), StringComparer.Ordinal)
            .Take(TargetLimit)
            .Select(item =>
            {
                int fortified = Fortifications.FortifiedCount(state, item.Cell);
                int fortifiable = Fortifications.FortifiableCells(view.Map, state, item.Cell).Length;
                Owner holder = state.Control[item.Cell];
                string owner = state.Seats.FirstOrDefault(seat => Owner.Of(seat.Id) == holder)?.Home.DisplayName ?? string.Empty;
                return new Target(
                    item.Cell,
                    owner,
                    item.Infra.UrbanCells,
                    item.Infra.Airports,
                    item.Infra.Seaports,
                    string.Create(CultureInfo.InvariantCulture, $"{fortified}/{fortified + fortifiable}"),
                    view.Units.Count(unit => unit.Cell == item.Cell && unit.Type == UnitType.Air && unit.Owner != own),
                    string.Join(", ", item.InRange.Select(missile => Storage.StoredText.Of(missile.Id))));
            })];
    }
}
