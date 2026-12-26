using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Losses;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Battles;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Playback;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Playback;

/// <summary>Plays real strikes whose air unit is shot down, and looks at where the loss plays.</summary>
/// <remarks>
/// <para>Purpose: The wreck and the loss mark belong on the hex where the air unit was destroyed, not on the one it took off from.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class AirLossPlaybackTests
{
    /// <summary>The loaded maps.</summary>
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <remarks>
    /// <para>Purpose: Loading a map is slow.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: A test object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The shared maps.</param>
    public AirLossPlaybackTests(MapFixture maps) => _maps = maps;

    /// <summary>Draws the lowest face of every die, so that every shot hits.</summary>
    /// <remarks>
    /// <para>Purpose: The anti-air fire at the target destroys the striker on every run.</para>
    /// <para>When to use: By both tests.</para>
    /// <para>Expected outcome: Zero for every draw.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class EveryShotHits : IRandomSources, IRandomSource
    {
        /// <inheritdoc/>
        public IRandomSource Open(RandomSequence stream) => this;

        /// <inheritdoc/>
        public double NextDouble() => 0.0;
    }

    /// <summary>On the strategic map the striker's wreck and loss mark play on the target.</summary>
    /// <remarks>
    /// <para>Purpose: The striker's side and the defender's see the loss where it happened.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: One wreck of the striker, on the target, and no loss mark on its base.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStrikerShotDownOnTheStrategicMapIsLostOverItsTarget()
    {
        GameMap map = _maps.Map("western_europe");
        MatchState opening = OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai);
        bool IsLand(HexCell cell) => map.Hexes.TryGetValue(cell, out StrategicHex? hex) && hex.Terrain != TerrainKind.Water;
        HexCell airfield = map.Hexes.Keys
            .Where(cell => IsLand(cell) && map.Hexes[cell].Role != HexRole.NeutralBorder && opening.Infrastructure.GetValueOrDefault(cell).Airports > 0)
            .Order().First();
        HexCell target = HexGrid.Disk(airfield, 2).First(cell => IsLand(cell) && !HexGrid.Disk(airfield, 1).Contains(cell));
        MatchUnit Placed(int side, UnitType type, int number, HexCell cell) =>
            new(new UnitId(opening.Seats[side].Code, type, number), Owner.Of(opening.Seats[side].Id), cell, opening.Units[0].Origin, number);
        MatchUnit plane = Placed(0, UnitType.Air, 90, airfield);
        MatchState state = opening with { Units = [plane, Placed(1, UnitType.Infantry, 90, target), Placed(1, UnitType.Armor, 91, target)] };
        var orders = new Dictionary<SeatId, OrderSet>
        {
            [opening.Seats[0].Id] = new OrderSet { AirStrikes = [new AirStrike(plane.Id, target, StrikeTarget.Units)] },
            [opening.Seats[1].Id] = OrderSet.Empty,
        };

        TurnResult result = StrategicTurn.Resolve(state, map, orders, new EveryShotHits());

        foreach (SeatPlayback row in result.Playbacks)
        {
            MapBoard Of(MatchState at) => MapBoard.Create(map, MatchViewProjection.For(map, at, row.Seat), row.Seat);
            AssertLostAt(PlaybackScript.Create(Of(state), Of(result.State), row.Playback), plane.Id, target, airfield);
        }
    }

    /// <summary>On a battle's map the striker's wreck and loss mark play on the target.</summary>
    /// <remarks>
    /// <para>Purpose: The battle's result names the striker's base as its hex.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: One wreck of the striker, on the target, and no loss mark on its base.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStrikerShotDownInABattleIsLostOverItsTarget()
    {
        GameMap map = _maps.Map("western_europe");
        MatchState opening = OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai);
        HexCell hex = opening.Seats[0].Home.Hexes[0];
        Owner lead = Owner.Of(opening.Seats[0].Id);
        Owner foe = Owner.Of(opening.Seats[1].Id);
        IReadOnlyList<HexCell> cells = BattleArea.For(map, hex).Core;
        HexCell home = cells[cells.Count / 2];
        HexCell target = HexGrid.Disk(home, 2).First(cell => cells.Contains(cell) && !HexGrid.Disk(home, 1).Contains(cell));
        SubUnit Sub(int side, UnitType type, int number, HexCell cell) =>
            new(new SubUnitId(new UnitId(opening.Seats[side].Code, type, number), 1), side == 0 ? lead : foe, type, cell);
        SubUnit jet = Sub(0, UnitType.Air, 90, home);
        SubUnit[] units = [jet, Sub(1, UnitType.Armor, 91, target), Sub(1, UnitType.Infantry, 90, target)];
        var context = BattleContext.Of(
            map,
            opening with { Infrastructure = opening.Infrastructure.SetItem(hex, new HexInfrastructure(1, 1, 1)) },
            new Battle(BattleId.For(hex, 1, 1), hex, 1, new BattleParties(lead, foe, BattleShape.WithHuman), [.. units]));
        BeatOrders strike = BeatOrders.None with { Strikes = [new BeatStrike(jet.Id, target, StrikeTarget.Units)] };
        BeatResult result = BattleBeat.Resolve(context, strike, BeatOrders.None, new EveryShotHits());
        BeatPlayback beat = BeatPlayback.Build(context, new BeatAttempt(null, result, strike, BeatOrders.None, [], []));
        BattleUnitBoard Of(IEnumerable<SubUnit> rows) => BattleUnitBoard.Create(
            new BattleView("tb", hex, 1, 1, lead, foe, BattleShape.TwoParty, [.. cells.Select(cell => new BattleCellView(cell, "A1", TerrainKind.Plains, true, [], []))], [.. rows.Select(row => new BattleUnitView(row.Id.ToString(), row.Owner, row.Type, row.Cell))]),
            null,
            new HashSet<SeatId>());
        BattleUnitBoard before = Of(units);

        var script = PlaybackScript.Create(before, Of(result.Battle.SubUnits), BeatScript.ToTurn(beat, 1, before), BeatScript.ExtrasOf(beat));

        AssertLostAt(script, TacticalLossIds.Encode(jet.Id), target, home);
    }

    /// <summary>Checks where a unit's loss plays over a whole playback.</summary>
    /// <remarks>
    /// <para>Purpose: The rule that both tests check.</para>
    /// <para>When to use: For each script.</para>
    /// <para>Expected outcome: The unit wrecks on the target only, a loss mark shows there, and none shows on the base.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="script">The playback.</param>
    /// <param name="unit">The air unit that was shot down.</param>
    /// <param name="target">The hex it flew to.</param>
    /// <param name="home">The hex it took off from.</param>
    private static void AssertLostAt(PlaybackScript script, UnitId unit, HexCell target, HexCell home)
    {
        List<PlaybackMoment> moments = [.. Enumerable.Range(0, (int)(script.TotalMs / 50) + 1).Select(step => script.At(step * 50.0))];
        HexCell[] wrecks = [.. moments.SelectMany(moment => moment.Wrecks).Where(wreck => wreck.Unit.Id == unit).Select(wreck => wreck.Cell).Distinct()];
        HashSet<HexCell> marked = [.. moments.SelectMany(moment => moment.Marks).Where(mark => mark.Kind == PlaybackMarkKind.Loss).Select(mark => mark.Cell)];
        Assert.Equal([target], wrecks);
        Assert.Contains(target, marked);
        Assert.DoesNotContain(home, marked);
    }
}
