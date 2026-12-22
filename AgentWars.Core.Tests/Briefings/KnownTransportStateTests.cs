using System.Collections.Immutable;
using AgentWars.Core.Briefings;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Operations;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Orders;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Briefings;

/// <summary>Tests that planning and briefing read the seaports as the seat knows them.</summary>
/// <remarks>
/// <para>Purpose: A seaport that was destroyed out of the seat's sight must not change what an AI side plans or is told. The seat knows its own hexes and the hexes it has explored.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: An unexplored hex reads as it does on the map, an explored or controlled hex reads as it is, and fog off reads the truth.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class KnownTransportStateTests
{
    private sealed record Scene(GameMap Map, MatchState State, SeatId Seat)
    {
        public CommanderView View => CommanderView.For(Map, State, Seat);
    }

    private static Scene Build(bool fog)
    {
        GameMap map = CargoBoard.Map();
        foreach (HexCell cell in new[] { CargoBoard.LandPort, CargoBoard.WaterPort })
        {
            map = map with { Hexes = map.Hexes.SetItem(cell, map.Hexes[cell] with { Infrastructure = new HexInfrastructure(0, 0, 1) }) };
        }

        MatchState state = CargoBoard.State([(2, UnitType.Naval, 1, CargoBoard.OpenWater)]);
        state = state with
        {
            Settings = state.Settings with { FogOfWar = fog },
            Infrastructure = state.Infrastructure.SetItem(CargoBoard.LandPort, default).SetItem(CargoBoard.WaterPort, default),
        };
        return new Scene(map, state, state.Seats[1].Id);
    }

    /// <summary>A destroyed seaport that the seat has never seen reads as intact, in both checks.</summary>
    /// <remarks>
    /// <para>Purpose: The planning must not learn of the destruction.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Boarding and unloading are legal at the unexplored land seaport, as they are with the seaport intact.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUnexploredDestroyedSeaportReadsAsIntact()
    {
        Scene scene = Build(true);
        Assert.False(scene.View.Perspective.KnowsFortifications(CargoBoard.LandPort));

        var terrain = new LiftTerrain(scene.View);

        Assert.True(terrain.EmbarkLegal(CargoBoard.LandPort));
        Assert.True(terrain.DebarkLegal(CargoBoard.LandPort));
    }

    /// <summary>A destroyed seaport in the seat's sight, or in a hex it controls, is not legal.</summary>
    /// <remarks>
    /// <para>Purpose: The seat knows what it has explored and what it holds.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Neither check is legal for an explored hex or a controlled hex, and a controlled water hex with a destroyed seaport is not legal either way.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnExploredOrControlledDestroyedSeaportIsNotLegal()
    {
        Scene scene = Build(true);
        MatchState explored = scene.State.WithSeat(scene.Seat, seat => seat with { Intel = seat.Intel with { Hexes = seat.Intel.Hexes.SetItem(CargoBoard.LandPort, new HexIntel(true, 1)) } });
        var seen = new LiftTerrain(CommanderView.For(scene.Map, explored, scene.Seat));
        Assert.False(seen.EmbarkLegal(CargoBoard.LandPort));
        Assert.False(seen.DebarkLegal(CargoBoard.LandPort));

        MatchState held = scene.State with { Control = scene.State.Control.SetItem(CargoBoard.LandPort, Owner.Of(scene.Seat)) };
        var own = new LiftTerrain(CommanderView.For(scene.Map, held, scene.Seat));
        Assert.False(own.EmbarkLegal(CargoBoard.LandPort));
        Assert.False(own.DebarkLegal(CargoBoard.LandPort));

        MatchState water = scene.State with { Control = scene.State.Control.SetItem(CargoBoard.WaterPort, Owner.Of(scene.Seat)) };
        var ship = new LiftTerrain(CommanderView.For(scene.Map, water, scene.Seat));
        Assert.False(ship.EmbarkLegal(CargoBoard.WaterPort));
    }

    /// <summary>With fog off the true seaports decide.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing is hidden without fog.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The destroyed seaport is not legal for boarding or unloading.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WithoutFogTheTrueSeaportsDecide()
    {
        var terrain = new LiftTerrain(Build(false).View);

        Assert.False(terrain.EmbarkLegal(CargoBoard.LandPort));
        Assert.False(terrain.DebarkLegal(CargoBoard.LandPort));
    }

    /// <summary>The known state changes only the seaport hexes, and keeps control true.</summary>
    /// <remarks>
    /// <para>Purpose: A water hex needs the seat's own control, which the seat knows.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The control table equals the true one, and the unexplored seaport reads as the map has it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheKnownStateKeepsControlAndReadsTheMapForUnseenSeaports()
    {
        Scene scene = Build(true);

        MatchState known = KnownTransportState.Of(scene.View);

        Assert.Equal(scene.State.Control, known.Control);
        Assert.Equal(1, known.Infrastructure[CargoBoard.LandPort].Seaports);
        Assert.Equal(0, scene.State.Infrastructure[CargoBoard.LandPort].Seaports);
    }

    /// <summary>The boarding list of the sealift briefing holds an unseen destroyed seaport and drops a seen one.</summary>
    /// <remarks>
    /// <para>Purpose: The briefing lists the hexes where the seat may board with the same known state as the planning.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The boardable hexes of the known state contain the land seaport while it is unseen and not once it is explored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheBoardableHexesFollowWhatTheSeatKnows()
    {
        Scene scene = Build(true);
        Owner own = Owner.Of(scene.Seat);
        Assert.True(TransportHexes.CanBoard(scene.Map, KnownTransportState.Of(scene.View), own, CargoBoard.LandPort));

        MatchState explored = scene.State.WithSeat(scene.Seat, seat => seat with { Intel = seat.Intel with { Hexes = seat.Intel.Hexes.SetItem(CargoBoard.LandPort, new HexIntel(true, 1)) } });
        Assert.False(TransportHexes.CanBoard(scene.Map, KnownTransportState.Of(CommanderView.For(scene.Map, explored, scene.Seat)), own, CargoBoard.LandPort));
    }

    /// <summary>Counts the hexes of the exported consultations whose known seaports differ from the true ones.</summary>
    /// <remarks>
    /// <para>Purpose: In the exports no consultation, talk or battle match turn changes by this rule, although 26 hexes of the consultations read other seaports than the true ones, none within reach of a plan. The count keeps the check from being switched off by accident.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The count equals the asserted number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheExportedConsultationsHoldAKnownNumberOfUnseenSeaportDifferences()
    {
        int differing = 0;
        int consultations = 0;
        foreach (string name in ExportedAi.MatchNames)
        {
            ExportedAiMatch match = ExportedAi.Match(name);
            (GameMap map, MatchState start) = AiStates.Start(match);
            string[] names = AiStates.NamesOf(match);
            foreach (ExportedAiStep step in ExportedConsultations.Consultations(match))
            {
                consultations++;
                MatchState state = AiStates.Build(map, start, names, step.Before);
                SeatId seat = state.Seats[Array.IndexOf(names, step.Json.GetProperty("seat").GetString() ?? string.Empty)].Id;
                MatchState known = KnownTransportState.Of(CommanderView.For(map, state, seat));
                differing += known.Infrastructure.Count(pair => pair.Value.Seaports != state.Infrastructure.GetValueOrDefault(pair.Key).Seaports);
            }
        }

        Assert.Equal(140, consultations);
        Assert.Equal(26, differing);
    }
}
