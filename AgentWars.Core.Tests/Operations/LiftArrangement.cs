using System.Collections.Immutable;
using AgentWars.Core.Briefings;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Operations;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Operations;

/// <summary>A seat with eight infantry units and two ships on a port, and an enemy coastal city that the infantry cannot walk to.</summary>
/// <remarks>
/// <para>Purpose: Ports the <c>arrange</c> helper of the reference's campaign lift tests on the Caribbean island start of the exported matches, where each home is an island of its own.</para>
/// <para>When to use: By the campaign lift tests, through <see cref="Build"/>.</para>
/// <para>Expected outcome: The map, the state, the seat and the hexes that the cases place more units on.</para>
/// <para>Exceptions: <see cref="InvalidOperationException"/> when the map has no such city.</para>
/// </remarks>
internal sealed record LiftArrangement(GameMap Map, MatchState State, SeatId Seat, SeatId Enemy, HexCell City, HexCell Port, HexCell InfantryHex, HexCell ShipHex)
{
    /// <summary>The turn the lifts are launched on.</summary>
    public const int Turn = 5;

    /// <summary>Builds the arrangement.</summary>
    /// <remarks>
    /// <para>Purpose: Clears the seat's units, places the force on a port it controls, and picks a city of the other seat that ships can reach and the infantry cannot.</para>
    /// <para>When to use: At the start of each case.</para>
    /// <para>Expected outcome: The maritime posture is stored, so one ship carries four of the eight infantry, and no hex counts as a city but the target.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the map has no suitable hexes.</para>
    /// </remarks>
    /// <param name="infantry">How many infantry the seat has at the port.</param>
    /// <param name="ships">How many ships the seat has beside the port.</param>
    /// <param name="posture">The posture the seat has stored, or null for none.</param>
    public static LiftArrangement Build(int infantry = 8, int ships = 2, Posture? posture = Posture.Maritime)
    {
        (GameMap map, MatchState start) = AiStates.Start(ExportedAi.Match("islands"));
        MatchSeat own = start.Seats[0];
        MatchSeat other = start.Seats[1];
        ImmutableSortedDictionary<HexCell, HexInfrastructure> noCities = map.Hexes.ToImmutableSortedDictionary(pair => pair.Key, pair => pair.Value.Infrastructure with { UrbanCells = 0 });
        MatchState state = start with { Units = [], Infrastructure = noCities, TurnNumber = Turn, StandingOrders = ImmutableSortedDictionary<UnitId, StandingOrder>.Empty };
        HexCell origin = own.Home.Hexes.First(cell => map.Hexes[cell].Terrain != TerrainKind.Water);
        Dictionary<HexCell, int> reach = CampaignLand.Steps(map, [origin], 8);
        HexCell port = reach.Keys.Order().First(cell => cell != origin && map.Hexes[cell].Terrain == TerrainKind.Coastal);
        HexCell infantryHex = HexGrid.Disk(port, 1).Order().First(cell => cell != port && map.Hexes.TryGetValue(cell, out StrategicHex? hex) && hex.Terrain != TerrainKind.Water && reach.ContainsKey(cell));
        HexCell shipHex = HexGrid.Disk(port, 1).Order().First(cell => map.Hexes.TryGetValue(cell, out StrategicHex? hex) && hex.Terrain == TerrainKind.Water);
        state = state with
        {
            Infrastructure = state.Infrastructure.SetItem(port, new HexInfrastructure(0, 0, 1)),
            Control = state.Control.SetItem(port, Owner.Of(own.Id)),
        };
        state = state with { Units = state.Units.AddRange(Force(own, infantryHex, shipHex, infantry, ships)) };
        state = posture is { } stored ? state.WithSeat(own.Id, seat => seat with { Memory = seat.Memory with { Posture = new StoredPosture(stored, 1) } }) : state;
        Dictionary<HexCell, int> walkable = CampaignLand.Steps(map, [infantryHex], CampaignRules.ReachLimitSteps);
        var terrain = new LiftTerrain(CommanderView.For(map, state, own.Id), state.Units);
        HexCell city = other.Home.Hexes.Order().First(cell =>
            map.Hexes[cell].Terrain == TerrainKind.Coastal && !walkable.ContainsKey(cell) && HexRange.Distance(shipHex, cell) > 7
            && terrain.LandingHexes(cell).Any(landing => terrain.SailTurns(port, landing) is not null));
        state = state with
        {
            Infrastructure = state.Infrastructure.SetItem(city, new HexInfrastructure(4, 0, 0)),
            Control = state.Control.SetItem(city, Owner.Of(other.Id)),
        };
        return new LiftArrangement(map, state, own.Id, other.Id, city, port, infantryHex, shipHex);
    }

    /// <summary>The view of the seat.</summary>
    public CommanderView View => CommanderView.For(Map, State, Seat);

    /// <summary>Stores a campaign on the city.</summary>
    /// <remarks>
    /// <para>Purpose: The lift launch reads the stored target.</para>
    /// <para>When to use: Before a launch.</para>
    /// <para>Expected outcome: The seat's campaign names the city and approaches by sea, with the given source and cancel turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="source">Who chose the target.</param>
    /// <param name="liftCancelledTurn">The turn a lift was cancelled, or null.</param>
    public LiftArrangement WithCampaign(CampaignSource source = CampaignSource.Engine, int? liftCancelledTurn = null) =>
        this with
        {
            State = State.WithSeat(Seat, seat => seat with
            {
                Memory = seat.Memory with
                {
                    Campaign = new Campaign { Target = City, Phase = CampaignPhase.Assault, Source = source, ChosenTurn = 1, Approach = CampaignApproach.Sea, LiftCancelledTurn = liftCancelledTurn },
                },
            }),
        };

    /// <summary>Gives the seat a pact with the enemy whose city only counts as theirs because it lies in their home.</summary>
    /// <remarks>
    /// <para>Purpose: The engine must spare the home of a pact partner, also when the seat has never seen who holds the city.</para>
    /// <para>When to use: In the cases about pact partners.</para>
    /// <para>Expected outcome: An active non-aggression agreement from turn 1 to 20, fog of war, and a city that nobody controls and that is the one hex the seat has not explored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public LiftArrangement WithPactOverUnseenCity()
    {
        var pact = new SideAgreement(1, Seat, Enemy, AgreementKind.NonAggression, 1, 20) { Status = AgreementStatus.Active, Intent = AgreementIntent.Keep };
        ImmutableSortedDictionary<HexCell, HexIntel> explored = Map.Hexes.Keys.Where(cell => cell != City).ToImmutableSortedDictionary(cell => cell, _ => new HexIntel(false, 1));
        MatchState unseen = State with
        {
            Settings = State.Settings with { FogOfWar = true },
            Control = State.Control.Remove(City),
            Diplomacy = State.Diplomacy with { Agreements = [pact] },
        };

        // A seat knows the printed counts of a hex that it has not explored, so the city must be on the map too.
        GameMap printed = Map with { Hexes = Map.Hexes.SetItem(City, Map.Hexes[City] with { Infrastructure = State.Infrastructure[City] }) };
        return this with { Map = printed, State = unseen.WithSeat(Seat, seat => seat with { Intel = seat.Intel with { Hexes = explored } }) };
    }

    /// <summary>Puts infantry of the other seat on a hex.</summary>
    /// <remarks>
    /// <para>Purpose: The required force counts the units that wait at the target.</para>
    /// <para>When to use: Before a launch.</para>
    /// <para>Expected outcome: The given number of enemy infantry units on the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    /// <param name="count">How many units.</param>
    public LiftArrangement WithDefenders(HexCell cell, int count)
    {
        MatchSeat other = State.Seats.First(seat => seat.Id == Enemy);
        return this with { State = State with { Units = State.Units.AddRange(Enumerable.Range(0, count).Select(index => Placed(other, UnitType.Infantry, 800 + index, cell))) } };
    }

    /// <summary>A map hex a number of hops from the city.</summary>
    /// <remarks>
    /// <para>Purpose: The reinforcer cases place enemy units at a known distance.</para>
    /// <para>When to use: With the target city.</para>
    /// <para>Expected outcome: The first hex of the ring in order.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the map has none.</para>
    /// </remarks>
    /// <param name="ring">The hops.</param>
    public HexCell RingHex(int ring) =>
        HexGrid.Disk(City, ring).Where(cell => HexRange.Distance(City, cell) == ring && Map.Hexes.ContainsKey(cell)).Order().First();

    /// <summary>Makes a unit with a high ordinal.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the units that the cases add.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: A unit of the seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The owner.</param>
    /// <param name="type">The unit type.</param>
    /// <param name="ordinal">The ordinal.</param>
    /// <param name="cell">Where it stands.</param>
    public static MatchUnit Placed(MatchSeat seat, UnitType type, int ordinal, HexCell cell) =>
        new(new UnitId(seat.Code, type, ordinal), Owner.Of(seat.Id), cell, new UnitOrigin(cell, null, TerrainKind.Plains, false), ordinal);

    /// <summary>Makes the infantry and ships of the arrangement.</summary>
    /// <remarks>
    /// <para>Purpose: The arrangement needs a chosen number of infantry beside the port and ships on the water.</para>
    /// <para>When to use: Called by <see cref="Build"/>.</para>
    /// <para>Expected outcome: Infantry first and then ships, each numbered from 700.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="own">The seat that owns the units.</param>
    /// <param name="infantryHex">Where the infantry stands.</param>
    /// <param name="shipHex">Where the ships stand.</param>
    /// <param name="infantry">How many infantry.</param>
    /// <param name="ships">How many ships.</param>
    private static IEnumerable<MatchUnit> Force(MatchSeat own, HexCell infantryHex, HexCell shipHex, int infantry, int ships) =>
        Enumerable.Range(0, infantry).Select(index => Placed(own, UnitType.Infantry, 700 + index, infantryHex))
            .Concat(Enumerable.Range(0, ships).Select(index => Placed(own, UnitType.Naval, 700 + index, shipHex)));
}
