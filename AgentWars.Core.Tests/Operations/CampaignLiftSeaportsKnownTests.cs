using System.Collections.Immutable;
using AgentWars.Core.Briefings;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Operations;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Operations;

/// <summary>Tests that a campaign lift plans its landing with the seaports the seat knows.</summary>
/// <remarks>
/// <para>Purpose: The only hex where a lift can land beside the target is a seaport hex inland of the coast. When that seaport was destroyed out of the seat's sight, the seat still believes it stands, and the lift is launched. When the seat has seen the ruin, there is no landing and no lift.</para>
/// <para>When to use: Part of the operation tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CampaignLiftSeaportsKnownTests
{
    private sealed record Scene(LiftArrangement Arranged, HexCell Landing);

    private static Scene Build()
    {
        LiftArrangement arranged = LiftArrangement.Build().WithCampaign();
        var terrain = new LiftTerrain(arranged.View);
        ImmutableArray<HexCell> landings = terrain.LandingHexes(arranged.City);
        HexCell landing = landings.First(cell => cell != arranged.City);
        GameMap map = arranged.Map;
        foreach (HexCell cell in HexGrid.Disk(arranged.City, 1).Where(cell => cell != arranged.City && map.Hexes.ContainsKey(cell)))
        {
            StrategicHex hex = map.Hexes[cell];
            map = map with { Hexes = map.Hexes.SetItem(cell, cell == landing ? hex with { Terrain = TerrainKind.Plains, Infrastructure = new HexInfrastructure(0, 0, 1) } : hex with { Terrain = TerrainKind.Plains }) };
        }

        return new Scene(arranged with { Map = map }, landing);
    }

    private static Operation? Launch(LiftArrangement arranged, bool fog, bool exploredLanding, bool seaportStands, HexCell landing)
    {
        MatchState state = arranged.State with { Settings = arranged.State.Settings with { FogOfWar = fog } };
        state = state with { Infrastructure = state.Infrastructure.SetItem(landing, new HexInfrastructure(0, 0, seaportStands ? 1 : 0)) };
        if (fog)
        {
            ImmutableSortedDictionary<HexCell, HexIntel> explored = arranged.Map.Hexes.Keys.Where(cell => exploredLanding || cell != landing).ToImmutableSortedDictionary(cell => cell, _ => new HexIntel(false, 1));
            state = state.WithSeat(arranged.Seat, seat => seat with { Intel = seat.Intel with { Hexes = explored } });
        }

        return CampaignLiftLaunch.ForSeat(CommanderView.For(arranged.Map, state, arranged.Seat), [], new HashSet<UnitId>());
    }

    /// <summary>A seaport that fell out of sight still counts as a landing for the seat.</summary>
    /// <remarks>
    /// <para>Purpose: Planning must not learn that a seaport it cannot see was destroyed.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The lift is launched when the seaport stands, and when it was destroyed unseen, and lands there. It is not launched when the seat has explored the ruin, or sees it with fog off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADestroyedSeaportOutOfSightStillServesAsALanding()
    {
        Scene scene = Build();
        LiftArrangement arranged = scene.Arranged;
        Assert.Equal([scene.Landing], new LiftTerrain(CommanderView.For(arranged.Map, arranged.State with { Infrastructure = arranged.State.Infrastructure.SetItem(scene.Landing, new HexInfrastructure(0, 0, 1)) }, arranged.Seat)).LandingHexes(arranged.City).Where(cell => cell != arranged.City));

        Assert.NotNull(Launch(arranged, fog: false, exploredLanding: false, seaportStands: true, scene.Landing));
        Assert.NotNull(Launch(arranged, fog: true, exploredLanding: false, seaportStands: true, scene.Landing));
        Assert.NotNull(Launch(arranged, fog: true, exploredLanding: false, seaportStands: false, scene.Landing));
        Assert.Null(Launch(arranged, fog: true, exploredLanding: true, seaportStands: false, scene.Landing));
        Assert.Null(Launch(arranged, fog: false, exploredLanding: false, seaportStands: false, scene.Landing));
    }
}
