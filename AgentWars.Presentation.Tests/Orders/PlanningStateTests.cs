using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Commanders;
using AgentWars.Core.Edits;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Orders;

/// <summary>Compares the client's order checks with the host's, on the same match.</summary>
/// <remarks>
/// <para>Purpose: The client runs the core's rules on a state rebuilt from a view. For a seat those checks may read only what it knows, so they must answer as the true state does, in the same words.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: No difference for any own unit and any hex up to five hexes away.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class PlanningStateTests
{
    /// <summary>The farthest hex from a unit that is compared.</summary>
    private const int Reach = 5;

    /// <summary>The loaded maps.</summary>
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <remarks>
    /// <para>Purpose: Loading a map is slow, so the tests share it.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: A test object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The shared maps.</param>
    public PlanningStateTests(MapFixture maps) => _maps = maps;

    /// <summary>The opening of Western Europe agrees for every seat.</summary>
    /// <remarks>
    /// <para>Purpose: The first turn is where a player gives most orders.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheOpeningOfWesternEuropeAgrees()
    {
        GameMap map = _maps.Map("western_europe");
        MatchState state = OpeningMatch.Start(map, true, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        HashSet<string> answers = [];
        Assert.Empty(DifferencesOf(map, state, new SeatId(1), answers));
        Assert.Empty(DifferencesOf(map, state, new SeatId(2), answers));
        Assert.Contains("ok", answers);
        Assert.True(answers.Count > 5, "The comparison saw too few kinds of answer.");
    }

    /// <summary>The opening of the global map agrees.</summary>
    /// <remarks>
    /// <para>Purpose: The global map has a different resolution and wraps at 180 degrees.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheOpeningOfTheGlobalMapAgrees()
    {
        GameMap map = _maps.Map("global");
        MatchState state = OpeningMatch.Start(map, true, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        Assert.Empty(DifferencesOf(map, state, new SeatId(1)));
    }

    /// <summary>Loaded carriers and the units aboard them agree.</summary>
    /// <remarks>
    /// <para>Purpose: A human's unit aboard may not move by itself, and an air drop needs infantry aboard, so the checks must know who is aboard and that the seat is human.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No difference. Moves of the units aboard are refused as embarked, and the loaded air unit may drop.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LoadedCarriersAgree()
    {
        GameMap map = _maps.Map("western_europe");
        MatchState opening = OpeningMatch.Start(map, true, SeatKind.Human, SeatKind.Ai);
        MatchUnit home = opening.Units.First(unit => unit.Owner == Owner.Of(new SeatId(1)));
        HexCell harbor = map.Hexes.Values.Where(hex => hex.Terrain == TerrainKind.Coastal).Select(hex => hex.Cell).Order().First();
        HexCell airport = opening.Control.Where(pair => pair.Value == home.Owner && opening.Infrastructure.GetValueOrDefault(pair.Key).Airports > 0).Select(pair => pair.Key).First();
        MatchUnit Placed(UnitType type, int number, HexCell cell, UnitId? carrier = null) =>
            new(new UnitId(home.Id.Side, type, number), home.Owner, cell, home.Origin, number) { Carrier = carrier };
        MatchUnit ship = Placed(UnitType.Naval, 90, harbor);
        MatchUnit plane = Placed(UnitType.Air, 90, airport);
        MatchState state = opening with { Units = [ship, plane, Placed(UnitType.Armor, 90, harbor, ship.Id), Placed(UnitType.Infantry, 90, harbor, ship.Id), Placed(UnitType.Infantry, 91, airport, plane.Id)] };
        HashSet<string> answers = [];

        Assert.Empty(DifferencesOf(map, state, new SeatId(1), answers));

        Assert.Contains(MoveRules.Embarked, answers);
        Assert.Contains(HexGrid.Disk(airport, Reach), cell => AirRules.Check(map, state, new SeatId(1), new AirDropOrder(plane.Id, cell)) is null);
    }

    /// <summary>A later state, after the armies have met, agrees.</summary>
    /// <remarks>
    /// <para>Purpose: Standing orders, damage, fortifications, unseen enemies and fog all differ from the opening.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No difference for every seat that is still in the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALaterStateAgrees()
    {
        GameMap map = _maps.Map("western_europe");
        var random = new SeededRandomSources();
        MatchState state = OpeningMatch.Start(map, true, SeatKind.Ai, SeatKind.Ai, SeatKind.Ai);
        for (int turn = 0; turn < 10 && state.Result is null; turn++)
        {
            state = PlayTurn(map, state, random);
        }

        foreach (MatchSeat seat in state.Seats.Where(candidate => candidate.IsActive))
        {
            Assert.Empty(DifferencesOf(map, state, seat.Id));
        }
    }

    /// <summary>The state built from a view holds the view's turn, units and orders.</summary>
    /// <remarks>
    /// <para>Purpose: A cheap check of the rebuild itself, beside the comparison of answers.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The same turn, the same own and seen units, and a seed of 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheRebuiltStateHoldsWhatTheViewHolds()
    {
        GameMap map = _maps.Map("western_europe");
        MatchState truth = OpeningMatch.Start(map, true, SeatKind.Human, SeatKind.Ai);
        MatchView view = OpeningMatch.ViewOf(map, truth, 1);
        MatchState rebuilt = PlanningState.From(map, view);
        Assert.Equal(0u, rebuilt.Seed);
        Assert.Equal(truth.TurnNumber, rebuilt.TurnNumber);
        Assert.Equal(view.Own.Units.Length + view.OtherUnits.Length, rebuilt.Units.Length);
        Assert.Equal(truth.Seats.Select(seat => seat.Id), rebuilt.Seats.Select(seat => seat.Id));
    }

    /// <summary>The rebuilt state holds the records of the seat's own units, so the client's rank rules answer as the host's do.</summary>
    [Fact]
    public void TheRebuiltStateHoldsOwnServiceRecords()
    {
        GameMap map = _maps.Map("western_europe");
        MatchState truth = OpeningMatch.Start(map, true, SeatKind.Human, SeatKind.Ai);
        MatchUnit veteran = truth.Units.First(unit => unit.Owner == Owner.Of(new SeatId(1)) && unit.Type == UnitType.Infantry);
        truth = truth with { ServiceRecords = truth.ServiceRecords.SetItem(veteran.Id, new AgentWars.Core.Service.ServiceRecord { FightsUnderFire = 5 }) };

        MatchState rebuilt = PlanningState.From(map, OpeningMatch.ViewOf(map, truth, 1));

        Assert.Equal(5, rebuilt.ServiceRecords[veteran.Id].FightsUnderFire);
    }

    /// <summary>A damaged own unit and a damaged enemy unit that the seat sees keep their steps lost in the view and the rebuilt state.</summary>
    [Fact]
    public void DamageReachesTheViewAndTheRebuiltState()
    {
        GameMap map = _maps.Map("western_europe");
        MatchState truth = OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai);
        MatchUnit own = truth.Units.First(unit => unit.Owner == Owner.Of(new SeatId(1)));
        MatchUnit enemy = truth.Units.First(unit => unit.Owner == Owner.Of(new SeatId(2)));
        truth = truth with
        {
            Settings = truth.Settings with { StepLosses = true },
            Units = truth.Units.Replace(own, own with { StepsLost = 1 }).Replace(enemy, enemy with { StepsLost = 1 }),
        };

        MatchView view = OpeningMatch.ViewOf(map, truth, 1);
        MatchState rebuilt = PlanningState.From(map, view);

        Assert.Equal((1, 1), (view.Own.Units.Single(unit => unit.Id == own.Id).StepsLost, view.OtherUnits.Single(unit => unit.Id == enemy.Id).StepsLost));
        Assert.Equal((1, 1), (rebuilt.Units.Single(unit => unit.Id == own.Id).StepsLost, rebuilt.Units.Single(unit => unit.Id == enemy.Id).StepsLost));
    }

    /// <summary>Plays one turn of scripted commanders.</summary>
    /// <remarks>
    /// <para>Purpose: Moves a match on, so the comparison runs on later states.</para>
    /// <para>When to use: By the later-state test.</para>
    /// <para>Expected outcome: The state after the turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The state before.</param>
    /// <param name="random">The random sources.</param>
    private static MatchState PlayTurn(GameMap map, MatchState state, SeededRandomSources random)
    {
        Dictionary<SeatId, OrderSet> orders = [];
        foreach (MatchSeat seat in state.Seats.Where(candidate => candidate.IsActive))
        {
            CommanderPlan plan = ScriptedPlay.Plan(MatchViewProjection.For(map, state, seat.Id), map);
            state = plan.Edits.Aggregate(state, (edited, edit) => SeatEdits.Apply(map, edited, seat.Id, edit).State);
            orders[seat.Id] = plan.Orders;
        }

        return StrategicTurn.Resolve(state, map, orders, random).State;
    }

    /// <summary>Lists every answer that differs between the true state and the rebuilt one.</summary>
    /// <remarks>
    /// <para>Purpose: Runs a march (with its route), a ranged attack, a launch, every kind of strike, a drop and a ferry from each own unit to each hex in reach, on both states. A single move is compared only for a unit aboard, because the client never sends one and its check otherwise reads damage that the seat may not know.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: An empty list when both states answer alike, else one line for each difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="truth">The true state.</param>
    /// <param name="seat">The seat whose view is rebuilt.</param>
    /// <param name="answers">Collects every distinct answer of the true state, so a test can tell the comparison had both yes and no to compare.</param>
    private static List<string> DifferencesOf(GameMap map, MatchState truth, SeatId seat, HashSet<string>? answers = null)
    {
        MatchState guess = PlanningState.From(map, MatchViewProjection.For(map, truth, seat));
        Owner owner = Owner.Of(seat);
        List<string> differences = [];
        answers ??= [];
        foreach (MatchUnit unit in truth.Units.Where(candidate => candidate.Owner == owner))
        {
            foreach (HexCell cell in HexGrid.Disk(unit.Cell, Reach).Where(map.Hexes.ContainsKey))
            {
                (string Name, Func<MatchState, string> Answer)[] checks =
                [
                    ("march", state => MarchAnswer(map, state, owner, unit, cell)),
                    ("fire", state => FireRules.Check(map, state, seat, new RangedAttack(unit.Id, cell)) ?? "ok"),
                    ("launch", state => FireRules.Check(map, state, seat, new MissileLaunch(unit.Id, cell)) ?? "ok"),
                    ("drop", state => AirRules.Check(map, state, seat, new AirDropOrder(unit.Id, cell)) ?? "ok"),
                    ("ferry", state => AirRules.Check(map, state, seat, new FerryOrder(unit.Id, cell)) ?? "ok"),
                    .. Enum.GetValues<StrikeTarget>().Select<StrikeTarget, (string, Func<MatchState, string>)>(target => ($"strike {target}", state => AirRules.Check(map, state, seat, new AirStrike(unit.Id, cell, target)) ?? "ok")),
                ];
                if (unit.Carrier is not null)
                {
                    checks = [.. checks, ("move", state => MoveRules.Check(map, state, seat, new UnitMove(unit.Id, cell)) ?? "ok")];
                }

                foreach ((string name, Func<MatchState, string> answer) in checks)
                {
                    string expected = answer(truth);
                    answers.Add(expected);
                    string actual = answer(guess);
                    if (!string.Equals(expected, actual, StringComparison.Ordinal))
                    {
                        differences.Add(string.Create(CultureInfo.InvariantCulture, $"{unit.Id} {name} to {cell}: truth '{expected}' but the view gives '{actual}'"));
                    }
                }
            }
        }

        return differences;
    }

    /// <summary>Assigns a march and describes the answer, route included.</summary>
    /// <remarks>
    /// <para>Purpose: Two states agree on a march only when the refusal, or the route, is the same.</para>
    /// <para>When to use: By <see cref="DifferencesOf"/>.</para>
    /// <para>Expected outcome: The refusal text, or the route of hexes where the turns end and the next move.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The state to ask.</param>
    /// <param name="owner">The owner.</param>
    /// <param name="unit">The unit to order.</param>
    /// <param name="target">The destination.</param>
    private static string MarchAnswer(GameMap map, MatchState state, Owner owner, MatchUnit unit, HexCell target)
    {
        StateChange change = StandingOrderAssignment.Assign(map, state, owner, new StandingOrderRequest(unit.Id, StandingOrderType.March) { Target = target });
        if (change.State is null)
        {
            return change.Refusal ?? "refused";
        }

        if (!change.State.StandingOrders.TryGetValue(unit.Id, out StandingOrder? order))
        {
            return "no order";
        }

        return string.Join(' ', order.TurnEnds) + " next " + order.NextMove + " turns " + order.TurnsRemaining.ToString(CultureInfo.InvariantCulture);
    }
}
