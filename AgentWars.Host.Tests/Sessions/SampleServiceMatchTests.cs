using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Commanders;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.Service;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Strength;
using AgentWars.Core.Production;
using AgentWars.Core.Terrain;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Writes a winter match file with damaged units, service records and units in snow, for the documentation pictures.</summary>
/// <remarks>
/// <para>Purpose: The pictures of damage, ranks and weather attrition need units that a fresh match never holds: armor that has lost steps, an Old Guard armor unit, a Veteran mercenary air unit, units at risk in snow, and a turn whose report names units damaged, repaired and worn by weather. This test writes one Western Europe match with all of them into the folder that <c>AGENT_WARS_SAMPLE_SERVICE</c> names. Without the variable it is skipped, so no test run writes outside its own temporary folders.</para>
/// <para>When to use: The picture tool runs it by name. Open the file with the client's <c>load=</c> option. The client's doc shots find the placed units by the ordinals of <see cref="Ordinals"/>.</para>
/// <para>Expected outcome: <c>unit-service.sqlite</c>, turn 30 of a match in January with fog of war off, step losses on and every bonus at Default. Seat 1 is a person. Its next turn, played by the scripted commanders with no orders from seat 1, damages, repairs and wears units of seat 1, because the seed is the first that does all three.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SampleServiceMatchTests(MapFixture maps) : IClassFixture<MapFixture>
{
    private const int Turn = 30;
    private const int January = 0;
    private const int SeedsTried = 200;
    private const int ExtraExposed = 6;
    private const int SearchRings = 45;
    private const int MercenaryPay = 500;

    /// <summary>The ordinals of the placed units, which the client's doc shots look for in <c>AgentWars.Godot/DocShots/DamageDocShots.cs</c> and <c>TipDocShots.cs</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Ties each placed unit to its picture without a fixed cell. A unit's name is made from its ordinal, so they are numbers that a side could reach.</para>
    /// <para>When to use: When the sample places a unit.</para>
    /// <para>Expected outcome: Ordinals that no opening unit of the type uses, which the test checks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static class Ordinals
    {
        public const int RowWhole = 21;
        public const int RowOneLost = 22;
        public const int RowTwoLost = 23;
        public const int StackWhole = 24;
        public const int StackOneLost = 25;
        public const int StackTwoLost = 26;
        public const int OldGuard = 12;
        public const int VeteranAir = 7;
        public const int SnowGreen = 31;
        public const int SnowVeteran = 32;
        public const int FightFirst = 33;
        public const int EnemyFirst = 41;
        public const int Repaired = 27;
        public const int ColdFirst = 51;
    }

    /// <summary>Writes the sample file.</summary>
    /// <remarks>
    /// <para>Purpose: See the class.</para>
    /// <para>When to use: By hand with the variable set.</para>
    /// <para>Expected outcome: The file, with a seed whose next turn damages, repairs and wears units of seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task WritesTheSampleFile()
    {
        string? target = Environment.GetEnvironmentVariable("AGENT_WARS_SAMPLE_SERVICE");
        Assert.SkipUnless(!string.IsNullOrEmpty(target), "AGENT_WARS_SAMPLE_SERVICE names no folder.");
        Directory.CreateDirectory(target!);
        MatchState opening = new HostedMatch(maps.Map, SessionTestHarness.SeatsFor("HAAA"), 1, new SeededRandomSources()).State;
        MatchState staged = Staged(opening);
        Assert.Equal(staged.Units.Length, staged.Units.Select(unit => unit.Id).Distinct().Count());
        uint? seed = Enumerable.Range(1, SeedsTried).Select(number => (uint)number).Cast<uint?>().FirstOrDefault(number => DamagesRepairsAndWears(staged with { Seed = number!.Value }));
        Assert.True(seed is not null, "No seed damages, repairs and wears units of seat 1 in one turn.");
        MatchDatabase database = await MatchDatabase.CreateAsync(target!, maps.Map, TestContext.Current.CancellationToken);
        database.Store(staged with { Seed = seed.Value });
        await database.DisposeAsync();
        File.Copy(database.FilePath, Path.Combine(target!, "unit-service.sqlite"), true);
        File.Delete(database.FilePath);
    }

    // Plays the next turn as the client does: the scripted commanders plan from their views, and seat 1 sends no orders.
    private bool DamagesRepairsAndWears(MatchState state)
    {
        var match = new HostedMatch(maps.Map, state, new SeededRandomSources());
        Dictionary<SeatId, OrderSet> orders = [];
        foreach (MatchSeat seat in state.Seats)
        {
            CommanderPlan plan = seat.Kind == SeatKind.Ai ? ScriptedPlay.Plan(match.ViewFor(seat.Id), maps.Map) : CommanderPlan.Empty;
            orders[seat.Id] = match.ApplyAiPlan(seat.Id, plan.Edits, plan.Orders);
        }

        if (!match.Resolve(orders) || match.LastResult is not { } result)
        {
            return false;
        }

        TurnReport own = result.Reports.First(report => report.Seat == state.Seats[0].Id);
        HashSet<UnitId> lost = [.. own.Combat.OwnLosses.Select(loss => loss.Unit)];
        return own.Combat.OwnDamage.Any(row => !lost.Contains(row.Unit)) && own.Repaired.Length > 0 && own.Weathered.Length > 0;
    }

    // Sets the month and the rules, then places every scene on free land around seat 1's first unit.
    private MatchState Staged(MatchState opening)
    {
        MatchSeat mine = opening.Seats[0];
        MatchUnit first = opening.Units.First(unit => unit.Owner == Owner.Of(mine.Id));
        HexCell home = first.Cell;
        HexCell birth = first.Origin.StrategicCell;
        int startMonth = Enumerable.Range(1, 12).First(month => GameCalendar.DateFor(maps.Map.Profile.Id, Turn, month).MonthIndex == January);
        MatchSettings settings = opening.Settings with
        {
            FogOfWar = false,
            StepLosses = true,
            Bonuses = MatchBonuses.Default with { StartMonth = startMonth },
            Battles = BattleSettings.Off,
        };

        // Credits pay the mercenary, so that the turn's report has no desertion.
        MatchState winter = opening with { Settings = settings, TurnNumber = Turn, Seats = opening.Seats.SetItem(0, mine with { Credits = MercenaryPay }) };
        var placing = new Placing(maps.Map, winter, home);
        Assert.True(CityHexNames.NameOf(maps.Map, birth) is not null, "Seat 1's first unit was born in no named city.");
        Assert.DoesNotContain(WeatherState.Snow, WeatherRules.TagsFor(maps.Map, birth));

        PlaceDamage(placing);
        PlaceService(placing);
        PlaceResolvedTurn(placing);
        PlaceWeather(placing);
        return placing.State;
    }

    // Three lone armor units on a row of mild hexes, whole to most damaged from west to east, and a stack of the same three elsewhere.
    private static void PlaceDamage(Placing placing)
    {
        HexCell[] row = placing.Row();
        int[] steps = [0, 1, 2];
        int[] ordinals = [Ordinals.RowWhole, Ordinals.RowOneLost, Ordinals.RowTwoLost];
        for (int index = 0; index < row.Length; index++)
        {
            placing.Add(row[index], 1, new Unit(UnitType.Armor, ordinals[index]) { StepsLost = steps[index] });
        }

        HexCell stack = placing.Lonely(WeatherState.Mild);
        placing.Add(stack, 1, new Unit(UnitType.Armor, Ordinals.StackWhole), new Unit(UnitType.Armor, Ordinals.StackOneLost) { StepsLost = 1 }, new Unit(UnitType.Armor, Ordinals.StackTwoLost) { StepsLost = 2 });
    }

    // An Old Guard armor unit, and a Veteran air unit that was raised as a mercenary and stands at home, both born where seat 1's first unit was.
    private static void PlaceService(Placing placing)
    {
        HexCell[] cities = placing.NamedCities();
        HexCell armor = placing.Lonely(null);
        placing.Add(armor, 1, new Unit(UnitType.Armor, Ordinals.OldGuard));
        placing.Record(Ordinals.OldGuard, UnitType.Armor, new ServiceRecord { Fights = 12, FightsUnderFire = 11, Kills = 5, HitsTaken = 6, Farthest = 7, Honors = [cities[0], cities[1]], LastFoughtTurn = Turn - 2, LastUnderFireTurn = Turn - 2 });
        placing.Add(placing.Home, 1, new Unit(UnitType.Air, Ordinals.VeteranAir) { IsMercenary = true, FormedTurn = 10 });
        placing.Record(Ordinals.VeteranAir, UnitType.Air, new ServiceRecord { Fights = 8, FightsUnderFire = 6, Kills = 3, HitsTaken = 1, Sorties = 9, CityCellsDestroyed = 14, Honors = [cities[2]], Hire = HireOrigin.Raised, LastFoughtTurn = Turn - 3, LastUnderFireTurn = Turn - 3 });
    }

    // A snow hex with a Green and a Veteran armor unit that were born where it does not snow, and the empty snow hex nearest it for the hex tip.
    private static void PlaceWeather(Placing placing)
    {
        HexCell stack = placing.SnowStack();
        placing.Add(stack, 1, new Unit(UnitType.Armor, Ordinals.SnowGreen), new Unit(UnitType.Armor, Ordinals.SnowVeteran));
        placing.Record(Ordinals.SnowVeteran, UnitType.Armor, new ServiceRecord { Fights = 5, FightsUnderFire = 5, LastFoughtTurn = Turn - 4, LastUnderFireTurn = Turn - 4 });
    }

    // A fight, a repair and more units in snow, so that the next turn's report has a line of each.
    private static void PlaceResolvedTurn(Placing placing)
    {
        HexCell fight = placing.Lonely(null);
        placing.Add(fight, 1, new Unit(UnitType.Armor, Ordinals.FightFirst), new Unit(UnitType.Armor, Ordinals.FightFirst + 1));
        placing.Add(fight, 2, new Unit(UnitType.Infantry, Ordinals.EnemyFirst), new Unit(UnitType.Infantry, Ordinals.EnemyFirst + 1));
        placing.Add(placing.Home, 1, new Unit(UnitType.Infantry, Ordinals.Repaired) { StepsLost = 1 });
        placing.Fund(placing.Home, UnitType.Infantry);
        HexCell cold = placing.Lonely(WeatherState.Snow);
        placing.Add(cold, 1, [.. Enumerable.Range(Ordinals.ColdFirst, ExtraExposed).Select(ordinal => new Unit(UnitType.Infantry, ordinal))]);
    }

    /// <summary>A unit to place.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the calls that place units short.</para>
    /// <para>When to use: By the scenes of this test.</para>
    /// <para>Expected outcome: An immutable value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Type">The type.</param>
    /// <param name="Ordinal">The ordinal of its ID, which the client's doc shots look for.</param>
    private sealed record Unit(UnitType Type, int Ordinal)
    {
        /// <summary>The steps the unit has lost.</summary>
        /// <remarks>
        /// <para>Purpose: Makes a damaged unit.</para>
        /// <para>When to use: For the damage scenes.</para>
        /// <para>Expected outcome: 0 for a whole unit.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public int StepsLost { get; init; }

        /// <summary>Whether the unit was hired as a mercenary.</summary>
        /// <remarks>
        /// <para>Purpose: Makes the mercenary air unit.</para>
        /// <para>When to use: For the service scene.</para>
        /// <para>Expected outcome: False for the others.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public bool IsMercenary { get; init; }

        /// <summary>The turn on which the unit was formed.</summary>
        /// <remarks>
        /// <para>Purpose: Sets the time served that the rank row shows.</para>
        /// <para>When to use: For the mercenary air unit.</para>
        /// <para>Expected outcome: 1 for the others.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public int FormedTurn { get; init; } = 1;
    }

    /// <summary>The state that the scenes are placed into, with the hexes they have used.</summary>
    /// <remarks>
    /// <para>Purpose: Finds free land hexes near seat 1's home, keeps the scenes apart, and adds units and records.</para>
    /// <para>When to use: By <see cref="Staged"/>.</para>
    /// <para>Expected outcome: <see cref="State"/> holds every scene once they are placed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The state to place into.</param>
    /// <param name="home">The hex of seat 1's first unit, which every unit is born at.</param>
    private sealed class Placing(GameMap map, MatchState state, HexCell home)
    {
        private readonly HashSet<HexCell> _used = [];

        /// <summary>The state with the scenes placed so far.</summary>
        /// <remarks>
        /// <para>Purpose: What the test writes.</para>
        /// <para>When to use: After the scenes.</para>
        /// <para>Expected outcome: The opening with the added units and records.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public MatchState State { get; private set; } = state;

        /// <summary>The hex of seat 1's first unit.</summary>
        /// <remarks>
        /// <para>Purpose: Where units are born and where the air unit stands.</para>
        /// <para>When to use: By the scenes.</para>
        /// <para>Expected outcome: A named city hex.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public HexCell Home => home;

        // The free land hexes by distance from home: no large city, and no unit and no other scene on the hex or next to it. Snow lies on few hexes that people may hold, so a snow hex may have neighbors.
        private IEnumerable<HexCell> Candidates(WeatherState? weather)
        {
            HashSet<HexCell> crowded = [.. State.Units.Select(unit => unit.Cell), .. _used];
            return Enumerable.Range(2, SearchRings)
                .SelectMany(ring => HexGrid.Disk(home, ring).Except(HexGrid.Disk(home, ring - 1)).Order())
                .Where(cell => IsOpenLand(cell)
                    && (weather is null || WeatherRules.StateAt(map, cell, Turn, State.Settings.Bonuses.StartMonth) == weather)
                    && !HexGrid.Disk(cell, weather == WeatherState.Snow ? 0 : 1).Any(crowded.Contains));
        }

        private bool IsOpenLand(HexCell cell) =>
            map.Hexes.TryGetValue(cell, out StrategicHex? row) && row.Terrain != TerrainKind.Water && row.Role != HexRole.NeutralBorder
            && State.Infrastructure.GetValueOrDefault(cell).UrbanCells < map.Profile.Rules.NavalMinUrbanCells;

        /// <summary>A free hex of the weather, or of any weather.</summary>
        /// <remarks>
        /// <para>Purpose: Gives each scene a hex of its own.</para>
        /// <para>When to use: Before a scene adds units.</para>
        /// <para>Expected outcome: The nearest such hex, now used.</para>
        /// <para>Exceptions: <see cref="InvalidOperationException"/> when there is none in reach.</para>
        /// </remarks>
        /// <param name="weather">The weather in January, or null for any.</param>
        public HexCell Lonely(WeatherState? weather)
        {
            HexCell cell = Candidates(weather).First();
            Reserve(cell);
            return cell;
        }

        /// <summary>Three mild hexes in a line, with the fewest towns and build panels on and around it, and of those the one that runs most nearly west to east, in that order.</summary>
        /// <remarks>
        /// <para>Purpose: The damaged pieces stand side by side with no other piece next to them, and as few towns and build panels as can be.</para>
        /// <para>When to use: Once, by the damage scene.</para>
        /// <para>Expected outcome: Three used hexes, the middle one next to both ends, which are two hexes apart.</para>
        /// <para>Exceptions: <see cref="InvalidOperationException"/> when there is no such row in reach.</para>
        /// </remarks>
        public HexCell[] Row()
        {
            HashSet<HexCell> open = [.. Candidates(WeatherState.Mild)];
            HexCell[]? best = null;
            (int Busy, double Slope) flattest = (int.MaxValue, double.MaxValue);
            foreach (HexCell middle in open.Order())
            {
                HexCell[] ends = [.. HexGrid.Disk(middle, 1).Where(cell => cell != middle && open.Contains(cell))];
                foreach (HexCell west in ends)
                {
                    foreach (HexCell east in ends.Where(cell => !HexGrid.Disk(west, 1).Contains(cell)))
                    {
                        (double north, double across) = Offset(west, east);
                        (int Busy, double Slope) score = (Busy([west, middle, east]), Math.Abs(north) / Math.Max(across, 1e-9));
                        if (across > 0 && score.CompareTo(flattest) < 0)
                        {
                            flattest = score;
                            best = [west, middle, east];
                        }
                    }
                }
            }

            if (best is null)
            {
                throw new InvalidOperationException("No row of three mild hexes is in reach.");
            }

            foreach (HexCell cell in best)
            {
                Reserve(cell);
            }

            return best;
        }

        // How many towns and build panels stand on the row or next to it, so that the quietest row is chosen first.
        private int Busy(HexCell[] row) =>
            row.Count(cell => State.Infrastructure.GetValueOrDefault(cell).UrbanCells > 0)
            + row.SelectMany(cell => HexGrid.Disk(cell, 1)).Distinct().Count(State.Production.ContainsKey);

        // How far north and east one hex lies from another, in degrees of latitude.
        private static (double North, double East) Offset(HexCell from, HexCell to)
        {
            LatLng a = HexGrid.Center(from);
            LatLng b = HexGrid.Center(to);
            return (b.Latitude - a.Latitude, (b.Longitude - a.Longitude) * Math.Cos(a.Latitude * Math.PI / 180.0));
        }

        /// <summary>A snow hex for the stack that has an empty snow hex near it, as the client's doc shot finds it.</summary>
        /// <remarks>
        /// <para>Purpose: The hex tip's picture rests on the nearest empty snow hex that is no large city and no neutral land, so the stack must have one within six hexes.</para>
        /// <para>When to use: Once, by the weather scene, after every other unit stands.</para>
        /// <para>Expected outcome: A used snow hex.</para>
        /// <para>Exceptions: <see cref="InvalidOperationException"/> when no snow hex qualifies.</para>
        /// </remarks>
        public HexCell SnowStack()
        {
            HexCell stack = Candidates(WeatherState.Snow).First(cell => NearestEmptySnow(cell) is not null);
            Reserve(stack);
            return stack;
        }

        // The search of the client's doc shot: rings around the stack, each in cell order, for an empty land hex in snow that is no large city and no neutral land.
        private HexCell? NearestEmptySnow(HexCell stack)
        {
            HashSet<HexCell> taken = [.. State.Units.Select(unit => unit.Cell), stack];
            return Enumerable.Range(1, 6)
                .SelectMany(ring => HexGrid.Disk(stack, ring).Except(HexGrid.Disk(stack, ring - 1)).Order())
                .Cast<HexCell?>()
                .FirstOrDefault(cell => map.Hexes.TryGetValue(cell!.Value, out StrategicHex? row) && row.Terrain != TerrainKind.Water && row.Role != HexRole.NeutralBorder
                    && row.Infrastructure.UrbanCells < map.Profile.Rules.NavalMinUrbanCells && !taken.Contains(cell.Value)
                    && WeatherRules.StateAt(map, cell.Value, Turn, State.Settings.Bonuses.StartMonth) == WeatherState.Snow);
        }

        /// <summary>Named city hexes other than home.</summary>
        /// <remarks>
        /// <para>Purpose: The honors of the service records.</para>
        /// <para>When to use: By the service scene.</para>
        /// <para>Expected outcome: At least three hexes, nearest first.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public HexCell[] NamedCities() =>
            [.. Enumerable.Range(1, SearchRings).SelectMany(ring => HexGrid.Disk(home, ring).Except(HexGrid.Disk(home, ring - 1)).Order()).Where(cell => CityHexNames.NameOf(map, cell) is not null).Take(3)];

        /// <summary>Saves enough points in a hex to repair a step of a type.</summary>
        /// <remarks>
        /// <para>Purpose: A city pays for a repair from its points, and one turn's points of the home city do not cover a step.</para>
        /// <para>When to use: By the scene of the resolved turn.</para>
        /// <para>Expected outcome: The hex has saved the price of the step.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="cell">The hex.</param>
        /// <param name="type">The type of the damaged unit.</param>
        public void Fund(HexCell cell, UnitType type)
        {
            int price = StrengthPrices.RepairPrice(map.Profile.Rules, State.Settings, type);
            HexProduction production = State.Production.GetValueOrDefault(cell) ?? new HexProduction([], 0, null);
            State = State with { Production = State.Production.SetItem(cell, production with { StoredPoints = Math.Max(production.StoredPoints, price) }) };
        }

        /// <summary>Marks a hex as used, so that no other scene stands near it.</summary>
        /// <remarks>
        /// <para>Purpose: Keeps the empty snow hex empty.</para>
        /// <para>When to use: For a hex that holds no unit.</para>
        /// <para>Expected outcome: The hex is used.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="cell">The hex.</param>
        public void Reserve(HexCell cell) => _used.Add(cell);

        /// <summary>Adds units of a seat to a hex, born where the seat's first unit was.</summary>
        /// <remarks>
        /// <para>Purpose: Places a scene's units, numbered after the units that stand.</para>
        /// <para>When to use: By the scenes.</para>
        /// <para>Expected outcome: The units are in <see cref="State"/>.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="hex">The hex.</param>
        /// <param name="seat">The seat number.</param>
        /// <param name="units">The units.</param>
        public void Add(HexCell hex, int seat, params Unit[] units)
        {
            MatchSeat owner = State.Seats[seat - 1];

            // Every unit of a seat is born where the seat's first unit was, so its flag and bonuses are those of a unit the seat built.
            UnitOrigin origin = State.Units.First(standing => standing.Owner == Owner.Of(owner.Id)).Origin;
            foreach (Unit unit in units)
            {
                // The name's number follows the side's units of the type, as a unit that was built would have.
                int order = State.Units.Count(standing => standing.Owner == Owner.Of(owner.Id) && standing.Type == unit.Type) + 1;
                var placed = new MatchUnit(new UnitId(owner.Code, unit.Type, unit.Ordinal), Owner.Of(owner.Id), hex, origin, order)
                {
                    StepsLost = unit.StepsLost,
                    IsMercenary = unit.IsMercenary,
                    FormedTurn = unit.FormedTurn,
                };
                State = State with { Units = State.Units.Add(placed) };
            }
        }

        /// <summary>Gives a unit of seat 1 a service record.</summary>
        /// <remarks>
        /// <para>Purpose: Sets the rank, record and honors that its tip shows.</para>
        /// <para>When to use: After the unit is added.</para>
        /// <para>Expected outcome: The record is in <see cref="State"/>.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="ordinal">The unit's ordinal.</param>
        /// <param name="type">The unit's type.</param>
        /// <param name="record">The record.</param>
        public void Record(int ordinal, UnitType type, ServiceRecord record) =>
            State = State with { ServiceRecords = State.ServiceRecords.SetItem(new UnitId(State.Seats[0].Code, type, ordinal), record) };
    }
}
