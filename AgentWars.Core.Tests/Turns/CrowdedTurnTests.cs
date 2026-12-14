using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Combat;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Turns;

/// <summary>Plays crowded turns that the reference cannot play and checks what must hold in every one of them.</summary>
/// <remarks>
/// <para>Purpose: The reference has one human seat and at most four sides, so no golden data covers several human seats, five or six sides in one hex, or a regional map under fog. These turns have up to six seats, human and AI, crowded around a pentagon or a few cities, with every kind of order and many bad rows.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every turn keeps the state whole, does not depend on the order of rows and tells no seat what it cannot see.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CrowdedTurnTests
{
    /// <summary>The seats of the global scene, with several humans.</summary>
    /// <remarks>
    /// <para>Purpose: Six sides fill every place a match has.</para>
    /// <para>When to use: For the global map.</para>
    /// <para>Expected outcome: Three human and three AI seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatKind[] SixSeats = [SeatKind.Human, SeatKind.Ai, SeatKind.Human, SeatKind.Ai, SeatKind.Human, SeatKind.Ai];

    /// <summary>A crowded turn ends in a whole state and does not depend on the order of the rows.</summary>
    /// <remarks>
    /// <para>Purpose: Units die before their own orders come up, carriers die with cargo aboard and several sides meet in one hex, and the rows arrive in any order.</para>
    /// <para>When to use: After a change to the resolution of a turn.</para>
    /// <para>Expected outcome: Each unit stands on the map once, each passenger is with a living carrier of its own side, reversed rows give the same turn, and neither a report nor a playback tells a seat anything hidden.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map.</param>
    /// <param name="seats">The number of seats.</param>
    [Theory]
    [InlineData("global", 6)]
    [InlineData("northern_america", 5)]
    [InlineData("caribbean", 3)]
    public void ACrowdedTurnKeepsTheStateWholeInAnyRowOrder(string mapId, int seats)
    {
        int losses = 0;
        int boardings = 0;
        int rows = 0;
        int passengers = 0;
        for (int seed = 1; seed <= 2; seed++)
        {
            (GameMap map, MatchState state, Dictionary<SeatId, OrderSet> sent) = Scene(mapId, seats, seed);
            // The host takes the units of an AI plan off their carriers before it checks the rows, so AI passengers go ashore here too.
            Dictionary<SeatId, OrderSet> kept = [];
            foreach ((SeatId seat, OrderSet orders) in sent)
            {
                (state, OrderSet unloaded) = AshoreRules.UnloadForMoves(map, state, seat, orders);
                kept[seat] = OrderRules.KeepLegal(map, state, seat, unloaded).Orders;
            }

            Assert.All(kept, pair => Assert.Null(OrderRules.FindProblem(map, state, pair.Key, pair.Value)));
            TurnResult played = StrategicTurn.Resolve(state, map, kept, new SeededRandomSources());
            TurnResult again = StrategicTurn.Resolve(state, map, kept.Reverse().ToDictionary(pair => pair.Key, pair => Reversed(pair.Value)), new SeededRandomSources());

            Assert.Equal(Text(played.State), Text(again.State));
            Assert.Equal(played.State.Units.Length, played.State.Units.Select(unit => unit.Id).Distinct().Count());
            Assert.All(played.State.Units, unit => Assert.Contains(unit.Cell, map.Hexes.Keys));
            foreach (MatchUnit passenger in played.State.Units.Where(unit => unit.Carrier is not null))
            {
                MatchUnit carrier = Assert.Single(played.State.Units, unit => unit.Id == passenger.Carrier);
                Assert.Equal((carrier.Cell, carrier.Owner), (passenger.Cell, passenger.Owner));
            }

            Assert.All(played.State.Units.Select(unit => unit.Carrier).OfType<UnitId>().Distinct(), carrierId =>
            {
                MatchUnit carrier = played.State.Units.First(unit => unit.Id == carrierId);
                Assert.True(CargoSlots.Fits(carrier.Type, played.State.Units.Where(unit => unit.Carrier == carrierId).Select(unit => unit.Type)), $"{carrierId} carries more than it can");
            });

            boardings += kept.Values.Sum(orders => orders.Boardings.Length);
            losses += played.Reports.Sum(report => report.Combat.OwnLosses.Length);
            AssertReportsHideTheUnseen(map, state, played);
            rows += played.Playbacks.Sum(playback => PlaybackKnowledge.Check(map, state, played, playback));
            passengers += played.FullPlayback?.Moves.Count(move => move.Carrier is not null) ?? 0;
        }

        Assert.True(losses > 20, $"Only {losses} units were lost, so the turns are not crowded.");
        Assert.True(boardings >= 5, $"Only {boardings} boarding orders were kept, so the turns do not test boarding.");
        Assert.True(rows > 20 && passengers > 0, $"Only {rows} playback rows of other owners and {passengers} moves of cargo, so the turns do not test what a playback hides.");
    }

    /// <summary>A refusal does not change with what the seat cannot see.</summary>
    /// <remarks>
    /// <para>Purpose: Takes away every unit out of the seat's sight, restores every feature that was destroyed where the seat has never been, and asks for every order and march again.</para>
    /// <para>When to use: After a change to an order check or to route planning.</para>
    /// <para>Expected outcome: Each check gives the same answer, and each march the same route.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map.</param>
    /// <param name="seats">The number of seats.</param>
    [Theory]
    [InlineData("global", 6)]
    [InlineData("caribbean", 3)]
    public void ARefusalDoesNotDependOnWhatTheSeatCannotSee(string mapId, int seats)
    {
        int refused = 0;
        for (int seed = 11; seed <= 12; seed++)
        {
            (GameMap map, MatchState state, Dictionary<SeatId, OrderSet> sent) = Scene(mapId, seats, seed);
            foreach ((SeatId seat, OrderSet orders) in sent)
            {
                SeatPerspective view = SeatPerspective.For(map, state, seat);
                MatchState known = state with
                {
                    Units = view.Units,
                    Infrastructure = state.Infrastructure.ToImmutableSortedDictionary(pair => pair.Key, pair => view.KnownInfrastructure(map, pair.Key)),
                    FortifiedCells = ImmutableSortedDictionary.CreateRange(state.FortifiedCells.Where(pair => view.KnowsFortifications(pair.Key))),
                };
                Assert.Equal(OrderRules.KeepLegal(map, known, seat, orders).Problems, OrderRules.KeepLegal(map, state, seat, orders).Problems);
                refused += OrderRules.KeepLegal(map, state, seat, orders).Problems.Length;
                HexCell[] bombed = [.. state.Infrastructure.Where(pair => pair.Value.Seaports < map.Hexes[pair.Key].Infrastructure.Seaports && !view.KnowsFortifications(pair.Key)).Select(pair => pair.Key).Take(12)];
                Assert.NotEmpty(bombed);
                if (view.Units.FirstOrDefault(unit => unit.Owner == Owner.Of(seat) && unit.Type == UnitType.Naval) is not { } ship)
                {
                    continue;
                }

                foreach (HexCell port in bombed)
                {
                    var march = new StandingOrderRequest(ship.Id, StandingOrderType.March) { Target = port };
                    StateChange real = StandingOrderAssignment.Assign(map, state, Owner.Of(seat), march);
                    StateChange seen = StandingOrderAssignment.Assign(map, known, Owner.Of(seat), march);
                    Assert.Equal(seen.Refusal, real.Refusal);
                    Assert.Equal(seen.State?.StandingOrders[ship.Id].TurnEnds.ToArray(), real.State?.StandingOrders[ship.Id].TurnEnds.ToArray());
                }
            }
        }

        Assert.True(refused > 50, $"Only {refused} rows were refused.");
    }

    /// <summary>Checks that no report holds an enemy loss in a hex the seat could not see.</summary>
    /// <remarks>
    /// <para>Purpose: A seat may learn of an enemy loss where it saw the hex before or after the turn, where its own units stood or fell, or where its own missile struck.</para>
    /// <para>When to use: For each crowded turn.</para>
    /// <para>Expected outcome: No other row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="before">The state before the turn.</param>
    /// <param name="played">The turn.</param>
    private static void AssertReportsHideTheUnseen(GameMap map, MatchState before, TurnResult played)
    {
        foreach (TurnReport report in played.Reports)
        {
            HashSet<HexCell> known =
            [
                .. SeatPerspective.For(map, before, report.Seat).Visible,
                .. SeatPerspective.For(map, played.State, report.Seat).Visible,
                .. report.Combat.OwnLosses.Select(loss => loss.Cell),
                .. report.Combat.MissileStrikes.Where(strike => strike.Missile is not null).Select(strike => strike.Target),
            ];
            Assert.All(report.Combat.EnemyLosses, loss => Assert.Contains(loss.Cell, known));
            Assert.All(report.Combat.MissileStrikes.Where(strike => strike.Owner != Owner.Of(report.Seat)), strike => Assert.Equal((null, null), (strike.Missile, strike.From)));
            Assert.All(report.Combat.OwnLosses.Where(loss => loss.Cause is not (LossCause.AntiAir or LossCause.CarrierLost or LossCause.AirBaseLost or LossCause.FerryFailed)), loss => Assert.NotNull(loss.By));
        }
    }

    /// <summary>Makes a crowded state and a set of random orders for each seat.</summary>
    /// <remarks>
    /// <para>Purpose: All seats stand within a few hexes of three centers, one of them a pentagon where the map has one, with cargo aboard ships and air units, some damage and some fortifications. The rows name any own unit and any hex near it, so many are bad.</para>
    /// <para>When to use: At the start of a test.</para>
    /// <para>Expected outcome: The same scene for the same seed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map.</param>
    /// <param name="seats">The number of seats.</param>
    /// <param name="seed">The seed of the scene.</param>
    private static (GameMap Map, MatchState State, Dictionary<SeatId, OrderSet> Orders) Scene(string mapId, int seats, int seed)
    {
        (GameMap map, MatchState opening) = MercenaryFixture.StartOn(mapId, true, SixSeats[..seats]);
        var random = new SeededRandomSources().Open(new RandomSequence(RandomPurpose.Combat, (uint)(seed * 1000)));
        int Pick(int count) => (int)(random.NextDouble() * count);
        HexCell[] land = [.. map.Hexes.Values.Where(hex => hex.Infrastructure.Airports > 0 && hex.Infrastructure.UrbanCells > 0).Select(hex => hex.Cell).Order()];
        HexCell[] centers = [land[Pick(land.Length)], land[Pick(land.Length)], map.Hexes.Keys.Where(cell => cell.IsPentagon).Order().ElementAtOrDefault(Pick(6)) is { } pentagon && map.Hexes.ContainsKey(pentagon) ? pentagon : land[Pick(land.Length)]];
        HexCell[] places = [.. centers.SelectMany(center => HexGrid.DiskCells(center, 2)).Where(map.Hexes.ContainsKey).Distinct().Order()];
        ImmutableArray<MatchUnit>.Builder units = ImmutableArray.CreateBuilder<MatchUnit>();
        ImmutableSortedDictionary<HexCell, Owner>.Builder control = opening.Control.ToBuilder();
        foreach (MatchSeat seat in opening.Seats)
        {
            for (int number = 200; number < 224; number++)
            {
                UnitType type = Enum.GetValues<UnitType>()[Pick(5)];
                HexCell[] fitting = [.. places.Where(cell => type switch
                {
                    UnitType.Naval => map.Hexes[cell].Terrain is TerrainKind.Water or TerrainKind.Coastal,
                    UnitType.Air or UnitType.Missile => map.Hexes[cell].Infrastructure.Airports > 0,
                    _ => map.Hexes[cell].Terrain != TerrainKind.Water,
                })];
                if (fitting.Length == 0)
                {
                    continue;
                }

                MatchUnit unit = MercenaryFixture.Unit(opening, Owner.Of(seat.Id), seat.Code, type, fitting[Pick(fitting.Length)], number);
                units.Add(unit);
                control[unit.Cell] = unit.Owner;
                if (type is UnitType.Air or UnitType.Naval && Pick(2) == 0)
                {
                    units.Add(MercenaryFixture.Unit(opening, unit.Owner, seat.Code, UnitType.Infantry, unit.Cell, number + 100) with { Carrier = unit.Id });
                }
            }
        }

        // One loaded ship and one loaded air unit of Neutral, so that its transports are prepared in the crowded turns too.
        foreach (UnitType type in new[] { UnitType.Naval, UnitType.Air })
        {
            HexCell[] fitting = [.. places.Where(cell => type == UnitType.Naval ? map.Hexes[cell].Terrain is TerrainKind.Water or TerrainKind.Coastal : map.Hexes[cell].Infrastructure.Airports > 0)];
            if (fitting.Length > 0)
            {
                MatchUnit carrier = MercenaryFixture.Unit(opening, Owner.Neutral, opening.Seats[0].Code, type, fitting[Pick(fitting.Length)], 300 + (int)type);
                units.Add(carrier);
                units.Add(MercenaryFixture.Unit(opening, Owner.Neutral, opening.Seats[0].Code, UnitType.Infantry, carrier.Cell, 400 + (int)type) with { Carrier = carrier.Id });
            }
        }

        HexCell[] damaged = [.. map.Hexes.Values.Where(hex => hex.Infrastructure.Seaports > 0).Select(hex => hex.Cell).Order().Where((_, index) => index % 3 == seed % 3)];
        MatchState state = opening with
        {
            Units = units.ToImmutable(),
            Control = control.ToImmutable(),
            Settings = opening.Settings with { Bonuses = new MatchBonuses(BonusLevel.High, BonusLevel.Off, BonusLevel.High, BonusLevel.High, (seed % 12) + 1) },
            FortifiedCells = places.Where(cell => map.Hexes[cell].Infrastructure.UrbanCells > 1).ToImmutableSortedDictionary(cell => cell, cell => ImmutableSortedSet.CreateRange(CellFeatures.Of(map, cell).Where(tactical => CellFeatures.Now(map, opening, tactical).IsUrban).Take(2))),
            Infrastructure = opening.Infrastructure.SetItems(damaged.Where(opening.Infrastructure.ContainsKey).Select(cell => KeyValuePair.Create(cell, opening.Infrastructure[cell] with { Seaports = 0 }))),
        };
        state = IntelRefresh.Apply(map, state, new Dictionary<Owner, ImmutableSortedSet<HexCell>>());
        return (map, state, state.Seats.ToDictionary(seat => seat.Id, seat => RandomOrders(map, state, Owner.Of(seat.Id), Pick)));
    }

    /// <summary>Makes one random row of each kind for each unit of an owner.</summary>
    /// <remarks>
    /// <para>Purpose: Most rows are wrong for the unit, as in a commander's bad plan.</para>
    /// <para>When to use: By the scene.</para>
    /// <para>Expected outcome: A set in which no unit has two rows of one kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The state.</param>
    /// <param name="owner">The owner.</param>
    /// <param name="pick">Draws a number below its argument.</param>
    private static OrderSet RandomOrders(GameMap map, MatchState state, Owner owner, Func<int, int> pick)
    {
        MatchUnit[] own = [.. state.Units.Where(unit => unit.Owner == owner)];
        HexCell[] airports = [.. state.Units.Where(unit => unit.Owner == owner && unit.Type == UnitType.Air).Select(unit => unit.Cell).Distinct()];
        HexCell Near(MatchUnit unit)
        {
            ImmutableArray<HexCell> disk = HexGrid.DiskCells(unit.Cell, unit.Type is UnitType.Air or UnitType.Missile ? 3 : 2);
            return disk[pick(disk.Length)];
        }

        HexCell EnemyNear(MatchUnit unit)
        {
            HexCell[] near = [.. state.Units.Where(other => other.Owner != owner && HexRange.IsWithin(unit.Cell, other.Cell, 3)).Select(other => other.Cell).Distinct()];
            return near.Length > 0 && pick(3) > 0 ? near[pick(near.Length)] : Near(unit);
        }

        return new OrderSet
        {
            Moves = [.. own.Where(_ => pick(2) == 0).Select(unit => new UnitMove(unit.Id, Near(unit)))],
            RangedAttacks = [.. own.Where(_ => pick(2) == 0).Select(unit => new RangedAttack(unit.Id, EnemyNear(unit)))],
            AirStrikes = [.. own.Where(_ => pick(2) == 0).Select(unit => new AirStrike(unit.Id, EnemyNear(unit), Enum.GetValues<StrikeTarget>()[pick(4)]))],
            Ferries = [.. own.Where(_ => pick(3) == 0).Select(unit => new FerryOrder(unit.Id, airports.Length > 0 ? airports[pick(airports.Length)] : Near(unit)))],
            AirDrops = [.. own.Where(_ => pick(3) == 0).Select(unit => new AirDropOrder(unit.Id, Near(unit)))],
            MissileLaunches = [.. own.Where(_ => pick(2) == 0).Select(unit => new MissileLaunch(unit.Id, EnemyNear(unit)))],
            Boardings = [.. own.Where(unit => unit.Type is UnitType.Infantry or UnitType.Armor && pick(2) == 0).Select(unit => new BoardingOrder(unit.Id, CarrierFor(own, unit, pick)))],
        };
    }

    /// <summary>Picks the carrier of one boarding row.</summary>
    /// <remarks>
    /// <para>Purpose: Half of the rows name a carrier on the unit's own hex and the rest any carrier of the seat, so legal and illegal rows both occur.</para>
    /// <para>When to use: By <see cref="RandomOrders"/>.</para>
    /// <para>Expected outcome: A carrier's ID, or the unit's own ID when the seat has no carrier, which the check refuses.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="own">The seat's units.</param>
    /// <param name="unit">The unit that boards.</param>
    /// <param name="pick">The draw of a number below the count.</param>
    private static UnitId CarrierFor(MatchUnit[] own, MatchUnit unit, Func<int, int> pick)
    {
        MatchUnit[] carriers = [.. own.Where(other => other.Type is UnitType.Naval or UnitType.Air)];
        MatchUnit[] here = [.. carriers.Where(other => other.Cell == unit.Cell)];
        MatchUnit[] pool = here.Length > 0 && pick(2) == 0 ? here : carriers;
        return pool.Length == 0 ? unit.Id : pool[pick(pool.Length)].Id;
    }

    /// <summary>Turns the rows of a set around.</summary>
    /// <remarks>
    /// <para>Purpose: A client may list its rows in any order.</para>
    /// <para>When to use: For the second run of a turn.</para>
    /// <para>Expected outcome: The same rows in the opposite order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="orders">The set.</param>
    private static OrderSet Reversed(OrderSet orders) => new()
    {
        // The rows of boardings keep their order, because it decides who gets the last free slot.
        Boardings = orders.Boardings,
        Moves = [.. Enumerable.Reverse(orders.Moves)],
        RangedAttacks = [.. Enumerable.Reverse(orders.RangedAttacks)],
        AirStrikes = [.. Enumerable.Reverse(orders.AirStrikes)],
        Ferries = [.. Enumerable.Reverse(orders.Ferries)],
        AirDrops = [.. Enumerable.Reverse(orders.AirDrops)],
        MissileLaunches = [.. Enumerable.Reverse(orders.MissileLaunches)],
    };

    /// <summary>Writes everything that a turn changes as lines.</summary>
    /// <remarks>
    /// <para>Purpose: A state holds arrays and dictionaries, which do not compare by content.</para>
    /// <para>When to use: To compare two runs of a turn.</para>
    /// <para>Expected outcome: One line for each unit, controlled hex, rubble cell, fortified hex, queue and standing order, and for what each seat holds and knows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    private static string[] Text(MatchState state) =>
    [
        .. state.Units.Select(unit => $"{unit.Id} {unit.Owner} {unit.Cell} {unit.Carrier}"),
        .. state.Control.Select(pair => $"{pair.Key} {pair.Value}"),
        .. state.Rubble.Select(pair => $"{pair.Key} {pair.Value}"),
        .. state.Infrastructure.Select(pair => $"{pair.Key} {pair.Value}"),
        .. state.FortifiedCells.Select(pair => $"{pair.Key} {string.Join(",", pair.Value)}"),
        .. state.Production.Select(pair => $"{pair.Key} {JsonSerializer.Serialize(pair.Value)}"),
        .. state.StandingOrders.Values.Select(order => JsonSerializer.Serialize(order)),
        .. state.Seats.Select(seat => $"{seat.Id} {seat.Credits} {seat.IsActive}"),
        .. state.Seats.SelectMany(seat => seat.Intel.Hexes.Select(pair => $"{seat.Id} {pair.Key} {pair.Value}")),
        .. state.Seats.SelectMany(seat => seat.Intel.Units.Select(pair => $"{seat.Id} {pair.Key} {pair.Value}")),
    ];
}
