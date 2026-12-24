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

    /// <summary>A missile with the hexes it can reach.</summary>
    /// <remarks>
    /// <para>Purpose: Pairs each launcher with its range so targets can be matched against it.</para>
    /// <para>When to use: Inside this class, by Reaches and Targets.</para>
    /// <para>Expected outcome: One launcher and its disk of hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Id">The missile's unit ID.</param>
    /// <param name="Cell">The hex it stands in.</param>
    /// <param name="Cells">The hexes within the launch range.</param>
    private sealed record Reach(UnitId Id, HexCell Cell, HashSet<HexCell> Cells);

    /// <summary>An enemy hex that a missile can reach, with what it holds.</summary>
    /// <remarks>
    /// <para>Purpose: Holds one row of the target table, already worked out for the text.</para>
    /// <para>When to use: Inside this class, made by <c>Targets</c> and read when the table and the first target are written.</para>
    /// <para>Expected outcome: One hex with its holder, infrastructure, fortification count, enemy aircraft and the missiles that reach it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed record Target
    {
        /// <summary>The enemy hex that a missile can reach.</summary>
        /// <remarks>
        /// <para>Purpose: Names the target in the table and in the launch bullet.</para>
        /// <para>When to use: Set by <c>Targets</c>; read by <see cref="Build"/> and <see cref="LaunchAttention"/>, which print its briefing code.</para>
        /// <para>Expected outcome: An explored hex that another seat controls and that holds city cells, an airport or a seaport.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public required HexCell Cell { get; init; }

        /// <summary>The name of the home of the side that controls the target hex.</summary>
        /// <remarks>
        /// <para>Purpose: Tells the commander whose hex the missile would hit.</para>
        /// <para>When to use: Set by <c>Targets</c>; read by <see cref="Build"/> and <see cref="LaunchAttention"/>.</para>
        /// <para>Expected outcome: The home's display name; empty when no seat matches the controller.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public required string Owner { get; init; }

        /// <summary>The number of city cells on the target hex.</summary>
        /// <remarks>
        /// <para>Purpose: Ranks targets, the hexes with most city cells first, and picks the wording of the launch bullet.</para>
        /// <para>When to use: Set by <c>Targets</c>; read by <see cref="Build"/> and <see cref="LaunchAttention"/>.</para>
        /// <para>Expected outcome: Zero or more; zero makes the bullet call the target an airport or seaport.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public required int Urban { get; init; }

        /// <summary>The number of airports on the target hex.</summary>
        /// <remarks>
        /// <para>Purpose: Ranks targets after city cells, and fills the Airports column.</para>
        /// <para>When to use: Set by <c>Targets</c>; read by <see cref="Build"/>.</para>
        /// <para>Expected outcome: Zero or more.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public required int Airports { get; init; }

        /// <summary>The number of seaports on the target hex.</summary>
        /// <remarks>
        /// <para>Purpose: Ranks targets after airports, and fills the Seaports column.</para>
        /// <para>When to use: Set by <c>Targets</c>; read by <see cref="Build"/>.</para>
        /// <para>Expected outcome: Zero or more.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public required int Seaports { get; init; }

        /// <summary>The fortified cells of the target hex over all its fortifiable cells.</summary>
        /// <remarks>
        /// <para>Purpose: Shows the commander how well the target is protected.</para>
        /// <para>When to use: Set by <c>Targets</c>; read by <see cref="Build"/>.</para>
        /// <para>Expected outcome: Text such as <c>2/5</c>: fortified cells, a slash, and fortified plus still fortifiable cells.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public required string Fortified { get; init; }

        /// <summary>The number of aircraft of other sides that the seat sees on the target hex.</summary>
        /// <remarks>
        /// <para>Purpose: Shows the commander whether a strike would also hit based aircraft.</para>
        /// <para>When to use: Set by <c>Targets</c>; read by <see cref="Build"/>.</para>
        /// <para>Expected outcome: Zero or more, counting only the units in the seat's view.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public required int EnemyAir { get; init; }

        /// <summary>The ids of the seat's missiles that can reach the target hex.</summary>
        /// <remarks>
        /// <para>Purpose: Tells the commander which missile to launch at the target.</para>
        /// <para>When to use: Set by <c>Targets</c>; read by <see cref="Build"/> and <see cref="LaunchAttention"/>.</para>
        /// <para>Expected outcome: Stored unit ids in id order, joined with a comma and a space; never empty, because a target needs at least one missile in range.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public required string InRange { get; init; }
    }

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

        return string.Create(CultureInfo.InvariantCulture, $"Missiles: {first.InRange} can launch. Best target: {target}, a {first.Owner} city with {first.Urban} {Counted.Word(first.Urban, "city cell", "city cells")}. Add a missileLaunches entry.");
    }

    /// <summary>Lists the seat's missiles with the hexes each can reach.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the section and the attention bullet one list of launchers, ordered by unit ID, each with the disk of hexes within the map's missile range.</para>
    /// <para>When to use: By <see cref="Build"/> and <see cref="LaunchAttention"/> before they look for targets.</para>
    /// <para>Expected outcome: One entry for each missile the seat owns, or an empty list when it has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    private static List<Reach> Reaches(CommanderView view)
    {
        Owner own = Owner.Of(view.Seat);
        int range = view.Map.Profile.Rules.MissileRangeHexes;
        return [.. view.State.Units
            .Where(unit => unit.Owner == own && unit.Type == UnitType.Missile)
            .OrderBy(unit => Storage.StoredText.Of(unit.Id), StringComparer.Ordinal)
            .Select(unit => new Reach(unit.Id, unit.Cell, [.. HexGrid.Disk(unit.Cell, range)]))];
    }

    /// <summary>Picks the best enemy hexes that at least one missile can reach.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps explored hexes with city cells, airports or seaports that another seat controls, ranks them by city cells, airports, seaports and then hex name, and adds the owner, fortification count, enemy air units there and the missiles in range.</para>
    /// <para>When to use: By <see cref="Build"/> and <see cref="LaunchAttention"/> once the launchers are known.</para>
    /// <para>Expected outcome: At most <see cref="TargetLimit"/> targets, best first, or an empty list when none is in range.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="reaches">The launchers from <see cref="Reaches"/>.</param>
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
                return new Target
                {
                    Cell = item.Cell,
                    Owner = owner,
                    Urban = item.Infra.UrbanCells,
                    Airports = item.Infra.Airports,
                    Seaports = item.Infra.Seaports,
                    Fortified = string.Create(CultureInfo.InvariantCulture, $"{fortified}/{fortified + fortifiable}"),
                    EnemyAir = view.Units.Count(unit => unit.Cell == item.Cell && unit.Type == UnitType.Air && unit.Owner != own),
                    InRange = string.Join(", ", item.InRange.Select(missile => Storage.StoredText.Of(missile.Id))),
                };
            })];
    }
}
