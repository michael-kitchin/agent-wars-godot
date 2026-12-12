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

/// <summary>Tests what each seat remembers.</summary>
/// <remarks>
/// <para>Purpose: Checks hex intel, unit intel and the ways that intel goes stale or is removed.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class IntelRefreshTests
{
    /// <summary>With fog off, every seat holds no intel.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference case where turning fog off clears what seats remember.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Every seat's intel is empty after a refresh.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FogOffClearsAllIntel()
    {
        MatchState on = FogFixture.Start([SeatKind.Human, SeatKind.Ai, SeatKind.Human]);
        Assert.All(on.Seats, seat => Assert.NotEmpty(seat.Intel.Hexes));
        MatchState off = IntelRefresh.Apply(FogFixture.Map, on with { Settings = on.Settings with { FogOfWar = false } }, new Dictionary<Owner, ImmutableSortedSet<HexCell>>());
        Assert.All(off.Seats, seat => Assert.Equal(SeatIntel.Empty, seat.Intel));
    }

    /// <summary>Every seat starts with intel, and all of its home is visible.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case where each seat keeps its own fog.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Each seat holds visible hexes that include its whole home on the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachSeatHasIntelAtTheStartAndSeesItsHome()
    {
        MatchState state = FogFixture.Start([SeatKind.Human, SeatKind.Ai, SeatKind.Human]);
        Assert.All(state.Seats, seat =>
        {
            Assert.NotEmpty(seat.Intel.Hexes);
            Assert.All(seat.Home.Hexes.Where(FogFixture.Map.Hexes.ContainsKey), cell => Assert.Equal(new HexIntel(true, 1), seat.Intel.Hexes[cell]));
        });
    }

    /// <summary>A hex that was only crossed is explored with this turn as its last turn, and is not visible.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the rule of the reference that a crossed hex goes stale at once.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The hex has intel not visible and last seen this turn, and a crossed cell off the map is skipped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACrossedHexIsExploredButNotVisible()
    {
        MatchState start = FogFixture.Start([SeatKind.Human, SeatKind.Ai, SeatKind.Human]);
        HexCell center = FogFixture.Center(start);
        MatchSeat seat = start.Seats[0];
        MatchSeat other = start.Seats[1];
        HexCell far = FogFixture.Ring(center, 3)[0];
        MatchState turn3 = FogFixture.Refresh(start with { TurnNumber = 3, Units = [FogFixture.Unit(seat, UnitType.Infantry, 1, center)] });
        var crossed = ImmutableSortedSet.Create(far);
        HexCell offMap = HexGrid.Disk(center, 6).Order().First(cell => !FogFixture.Map.Hexes.ContainsKey(cell));
        var traversed = new Dictionary<Owner, ImmutableSortedSet<HexCell>> { [Owner.Of(seat.Id)] = crossed.Add(offMap) };
        MatchState after = IntelRefresh.Apply(FogFixture.Map, turn3 with { TurnNumber = 4 }, traversed);
        Assert.Equal(new HexIntel(false, 4), after.Seats[0].Intel.Hexes[far]);
        Assert.False(after.Seats[0].Intel.Hexes.ContainsKey(offMap));
        Assert.False(after.Seats[1].Intel.Hexes.ContainsKey(far) && after.Seats[1].Intel.Hexes[far].LastSeenTurn == 4);
    }

    /// <summary>A hex that is no longer in sight is kept as not visible, with the turn it was last seen.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the stale hex rule.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The hex was visible on turn 2 and is explored, not visible, with turn 2 after the unit leaves.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHexLeavingSightGoesStaleAndKeepsItsLastTurn()
    {
        MatchState start = FogFixture.Start([SeatKind.Human, SeatKind.Ai, SeatKind.Human]);
        HexCell center = FogFixture.Center(start);
        MatchSeat seat = start.Seats[0];
        MatchSeat other = start.Seats[1];
        HexCell far = FogFixture.Ring(center, 3)[0];
        MatchState seen = FogFixture.Refresh(start with { TurnNumber = 2, Units = [FogFixture.Unit(seat, UnitType.Infantry, 1, center)] });
        Assert.Equal(new HexIntel(true, 2), seen.Seats[0].Intel.Hexes[center]);
        MatchState gone = FogFixture.Refresh(seen with { TurnNumber = 3, Units = [] });
        Assert.Equal(new HexIntel(false, 2), gone.Seats[0].Intel.Hexes[center]);
    }

    /// <summary>A unit of another owner is current while seen, stale for two turns after, and then removed.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the intel lifecycle: current, stale until this turn plus 2, removed past it.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Current on turn 2 with stale until 4, stale on turns 3 and 4, and gone on turn 5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AUnitOnAVisibleHexIsCurrentAndThenStaleThenGone()
    {
        MatchState start = FogFixture.Start([SeatKind.Human, SeatKind.Ai, SeatKind.Human]);
        HexCell center = FogFixture.Center(start);
        MatchSeat seat = start.Seats[0];
        MatchSeat other = start.Seats[1];
        HexCell far = FogFixture.Ring(center, 3)[0];
        MatchUnit seen = FogFixture.Unit(other, UnitType.Infantry, 1, center);
        MatchUnit mine = FogFixture.Unit(seat, UnitType.Armor, 1, FogFixture.Ring(center, 2)[0]);
        MatchState turn2 = FogFixture.Refresh(start with { TurnNumber = 2, Units = [mine, seen] });
        Assert.Equal(new UnitIntel(seen.Id, seen.Owner, center, true, 2, 4), turn2.Seats[0].Intel.Units[seen.Id]);
        MatchUnit away = seen with { Cell = FogFixture.Ring(center, 3)[0] };
        MatchState turn3 = FogFixture.Refresh(turn2 with { TurnNumber = 3, Units = [away] });
        UnitIntel stale = turn3.Seats[0].Intel.Units[seen.Id];
        Assert.False(stale.IsCurrent);
        Assert.Equal((center, 2, 4), (stale.Cell, stale.LastSeenTurn, stale.StaleUntilTurn));
        Assert.False(FogFixture.Refresh(turn3 with { TurnNumber = 4, Units = [away] }).Seats[0].Intel.Units[seen.Id].IsCurrent);
        Assert.False(FogFixture.Refresh(turn3 with { TurnNumber = 5, Units = [away] }).Seats[0].Intel.Units.ContainsKey(seen.Id));
    }

    /// <summary>An older sighting is removed when its hex is in sight and the unit is not there.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the second test of the stale rule.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The sighting is gone the turn the seat sees the empty hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASightingIsRemovedWhenItsHexIsVisibleAndTheUnitIsNotThere()
    {
        MatchState start = FogFixture.Start([SeatKind.Human, SeatKind.Ai, SeatKind.Human]);
        HexCell center = FogFixture.Center(start);
        MatchSeat seat = start.Seats[0];
        MatchSeat other = start.Seats[1];
        HexCell far = FogFixture.Ring(center, 3)[0];
        MatchUnit seen = FogFixture.Unit(other, UnitType.Infantry, 1, center);
        MatchState turn2 = FogFixture.Refresh(start with { TurnNumber = 2, Units = [FogFixture.Unit(seat, UnitType.Armor, 1, center), seen with { Cell = HexGrid.Disk(center, 1).First(cell => cell != center && FogFixture.Map.Hexes.ContainsKey(cell)) }] });
        Assert.True(turn2.Seats[0].Intel.Units.ContainsKey(seen.Id));
        MatchState turn3 = FogFixture.Refresh(turn2 with { TurnNumber = 3, Units = [FogFixture.Unit(seat, UnitType.Armor, 1, center), seen with { Cell = far }] });
        Assert.False(turn3.Seats[0].Intel.Units.ContainsKey(seen.Id));
    }

    /// <summary>An older sighting is removed when its hex now holds a unit seen this turn.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the first test of the stale rule.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The old sighting of one unit goes when another unit is seen on its hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASightingIsRemovedWhenAnotherUnitIsSeenOnItsHex()
    {
        MatchState start = FogFixture.Start([SeatKind.Human, SeatKind.Ai, SeatKind.Human]);
        HexCell center = FogFixture.Center(start);
        MatchSeat seat = start.Seats[0];
        MatchSeat other = start.Seats[1];
        HexCell far = FogFixture.Ring(center, 3)[0];
        MatchUnit first = FogFixture.Unit(other, UnitType.Infantry, 1, center);
        MatchUnit second = FogFixture.Unit(other, UnitType.Infantry, 2, far);
        MatchUnit mine = FogFixture.Unit(seat, UnitType.Infantry, 1, center);
        MatchState turn2 = FogFixture.Refresh(start with { TurnNumber = 2, Units = [mine, first] });
        Assert.True(turn2.Seats[0].Intel.Units.ContainsKey(first.Id));
        MatchState turn3 = FogFixture.Refresh(turn2 with { TurnNumber = 3, Units = [mine, first with { Cell = far }, second with { Cell = center }] });
        Assert.Equal(center, turn3.Seats[0].Intel.Units[second.Id].Cell);
        Assert.False(turn3.Seats[0].Intel.Units.ContainsKey(first.Id) && turn3.Seats[0].Intel.Units[first.Id].Cell == center);
    }

    /// <summary>A seat sees units of Neutral on visible hexes and records them with Neutral as the owner.</summary>
    /// <remarks>
    /// <para>Purpose: Neutral is another owner for fog.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The sighting is current and its owner is Neutral.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NeutralUnitsAreSeenLikeAnyOtherOwner()
    {
        MatchState start = FogFixture.Start([SeatKind.Human, SeatKind.Ai, SeatKind.Human]);
        HexCell center = FogFixture.Center(start);
        MatchSeat seat = start.Seats[0];
        MatchSeat other = start.Seats[1];
        HexCell far = FogFixture.Ring(center, 3)[0];
        MatchUnit neutral = FogFixture.NeutralUnit(seat, 9, center);
        MatchState state = FogFixture.Refresh(start with { TurnNumber = 2, Units = [FogFixture.Unit(seat, UnitType.Infantry, 1, center), neutral] });
        Assert.Equal(Owner.Neutral, state.Seats[0].Intel.Units[neutral.Id].Owner);
        Assert.True(state.Seats[0].Intel.Units[neutral.Id].IsCurrent);
    }

    /// <summary>A seat that is out gets no new intel.</summary>
    /// <remarks>
    /// <para>Purpose: Only seats that are still in are refreshed.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The knocked-out seat's intel is the same object after the refresh.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AKnockedOutSeatKeepsItsIntel()
    {
        MatchState start = FogFixture.Start([SeatKind.Human, SeatKind.Ai, SeatKind.Human]);
        HexCell center = FogFixture.Center(start);
        MatchSeat seat = start.Seats[0];
        MatchSeat other = start.Seats[1];
        HexCell far = FogFixture.Ring(center, 3)[0];
        MatchState state = start with { TurnNumber = 2, Seats = [start.Seats[0] with { Knockout = new SeatKnockout(1, null, [SeatOutReason.HomeControl]) }, start.Seats[1], start.Seats[2]] };
        Assert.Same(state.Seats[0].Intel, FogFixture.Refresh(state).Seats[0].Intel);
    }

    /// <summary>With six seats, three of them human, a seat's hex intel depends only on its own units and homes, and its unit intel holds only units on hexes it sees.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that no seat learns from the units of another.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Removing every other seat's units changes no seat's hex intel, and each sighting lies on a hex the seat saw.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SixSeatsEachKeepIntelFromTheirOwnUnitsOnly()
    {
        MatchState state = FogFixture.Start([SeatKind.Human, SeatKind.Ai, SeatKind.Human, SeatKind.Ai, SeatKind.Human, SeatKind.Ai]);
        foreach (MatchSeat seat in state.Seats)
        {
            MatchState alone = FogFixture.Refresh(state with { Units = [.. state.Units.Where(unit => unit.Owner.Seat == seat.Id)] });
            MatchSeat refreshedAlone = alone.Seats.First(candidate => candidate.Id == seat.Id);
            Assert.Equal(seat.Intel.Hexes, refreshedAlone.Intel.Hexes);
            Assert.Empty(refreshedAlone.Intel.Units);
            ImmutableSortedSet<HexCell> visible = SeatSight.VisibleHexes(FogFixture.Map, state, seat.Id);
            Assert.All(seat.Intel.Units.Values, intel => Assert.Contains(intel.Cell, visible));
        }
    }
}
