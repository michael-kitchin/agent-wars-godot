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

/// <summary>Tests what a seat sees now.</summary>
/// <remarks>
/// <para>Purpose: Checks vision ranges and the hexes that the home rules always show.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SeatSightTests
{
    /// <summary>A infantry unit sees 1 hexes around it.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the vision range cases of the reference: the visible hexes are the disk of the range, less what is off the map, plus the hexes that the home rules always show.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Apart from the home hexes, the visible hexes are exactly the disk of 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InfantrySeeOneHex()
    {
        MatchState start = FogFixture.Start([SeatKind.Human, SeatKind.Ai, SeatKind.Human]);
        HexCell center = FogFixture.Center(start);
        MatchSeat seat = start.Seats[0];
        MatchState state = start with { Units = [FogFixture.Unit(seat, UnitType.Infantry, 1, center)] };
        ImmutableSortedSet<HexCell> visible = SeatSight.VisibleHexes(FogFixture.Map, state, seat.Id);
        ImmutableSortedSet<HexCell> home = SeatSight.AlwaysVisible(FogFixture.Map, state, seat.Id);
        Assert.Equal(HexGrid.Disk(center, 1).Where(FogFixture.Map.Hexes.ContainsKey).Order(), visible.Except(home).Order());
        Assert.True(visible.IsSupersetOf(home));
    }

    /// <summary>A armor unit sees 2 hexes around it.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the vision range cases of the reference: the visible hexes are the disk of the range, less what is off the map, plus the hexes that the home rules always show.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Apart from the home hexes, the visible hexes are exactly the disk of 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ArmorSeesTwoHexes()
    {
        MatchState start = FogFixture.Start([SeatKind.Human, SeatKind.Ai, SeatKind.Human]);
        HexCell center = FogFixture.Center(start);
        MatchSeat seat = start.Seats[0];
        MatchState state = start with { Units = [FogFixture.Unit(seat, UnitType.Armor, 1, center)] };
        ImmutableSortedSet<HexCell> visible = SeatSight.VisibleHexes(FogFixture.Map, state, seat.Id);
        ImmutableSortedSet<HexCell> home = SeatSight.AlwaysVisible(FogFixture.Map, state, seat.Id);
        Assert.Equal(HexGrid.Disk(center, 2).Where(FogFixture.Map.Hexes.ContainsKey).Order(), visible.Except(home).Order());
        Assert.True(visible.IsSupersetOf(home));
    }

    /// <summary>A naval unit sees 2 hexes around it.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the vision range cases of the reference: the visible hexes are the disk of the range, less what is off the map, plus the hexes that the home rules always show.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Apart from the home hexes, the visible hexes are exactly the disk of 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ShipsSeeTwoHexes()
    {
        MatchState start = FogFixture.Start([SeatKind.Human, SeatKind.Ai, SeatKind.Human]);
        HexCell center = FogFixture.Center(start);
        MatchSeat seat = start.Seats[0];
        MatchState state = start with { Units = [FogFixture.Unit(seat, UnitType.Naval, 1, center)] };
        ImmutableSortedSet<HexCell> visible = SeatSight.VisibleHexes(FogFixture.Map, state, seat.Id);
        ImmutableSortedSet<HexCell> home = SeatSight.AlwaysVisible(FogFixture.Map, state, seat.Id);
        Assert.Equal(HexGrid.Disk(center, 2).Where(FogFixture.Map.Hexes.ContainsKey).Order(), visible.Except(home).Order());
        Assert.True(visible.IsSupersetOf(home));
    }

    /// <summary>A air unit sees 3 hexes around it.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the vision range cases of the reference: the visible hexes are the disk of the range, less what is off the map, plus the hexes that the home rules always show.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Apart from the home hexes, the visible hexes are exactly the disk of 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AirSeesThreeHexes()
    {
        MatchState start = FogFixture.Start([SeatKind.Human, SeatKind.Ai, SeatKind.Human]);
        HexCell center = FogFixture.Center(start);
        MatchSeat seat = start.Seats[0];
        MatchState state = start with { Units = [FogFixture.Unit(seat, UnitType.Air, 1, center)] };
        ImmutableSortedSet<HexCell> visible = SeatSight.VisibleHexes(FogFixture.Map, state, seat.Id);
        ImmutableSortedSet<HexCell> home = SeatSight.AlwaysVisible(FogFixture.Map, state, seat.Id);
        Assert.Equal(HexGrid.Disk(center, 3).Where(FogFixture.Map.Hexes.ContainsKey).Order(), visible.Except(home).Order());
        Assert.True(visible.IsSupersetOf(home));
    }

    /// <summary>A missile unit sees 0 hexes around it.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the vision range cases of the reference: the visible hexes are the disk of the range, less what is off the map, plus the hexes that the home rules always show.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Apart from the home hexes, the visible hexes are exactly the disk of 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMissileSeesOnlyItsOwnHex()
    {
        MatchState start = FogFixture.Start([SeatKind.Human, SeatKind.Ai, SeatKind.Human]);
        HexCell center = FogFixture.Center(start);
        MatchSeat seat = start.Seats[0];
        MatchState state = start with { Units = [FogFixture.Unit(seat, UnitType.Missile, 1, center)] };
        ImmutableSortedSet<HexCell> visible = SeatSight.VisibleHexes(FogFixture.Map, state, seat.Id);
        ImmutableSortedSet<HexCell> home = SeatSight.AlwaysVisible(FogFixture.Map, state, seat.Id);
        Assert.Equal(HexGrid.Disk(center, 0).Where(FogFixture.Map.Hexes.ContainsKey).Order(), visible.Except(home).Order());
        Assert.True(visible.IsSupersetOf(home));
    }

    /// <summary>A seat is always shown its own home and the hexes that homes share, and not the home of another seat.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the forced home visibility case of the reference.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Own home hexes and shared hexes are shown. Hexes only in another home are not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyTheSeatsOwnHomeAndSharedHexesAreAlwaysShown()
    {
        MatchState state = FogFixture.Start([SeatKind.Human, SeatKind.Ai, SeatKind.Ai]);
        HashSet<HexCell> shared = [.. state.Seats.SelectMany(seat => seat.Home.Hexes.Distinct()).GroupBy(cell => cell).Where(group => group.Count() >= 2).Select(group => group.Key)];
        foreach (MatchSeat seat in state.Seats)
        {
            ImmutableSortedSet<HexCell> shown = SeatSight.AlwaysVisible(FogFixture.Map, state, seat.Id);
            HexCell[] expected = [.. seat.Home.Hexes.Concat(shared).Where(FogFixture.Map.Hexes.ContainsKey).Distinct().Order()];
            Assert.Equal(expected, shown.Order());
            HexCell[] onlyOthers = [.. state.Seats.Where(other => other.Id != seat.Id).SelectMany(other => other.Home.Hexes).Where(cell => !shared.Contains(cell) && !seat.Home.Hexes.Contains(cell))];
            Assert.All(onlyOthers, cell => Assert.DoesNotContain(cell, shown));
        }
    }

    /// <summary>A hex that a knocked-out seat shares with another seat is still shown to that seat.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that homes are read from all seats of the match, not only those still in.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The shown hexes do not change when a seat is knocked out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AKnockedOutSeatsHomeStillCountsForSharedHexes()
    {
        MatchState state = FogFixture.Start([SeatKind.Human, SeatKind.Ai, SeatKind.Ai]);
        MatchState out0 = state with { Seats = [state.Seats[0], state.Seats[1] with { Knockout = new SeatKnockout(1, null, [SeatOutReason.HomeControl]) }, state.Seats[2]] };
        Assert.Equal(SeatSight.AlwaysVisible(FogFixture.Map, state, state.Seats[0].Id), SeatSight.AlwaysVisible(FogFixture.Map, out0, state.Seats[0].Id));
    }
}
