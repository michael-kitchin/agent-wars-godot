using System.Collections.Immutable;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Fog;

/// <summary>Tests what a seat knows.</summary>
/// <remarks>
/// <para>Purpose: Checks the units, visible hexes and explored hexes of a perspective and the two knowledge rules.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SeatPerspectiveTests
{
    /// <summary>With fog on, a seat's units are its own and those on hexes in sight.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the unit filter of the reference's player view.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Own units and the one in sight are listed in state order. The hidden one is not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WithFogOnASeatSeesItsOwnUnitsAndThoseOnVisibleHexes()
    {
        MatchState start = FogFixture.Start([SeatKind.Human, SeatKind.Ai, SeatKind.Human]);
        HexCell center = FogFixture.Center(start);
        MatchSeat seat = start.Seats[0];
        MatchSeat other = start.Seats[1];
        HexCell far = FogFixture.Ring(center, 3)[0];
        MatchUnit near = FogFixture.Unit(other, UnitType.Infantry, 1, HexGrid.Disk(center, 1).First(cell => cell != center && FogFixture.Map.Hexes.ContainsKey(cell)));
        MatchUnit hidden = FogFixture.Unit(other, UnitType.Infantry, 2, far);
        MatchUnit mine = FogFixture.Unit(seat, UnitType.Infantry, 1, center);
        MatchState state = start with { Units = [hidden, near, mine] };
        SeatPerspective view = SeatPerspective.For(FogFixture.Map, state, seat.Id);
        Assert.Equal([near.Id, mine.Id], view.Units.Select(unit => unit.Id));
        Assert.Contains(center, (IReadOnlySet<HexCell>)view.Visible);
        Assert.DoesNotContain(far, (IReadOnlySet<HexCell>)view.Visible);
    }

    /// <summary>With fog off, a seat sees every unit and hex.</summary>
    /// <remarks>
    /// <para>Purpose: The perspective holds everything when fog is off.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: All units and all map hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WithFogOffASeatKnowsEverything()
    {
        MatchState start = FogFixture.Start([SeatKind.Human, SeatKind.Ai, SeatKind.Human]);
        HexCell center = FogFixture.Center(start);
        MatchSeat seat = start.Seats[0];
        MatchSeat other = start.Seats[1];
        HexCell far = FogFixture.Ring(center, 3)[0];
        MatchState state = start with { Settings = start.Settings with { FogOfWar = false }, Units = [FogFixture.Unit(other, UnitType.Infantry, 1, far), FogFixture.Unit(seat, UnitType.Infantry, 1, center)] };
        SeatPerspective view = SeatPerspective.For(FogFixture.Map, state, seat.Id);
        Assert.Equal(2, view.Units.Length);
        Assert.Equal(FogFixture.Map.Hexes.Count, view.Visible.Count);
        Assert.Equal(FogFixture.Map.Hexes.Count, view.Explored.Count);
    }

    /// <summary>What a seat knows of a hex depends on whether it is explored, controlled by the seat, in a home or none of these.</summary>
    /// <remarks>
    /// <para>Purpose: The view and every refusal use these two methods.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The fortifications of a hex are known when explored or controlled. The controller is also known in any seat's home.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHexIsKnownWhenVisibleExploredOwnHomeOrNone()
    {
        MatchState start = FogFixture.Start([SeatKind.Human, SeatKind.Ai, SeatKind.Human]);
        HexCell center = FogFixture.Center(start);
        MatchSeat seat = start.Seats[0];
        MatchSeat other = start.Seats[1];
        HexCell far = FogFixture.Ring(center, 3)[0];
        HexCell otherHome = other.Home.Hexes.Where(cell => FogFixture.Map.Hexes.ContainsKey(cell)).First(cell => !seat.Home.Hexes.Contains(cell) && !start.Seats[2].Home.Hexes.Contains(cell) && !seat.Intel.Hexes.ContainsKey(cell));
        HexCell stranger = FogFixture.Map.Hexes.Keys.First(cell => start.Seats.All(candidate => !candidate.Home.Hexes.Contains(cell)) && !start.Seats[0].Intel.Hexes.ContainsKey(cell));
        MatchState state = start with { Units = [], Control = start.Control.SetItem(stranger, Owner.Of(seat.Id)) };
        MatchState known = state with { Seats = [state.Seats[0] with { Intel = new SeatIntel(state.Seats[0].Intel.Hexes.SetItem(far, new HexIntel(false, 1)), state.Seats[0].Intel.Units) }, state.Seats[1], state.Seats[2]] };
        SeatPerspective view = SeatPerspective.For(FogFixture.Map, known with { Control = known.Control.Remove(stranger) }, seat.Id);
        Assert.True(view.KnowsFortifications(far));
        Assert.True(view.KnowsController(far));
        Assert.False(view.KnowsFortifications(otherHome));
        Assert.True(view.KnowsController(otherHome));
        Assert.False(view.KnowsFortifications(stranger));
        Assert.False(view.KnowsController(stranger));
        SeatPerspective owner = SeatPerspective.For(FogFixture.Map, known, seat.Id);
        Assert.True(owner.KnowsFortifications(stranger));
        Assert.True(owner.KnowsController(stranger));
    }
}
