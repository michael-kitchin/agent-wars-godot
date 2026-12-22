using System.Collections.Immutable;
using AgentWars.Core.Briefings;
using AgentWars.Core.Campaigns;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Operations;

/// <summary>The sea and shore facts that a lift plan reads.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>buildLiftTerrain</c>. It answers where units may board and land, where ships may sail and how long a sailing takes, with the boarding and landing rules of <see cref="TransportHexes"/> and the sea search of <see cref="RouteSearch"/>.</para>
/// <para>When to use: Built once for each consultation and passed to the lift rules and the sea candidates.</para>
/// <para>Expected outcome: Answers that match the reference. Sea routes use what the seat knows of seaports, and enemy units count wherever they stand.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LiftTerrain
{
    /// <summary>The map that the lift is planned on.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the hexes, land masses and cities that the boarding, landing and sailing queries read.</para>
    /// <para>When to use: Read by the terrain queries of this class.</para>
    /// <para>Expected outcome: The map of the commander's view, set once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly GameMap _map;

    /// <summary>The match with the seaports as the seat knows them.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the boarding and unloading checks of <see cref="TransportHexes"/> see who holds each hex and the seaports of each hex as the seat knows them, so that planning cannot learn that a seaport it cannot see was destroyed.</para>
    /// <para>When to use: Read by the terrain queries of this class.</para>
    /// <para>Expected outcome: The state from <see cref="KnownTransportState"/>, set once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly MatchState _state;

    /// <summary>The seat that plans the lift.</summary>
    /// <remarks>
    /// <para>Purpose: Names the owner for the boarding checks and tells which named units belong to the other sides.</para>
    /// <para>When to use: Read by the terrain queries of this class.</para>
    /// <para>Expected outcome: The seat of the commander's view, set once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly SeatId _seat;

    /// <summary>The ground that ships sail on.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the damage to seaports that the seat knows about, so sea routes use what the seat knows.</para>
    /// <para>When to use: By the sea route searches that measure a sailing.</para>
    /// <para>Expected outcome: A movement board built from the map and the known damage, set once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly MovementGround _sea;

    /// <summary>The ground that troops walk on.</summary>
    /// <remarks>
    /// <para>Purpose: A board with no damage to infrastructure, for the land checks that pick landing hexes.</para>
    /// <para>When to use: By the landing hex and land occupation queries of this class.</para>
    /// <para>Expected outcome: A movement board built from the map with no damage, set once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly MovementGround _land;

    /// <summary>The hexes where units of the other sides stand.</summary>
    /// <remarks>
    /// <para>Purpose: Sailings avoid these hexes, except the two ends of the sailing.</para>
    /// <para>When to use: By the sailing time query.</para>
    /// <para>Expected outcome: The cells of every named unit whose seat differs from the planning seat, set once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ImmutableHashSet<HexCell> _otherSideCells;

    /// <summary>The units that count as enemies and blockers.</summary>
    /// <remarks>
    /// <para>Purpose: Backs <see cref="Units"/> with the list the caller named when the terrain was built.</para>
    /// <para>When to use: Read through <see cref="Units"/> and by the terrain queries.</para>
    /// <para>Expected outcome: The units passed to the constructor, set once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ImmutableArray<MatchUnit> _units;

    /// <summary>The number of sailings measured so far.</summary>
    /// <remarks>
    /// <para>Purpose: Backs <see cref="RouteChecks"/>, which the reference logs.</para>
    /// <para>When to use: Increased each time a sailing is measured.</para>
    /// <para>Expected outcome: A count that starts at zero and only grows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private int _routeChecks;

    /// <summary>Builds the terrain a seat plans its lifts on.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the seaports and control that the seat knows, and the units the seat sees. Land, sea and air planning all count only the enemy units in sight, so a plan can lead to a place that turns out to be defended. The reference counted every unit on the map for sea and air planning.</para>
    /// <para>When to use: Once for each consultation.</para>
    /// <para>Expected outcome: The terrain.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The commander's view, which holds the map and the match.</param>
    public LiftTerrain(CommanderView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        _units = view.Units;
        _map = view.Map;
        _state = KnownTransportState.Of(view);
        _seat = view.Seat;
        _sea = new MovementGround(_map, view.Perspective.KnownDamage());
        _land = new MovementGround(_map, new Dictionary<HexCell, HexInfrastructure>());
        _otherSideCells = [.. view.Units.Where(unit => unit.Owner.Seat != _seat).Select(unit => unit.Cell)];
    }

    /// <summary>The units that count as enemies and blockers</summary>
    /// <remarks>
    /// <para>Purpose: One list for every rule that reads units, so the force, the reinforcers and the protection agree with the terrain.</para>
    /// <para>When to use: Read by the lift rules and the candidate lists.</para>
    /// <para>Expected outcome: The units named when the terrain was built.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<MatchUnit> Units => _units;

    /// <summary>Counts the sailings measured so far.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>routeChecks</c>, which the reference logs.</para>
    /// <para>When to use: After the lift rules ran.</para>
    /// <para>Expected outcome: The count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int RouteChecks => _routeChecks;

    /// <summary>Tells whether the seat's units may board at a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>embarkLegal</c> with <see cref="TransportHexes.CanBoard"/> on the seaports the seat knows. The reference read the true seaports.</para>
    /// <para>When to use: When ports are listed.</para>
    /// <para>Expected outcome: True when boarding is legal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    public bool EmbarkLegal(HexCell cell) => TransportHexes.CanBoard(_map, _state, Owner.Of(_seat), cell);

    /// <summary>Tells whether the seat's units may unload at a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>debarkLegal</c> with <see cref="TransportHexes.CanUnload"/> on the seaports the seat knows. The reference read the true seaports.</para>
    /// <para>When to use: When landing hexes are listed.</para>
    /// <para>Expected outcome: True when unloading is legal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    public bool DebarkLegal(HexCell cell) => TransportHexes.CanUnload(_map, _state, Owner.Of(_seat), cell);

    /// <summary>Tells whether a ship may stand on a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>shipCanEnter</c>: open water, coast, or a land seaport.</para>
    /// <para>When to use: When ports and landing hexes are listed.</para>
    /// <para>Expected outcome: True when a ship may stand there.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    public bool ShipCanEnter(HexCell cell) => NavalMovement.CanOccupy(_sea, cell);

    /// <summary>Measures a sailing in turns.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>sailTurns</c>: the path of a ship that moves two hexes a turn, with no unit in the way.</para>
    /// <para>When to use: When a ship's distance to a port is needed.</para>
    /// <para>Expected outcome: 0 for the same hex, the turns, or null when no path exists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">Where the ship starts.</param>
    /// <param name="to">Where it sails to.</param>
    public int? SailTurns(HexCell from, HexCell to) => Sail(from, to, []);

    /// <summary>Measures a sailing that stays clear of the other sides' units.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>arrivalSailTurns</c>: the hexes of units of other sides block the path, except the two ends.</para>
    /// <para>When to use: When the arrival of a lift is timed.</para>
    /// <para>Expected outcome: 0 for the same hex, the turns, or null when no path exists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">Where the ship starts.</param>
    /// <param name="to">Where it sails to.</param>
    public int? ArrivalSailTurns(HexCell from, HexCell to) => Sail(from, to, _otherSideCells.Remove(from).Remove(to));

    /// <summary>Lists the hexes a force could land on beside a city.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>landingHexes</c>: the city and its six neighbors where units may unload, a ship may stand and the land route to the city is open.</para>
    /// <para>When to use: When a lift target is tested.</para>
    /// <para>Expected outcome: The hexes in code order, empty when none is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="city">The city.</param>
    public ImmutableArray<HexCell> LandingHexes(HexCell city) =>
        [.. HexGrid.Disk(city, 1)
            .Where(cell => _map.Hexes.ContainsKey(cell) && DebarkLegal(cell) && ShipCanEnter(cell) && (cell == city || LandMovement.CanStep(_land, cell, city)))
            .Order()];

    /// <summary>Tells whether a land unit can stand on a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>landUnitCanEnterHex</c> on the map's own terrain: a hex a land unit may occupy whose water share is under the limit.</para>
    /// <para>When to use: When a port is checked for units that muster there.</para>
    /// <para>Expected outcome: True when a land unit may occupy the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    public bool LandUnitCanEnter(HexCell cell) =>
        LandMovement.CanOccupy(_land, cell) && _map.Hexes[cell].LandMass.WaterPercent < GameMapLoader.LandMaxWaterPercent;

    /// <summary>Tells whether a land unit can end its move on a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>landUnitCanOccupyHex</c> on the map's own terrain.</para>
    /// <para>When to use: When an air operation checks that its infantry can hold the city.</para>
    /// <para>Expected outcome: True when a land unit may occupy the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    public bool LandUnitCanOccupy(HexCell cell) => LandMovement.CanOccupy(_land, cell);

    /// <summary>Counts the units of other sides within a radius of a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>enemyUnitsWithin</c>. Every unit counts, a neutral one too, wherever it stands.</para>
    /// <para>When to use: When defenders and contact are counted.</para>
    /// <para>Expected outcome: The count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    /// <param name="radius">The radius in hexes.</param>
    public int EnemyUnitsWithin(HexCell cell, int radius) =>
        _units.Count(unit => unit.Owner.Seat != _seat && HexRange.IsWithin(cell, unit.Cell, radius));

    /// <summary>Measures a sailing around blocked hexes.</summary>
    /// <remarks>
    /// <para>Purpose: One place for the sea search of both sailing measures.</para>
    /// <para>When to use: By <see cref="SailTurns"/> and <see cref="ArrivalSailTurns"/>.</para>
    /// <para>Expected outcome: The turns, or null when no path exists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">Where the ship starts.</param>
    /// <param name="to">Where it sails to.</param>
    /// <param name="blocked">The hexes it may not enter.</param>
    private int? Sail(HexCell from, HexCell to, ImmutableHashSet<HexCell> blocked)
    {
        if (from == to)
        {
            return 0;
        }

        _routeChecks++;
        ImmutableArray<HexCell> path = RouteSearch.NavalPath(_sea, from, to, blocked);
        return path.IsEmpty ? null : DistanceTool.NavalTurns(path.Length - 1, OneTurnMoves.RangeOf(UnitType.Naval), NavalMovement.IsLandSeaport(_sea, from));
    }
}
