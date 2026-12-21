using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Briefings;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Operations;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Operations;

/// <summary>Tests the air drop rows, ported from the reference's air candidate tests.</summary>
/// <remarks>
/// <para>Purpose: Proves that the search returns a drop of up to two infantry units onto an empty city from the airport the drop uses, and nothing when the city is occupied or fortified or the infantry cannot walk. The geometry is found on the North America start of the exported commander matches, where the weather is off unless a case turns it on.</para>
/// <para>When to use: Part of the operation tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AirOperationCandidatesTests
{
    /// <summary>Takes the units out of a view, so that no unit blocks a hex.</summary>
    /// <remarks>
    /// <para>Purpose: A terrain with no units makes every land hex free for the test.</para>
    /// <para>When to use: When a test builds a <see cref="LiftTerrain"/> that must see no unit.</para>
    /// <para>Expected outcome: The same view with an empty list of units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view.</param>
    internal static CommanderView NoUnits(CommanderView view) => view with { Perspective = view.Perspective with { Units = [] } };

    /// <summary>An empty city in range of the air unit uses that airport.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the plain case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One air row that musters and lands on the airport with the infantry unit and the air unit, clear, three turns away.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AnEmptyCityInRangeOfTheAirUnitUsesThatAirport()
    {
        Field field = Field.Build();
        MatchState state = field.Arrange(field.Ring2[0], infantry: [field.Two]);

        ImmutableArray<OperationCandidate> candidates = field.Search(state);

        OperationCandidate row = Assert.Single(candidates);
        Assert.Equal(OperationChoiceMethod.Air, row.Method);
        Assert.Equal(field.Airport, row.Muster);
        Assert.Equal(field.Airport, row.Landing);
        Assert.Equal(Field.UnitIds(state, UnitType.Infantry), row.Units);
        Assert.Equal(Field.UnitIds(state, UnitType.Air), row.Carriers);
        Assert.True(row.Clear);
        Assert.Equal(3, row.EtaTurns);
    }

    /// <summary>An airport infantry cannot walk into takes only infantry already on it.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the water airport case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No row for infantry two steps away, and one row for the infantry on the airport.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AnAirportInfantryCannotWalkIntoTakesOnlyInfantryAlreadyOnIt()
    {
        Field field = Field.Build();
        Field flooded = field with { Map = Field.WithWater(field.Map, field.Airport) };

        Assert.Empty(flooded.Search(flooded.Arrange(field.Ring2[0], infantry: [field.Two])));
        MatchState onIt = flooded.Arrange(field.Ring2[0], infantry: [field.Two, field.Airport]);
        OperationCandidate row = Assert.Single(flooded.Search(onIt));
        Assert.Equal(onIt.Units.Where(unit => unit.Type == UnitType.Infantry && unit.Cell == field.Airport).Select(unit => unit.Id), row.Units);
    }

    /// <summary>A city in range only of a second airport ferries there first.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the ferry case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One row that lands on the second airport, four turns away.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ACityInRangeOnlyOfASecondAirportFerriesThereFirst()
    {
        Field field = Field.Build();
        MatchState state = field.Arrange(field.FarCity, infantry: [field.Two], extraAirports: [field.Second]);

        OperationCandidate row = Assert.Single(field.Search(state));

        Assert.Equal(field.Second, row.Landing);
        Assert.Equal(field.Airport, row.Muster);
        Assert.Equal(4, row.EtaTurns);
    }

    /// <summary>An occupied city and a fortified city are not listed.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the refusal case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No row for either city.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AnOccupiedCityAndAFortifiedCityAreNotListed()
    {
        Field field = Field.Build();
        MatchState occupied = field.Arrange(field.Ring2[0], infantry: [field.Two], defenders: [field.Ring2[0]]);
        MatchState fortified = field.Arrange(field.Ring2[1], infantry: [field.Two]);
        fortified = fortified with { FortifiedCells = fortified.FortifiedCells.SetItem(field.Ring2[1], [.. HexGrid.Children(field.Ring2[1], field.Map.Profile.Resolutions.Tactical).Take(2)]) };

        Assert.Empty(field.Search(occupied));
        Assert.Empty(field.Search(fortified));
    }

    /// <summary>No infantry in reach gives no candidate.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the no infantry case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No row.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void NoInfantryInReachGivesNoCandidate()
    {
        Field field = Field.Build();

        Assert.Empty(field.Search(field.Arrange(field.Ring2[0], infantry: [])));
    }

    /// <summary>A named objective restricts the list to that city.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the named city case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One row for the second city.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ANamedObjectiveRestrictsTheListToThatCity()
    {
        Field field = Field.Build();
        MatchState state = field.Arrange(field.Ring2[0], infantry: [field.Two], extraCities: [field.Ring2[1]]);

        OperationCandidate row = Assert.Single(field.Search(state, field.Ring2[1]));

        Assert.Equal(field.Ring2[1], row.Objective);
    }

    /// <summary>An air option takes up to two nearest infantry and times the farther one.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the two units case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The infantry unit one step away and the one two steps away, in that order, and three turns.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AnAirOptionTakesUpToTwoNearestInfantryAndTimesTheFartherOne()
    {
        Field field = Field.Build();
        MatchState state = field.Arrange(field.Ring2[0], infantry: [field.Two, field.Mid, field.Two]);

        OperationCandidate row = field.Search(state)[0];

        Assert.Equal(2, row.Units.Length);
        MatchUnit[] picked = [.. row.Units.Select(id => state.Units.First(unit => unit.Id == id))];
        Assert.Equal([field.Mid, field.Two], picked.Select(unit => unit.Cell));
        Assert.Equal(3, row.EtaTurns);
    }

    /// <summary>Snow shortens a ferry to an airport the air unit is not acclimated for.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the weather case: in a snowy month the long ferry hop is allowed only with the weather off or for a unit born where snow falls.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No row landing on the snowy airport for an untagged unit, and one for the same unit with the weather off or with a snow-tagged birth hex.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void SnowShortensAFerryToAnAirportTheAirUnitIsNotAcclimatedFor()
    {
        Field field = Field.Build();
        (HexCell far, HexCell city, HexCell home, HexCell infantryHex) = field.SnowGeometry();
        HexCell untaggedBirth = field.Map.Hexes.Keys.Order().First(cell => !WeatherRules.TagsFor(field.Map, cell).Contains(WeatherState.Snow) && field.Map.Weather.ContainsKey(cell));
        HexCell snowBirth = field.Map.Hexes.Keys.Order().First(cell => WeatherRules.TagsFor(field.Map, cell).Contains(WeatherState.Snow));

        bool Lands(BonusLevel weather, HexCell birth)
        {
            Field cased = field with { Airport = home };
            MatchState state = cased.Arrange(city, infantry: [infantryHex], extraAirports: [far], airBirth: birth);
            state = state with { TurnNumber = 1, Settings = state.Settings with { Bonuses = state.Settings.Bonuses with { Weather = weather, StartMonth = 1 } } };
            return cased.Search(state).Any(row => row.Landing == far);
        }

        Assert.False(Lands(BonusLevel.Low, untaggedBirth));
        Assert.True(Lands(BonusLevel.Off, untaggedBirth));
        Assert.True(Lands(BonusLevel.Low, snowBirth));
    }

    /// <summary>The geometry of the cases and the means to arrange a state on it.</summary>
    /// <remarks>
    /// <para>Purpose: One airport with infantry one and two steps away, two cities two hexes away, a second airport four hexes away with a city beside it, found on the map.</para>
    /// <para>When to use: At the start of each case.</para>
    /// <para>Expected outcome: Hexes that satisfy the rules above.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the map has no such place.</para>
    /// </remarks>
    internal sealed record Field(GameMap Map, MatchState Start, SeatId Seat, HexCell Airport, HexCell Mid, HexCell Two, ImmutableArray<HexCell> Ring2, HexCell Second, HexCell FarCity)
    {
        /// <summary>Searches the exported with-human map for the geometry the cases need.</summary>
        /// <remarks>
        /// <para>Purpose: Finds an airport with open land one and two steps away, a ring of other hexes, a second airport four hexes away and a city only the second can strike.</para>
        /// <para>When to use: Called at the start of each case.</para>
        /// <para>Expected outcome: The first matching field, scanning hexes in sorted order, with bonuses off.</para>
        /// </remarks>
        /// <exception cref="InvalidOperationException">The map has no airport with that geometry.</exception>
        public static Field Build()
        {
            (GameMap map, MatchState start) = AiStates.Start(ExportedAi.Match("with-human"));
            start = start with { Settings = start.Settings with { Bonuses = MatchBonuses.Off } };
            var terrain = new LiftTerrain(NoUnits(CommanderView.For(map, start, start.Seats[1].Id)));
            bool Open(HexCell cell) => map.Hexes.TryGetValue(cell, out StrategicHex? hex) && hex.Terrain != TerrainKind.Water && terrain.LandUnitCanOccupy(cell) && hex.Role != HexRole.NeutralBorder;
            foreach (HexCell airport in map.Hexes.Keys.Order().Where(Open))
            {
                Dictionary<HexCell, int> steps = CampaignLand.Steps(map, [airport], 2);
                HexCell[] ring1 = [.. HexGrid.Disk(airport, 1).Where(cell => cell != airport && Open(cell) && steps.GetValueOrDefault(cell, 99) == 1).Order()];
                if (ring1.Length == 0)
                {
                    continue;
                }

                HexCell mid = ring1[0];
                HashSet<HexCell> inner = [.. HexGrid.Disk(airport, 1)];
                HexCell? two = HexGrid.Disk(mid, 1).Order().Where(cell => !inner.Contains(cell) && Open(cell) && steps.GetValueOrDefault(cell, 99) == 2).Select(cell => (HexCell?)cell).FirstOrDefault();
                HexCell[] ring2 = [.. HexGrid.Disk(airport, 2).Where(cell => !inner.Contains(cell) && Open(cell) && cell != two).Order()];
                if (two is null || ring2.Length < 2)
                {
                    continue;
                }

                foreach (HexCell second in HexGrid.Disk(airport, 4).Where(cell => HexRange.Distance(airport, cell) == 4 && Open(cell)).Order())
                {
                    HexCell? city = HexGrid.Disk(second, CombatValues.AirStrikeRange)
                        .Where(cell => cell != second && cell != airport && Open(cell) && HexRange.IsWithin(second, cell, CombatValues.AirStrikeRange) && !HexRange.IsWithin(airport, cell, CombatValues.AirStrikeRange))
                        .Order().Select(cell => (HexCell?)cell).FirstOrDefault();
                    if (city is { } found)
                    {
                        return new Field(map, start, start.Seats[1].Id, airport, mid, two.Value, [.. ring2], second, found);
                    }
                }
            }

            throw new InvalidOperationException("The map has no airport with the geometry the cases need.");
        }

        /// <summary>Turns a hex into mostly water.</summary>
        /// <remarks>
        /// <para>Purpose: Lets a case check that an airport that is flooded can no longer launch.</para>
        /// <para>When to use: Called with the map and the hex to flood.</para>
        /// <para>Expected outcome: A copy of the map whose hex has 99 percent water.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="map">The map.</param>
        /// <param name="cell">The hex to flood.</param>
        public static GameMap WithWater(GameMap map, HexCell cell) =>
            map with { Hexes = map.Hexes.SetItem(cell, map.Hexes[cell] with { LandMass = map.Hexes[cell].LandMass with { WaterPercent = 99 } }) };

        /// <summary>Lists the ids of the units of one type.</summary>
        /// <remarks>
        /// <para>Purpose: The expected rows name every infantry or air unit of the arranged state.</para>
        /// <para>When to use: Called in assertions on a row's units and carriers.</para>
        /// <para>Expected outcome: The ids in the state's unit order.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="state">The match.</param>
        /// <param name="type">The unit type to list.</param>
        public static ImmutableArray<UnitId> UnitIds(MatchState state, UnitType type) => [.. state.Units.Where(unit => unit.Type == type).Select(unit => unit.Id)];

        /// <summary>Builds the state: only the seat's air unit and the given infantry, the airports of the seat, and enemy cities.</summary>
        public MatchState Arrange(HexCell city, ImmutableArray<HexCell> infantry, ImmutableArray<HexCell> extraAirports = default, ImmutableArray<HexCell> extraCities = default, ImmutableArray<HexCell> defenders = default, HexCell? airBirth = null)
        {
            MatchSeat own = Start.Seats.First(seat => seat.Id == Seat);
            MatchSeat enemy = Start.Seats.First(seat => seat.Id != Seat);
            ImmutableArray<HexCell> airports = [Airport, .. extraAirports.IsDefault ? [] : extraAirports];
            ImmutableArray<HexCell> cities = [city, .. extraCities.IsDefault ? [] : extraCities];
            MatchUnit air = LiftArrangement.Placed(own, UnitType.Air, 1, Airport);
            if (airBirth is { } birth)
            {
                air = air with { Origin = air.Origin with { StrategicCell = birth } };
            }

            List<MatchUnit> units = [air, .. infantry.Select((cell, index) => LiftArrangement.Placed(own, UnitType.Infantry, 10 + index, cell)), .. (defenders.IsDefault ? [] : defenders).Select((cell, index) => LiftArrangement.Placed(enemy, UnitType.Infantry, 50 + index, cell))];
            ImmutableSortedDictionary<HexCell, HexInfrastructure> infrastructure = Map.Hexes.ToImmutableSortedDictionary(pair => pair.Key, _ => default(HexInfrastructure));
            infrastructure = infrastructure.SetItems(airports.Select(cell => KeyValuePair.Create(cell, new HexInfrastructure(0, 1, 0))))
                .SetItems(cities.Select(cell => KeyValuePair.Create(cell, new HexInfrastructure(4, 0, 0))));
            ImmutableSortedDictionary<HexCell, Owner> control = ImmutableSortedDictionary<HexCell, Owner>.Empty
                .SetItems(airports.Select(cell => KeyValuePair.Create(cell, Owner.Of(Seat))))
                .SetItems(cities.Select(cell => KeyValuePair.Create(cell, Owner.Of(enemy.Id))));
            return Start with { Units = [.. units], Infrastructure = infrastructure, Control = control, TurnNumber = 4, FortifiedCells = ImmutableSortedDictionary<HexCell, ImmutableSortedSet<HexCell>>.Empty };
        }

        /// <summary>Lists the air operation candidates the seat would see.</summary>
        /// <remarks>
        /// <para>Purpose: Runs the candidate search from the seat's view, as the host does.</para>
        /// <para>When to use: Called by the cases after arranging a state.</para>
        /// <para>Expected outcome: The candidates, limited to the given objective when one is passed.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="state">The arranged match.</param>
        /// <param name="only">A single objective to search for, or null for all.</param>
        public ImmutableArray<OperationCandidate> Search(MatchState state, HexCell? only = null)
        {
            CommanderView view = CommanderView.For(Map, state, Seat);
            return AirOperationCandidates.List(new AirCandidateInput(view, new LiftTerrain(view), [], new HashSet<UnitId>(), only));
        }

        /// <summary>Finds a snowy airport, a home airport three hexes away, and a city in drop range of the first only.</summary>
        public (HexCell Far, HexCell City, HexCell Home, HexCell InfantryHex) SnowGeometry()
        {
            var terrain = new LiftTerrain(NoUnits(CommanderView.For(Map, Start, Seat)));
            bool Open(HexCell cell) => Map.Hexes.TryGetValue(cell, out StrategicHex? hex) && hex.Terrain != TerrainKind.Water && terrain.LandUnitCanOccupy(cell) && hex.Role != HexRole.NeutralBorder;
            foreach (HexCell far in Map.Hexes.Keys.Order().Where(cell => Open(cell) && WeatherRules.StateAt(Map, cell, 1, 1) == WeatherState.Snow))
            {
                foreach (HexCell home in HexGrid.Disk(far, 3).Where(cell => HexRange.Distance(far, cell) == 3 && Open(cell)).Order())
                {
                    Dictionary<HexCell, int> steps = CampaignLand.Steps(Map, [home], 1);
                    HexCell? infantryHex = steps.Where(pair => pair.Value == 1 && Open(pair.Key)).Select(pair => (HexCell?)pair.Key).OrderBy(cell => cell).FirstOrDefault();
                    HexCell? city = HexGrid.Disk(far, CombatValues.AirStrikeRange)
                        .Where(cell => cell != far && cell != home && Open(cell) && HexRange.IsWithin(far, cell, CombatValues.AirStrikeRange) && !HexRange.IsWithin(home, cell, CombatValues.AirStrikeRange))
                        .Order().Select(cell => (HexCell?)cell).FirstOrDefault();
                    if (city is { } found && infantryHex is { } stand)
                    {
                        return (far, found, home, stand);
                    }
                }
            }

            throw new InvalidOperationException("The map has no snowy airport in January with a home airport three hexes away.");
        }
    }
}
