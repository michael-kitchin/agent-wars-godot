using System.Collections.Frozen;
using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Fog;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Core.Views;

namespace AgentWars.Core.Tests.Views;

/// <summary>Checks what each viewer is shown of a battle in progress.</summary>
/// <remarks>
/// <para>Purpose: A party sees the whole battle, a watcher who sees the hex sees it through its own fog, and any other watcher gets only the sides and continents.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleViewsTests
{
    private static readonly SeatKind[][] SeatCounts =
    [
        [SeatKind.Human, SeatKind.Ai, SeatKind.Ai],
        [SeatKind.Human, SeatKind.Ai, SeatKind.Ai, SeatKind.Ai, SeatKind.Ai],
        [SeatKind.Human, SeatKind.Ai, SeatKind.Ai, SeatKind.Ai, SeatKind.Ai, SeatKind.Ai],
    ];

    public static TheoryData<int> Sizes => [3, 5, 6];

    private static MatchState Fought(SeatKind[] kinds, HexCell hex, int beat = 1, bool fog = true, int extraUnits = 0)
    {
        MatchState state = FogFixture.Start(kinds, fog);
        Owner lead = Owner.Of(state.Seats[0].Id);
        Owner opposing = Owner.Of(state.Seats[1].Id);
        ImmutableArray<SubUnit> subs =
        [
            new SubUnit(new SubUnitId(new UnitId(state.Seats[0].Code, UnitType.Infantry, 900), 1), lead, UnitType.Infantry, hex),
            new SubUnit(new SubUnitId(new UnitId(state.Seats[1].Code, UnitType.Infantry, 901), 1), opposing, UnitType.Infantry, hex),
            .. Enumerable.Range(0, extraUnits).Select(index => new SubUnit(new SubUnitId(new UnitId(state.Seats[1].Code, UnitType.Infantry, 910 + index), 1), opposing, UnitType.Infantry, hex)),
        ];
        var battle = new Battle(BattleId.For(hex, 1, 1), hex, 1, new BattleParties(lead, opposing, BattleShape.TwoParty), subs) { Beat = beat };
        return state with { Battle = battle };
    }

    private static HexCell HiddenHex(MatchState state, SeatId watcher)
    {
        HashSet<HexCell> seen = [.. SeatPerspective.For(FogFixture.Map, state, watcher).Visible];
        return state.Seats[0].Home.Hexes.Concat(state.Seats[1].Home.Hexes).First(cell => !seen.Contains(cell));
    }

    /// <summary>A watcher who sees the hex, and whose fog hides nothing of it, is shown the party's battle.</summary>
    [Theory]
    [MemberData(nameof(Sizes))]
    public void AWatcherWhoSeesTheHexGetsThePartysView(int seats)
    {
        SeatKind[] kinds = SeatCounts.First(row => row.Length == seats);
        MatchState basis = FogFixture.Start(kinds);
        SeatId watcher = basis.Seats[2].Id;
        MatchState state = Fought(kinds, basis.Seats[2].Home.Hexes[0]);

        BattleSight? party = BattleViews.For(FogFixture.Map, state, state.Seats[0].Id);
        BattleSight? watching = BattleViews.For(FogFixture.Map, state, watcher);

        Assert.NotNull(party?.View);
        Assert.NotNull(watching?.View);
        Assert.Null(watching.Notice);
        Assert.Equal(party.View.Units, watching.View.Units);
        Assert.Equal(party.View.Cells.Length, watching.View.Cells.Length);
    }

    /// <summary>A watcher who cannot see the hex learns the sides and continents and nothing else.</summary>
    [Theory]
    [MemberData(nameof(Sizes))]
    public void AWatcherWhoCannotSeeTheHexGetsOnlyTheNotice(int seats)
    {
        SeatKind[] kinds = SeatCounts.First(row => row.Length == seats);
        MatchState basis = FogFixture.Start(kinds);
        SeatId watcher = basis.Seats[2].Id;
        HexCell hidden = HiddenHex(basis, watcher);
        MatchState state = Fought(kinds, hidden);

        BattleSight sight = BattleViews.For(FogFixture.Map, state, watcher)!;

        Assert.Null(sight.View);
        BattleNotice notice = Assert.IsType<BattleNotice>(sight.Notice);
        Assert.Equal(state.Battle!.Parties.Lead, notice.Lead);
        Assert.Equal(state.Battle.Parties.Opposing, notice.Opposing);
        Assert.False(notice.Ended);
        Assert.Null(BattleViews.Summary(FogFixture.Map, state, watcher)?.Hex);
        Assert.Equal(hidden, BattleViews.Summary(FogFixture.Map, state, state.Seats[0].Id)?.Hex);
    }

    /// <summary>Changing every other hidden fact of the battle changes nothing that the watcher receives.</summary>
    [Fact]
    public void HiddenFactsDoNotChangeTheNotice()
    {
        SeatKind[] kinds = SeatCounts[0];
        MatchState basis = FogFixture.Start(kinds);
        SeatId watcher = basis.Seats[2].Id;
        HashSet<HexCell> seen = [.. SeatPerspective.For(FogFixture.Map, basis, watcher).Visible];
        HexCell first = HiddenHex(basis, watcher);
        ImmutableArray<string> names = UnseenBattles.ForHex(FogFixture.Map, first);
        HexCell second = FogFixture.Map.Hexes.Keys.Order().First(cell => cell != first && !seen.Contains(cell) && UnseenBattles.ForHex(FogFixture.Map, cell).SequenceEqual(names));

        BattleSight a = BattleViews.For(FogFixture.Map, Fought(kinds, first), watcher)!;
        BattleSight b = BattleViews.For(FogFixture.Map, Fought(kinds, second, beat: 7, extraUnits: 3), watcher)!;

        Assert.Null(a.View);
        Assert.Null(b.View);
        Assert.Equal(a.Notice!.Lead, b.Notice!.Lead);
        Assert.Equal(a.Notice.Opposing, b.Notice.Opposing);
        Assert.Equal(a.Notice.Continents, b.Notice.Continents);
        Assert.Equal(a.Notice.Ended, b.Notice.Ended);
    }

    /// <summary>With fog off every watcher sees the battle.</summary>
    [Fact]
    public void WithFogOffEveryWatcherSeesIt()
    {
        SeatKind[] kinds = SeatCounts[1];
        MatchState basis = FogFixture.Start(kinds, fog: false);
        MatchState state = Fought(kinds, basis.Seats[0].Home.Hexes[0], fog: false);

        foreach (MatchSeat seat in state.Seats)
        {
            Assert.NotNull(BattleViews.For(FogFixture.Map, state, seat.Id)?.View);
        }
    }

    /// <summary>An observer of every side sees the battle, and no battle gives nothing.</summary>
    [Fact]
    public void AnObserverOfEverySideSeesItAndNoBattleGivesNothing()
    {
        SeatKind[] kinds = SeatCounts[0];
        MatchState basis = FogFixture.Start(kinds);
        MatchState state = Fought(kinds, HiddenHex(basis, basis.Seats[2].Id));

        Assert.NotNull(BattleViews.For(FogFixture.Map, state, null)?.View);
        Assert.Null(BattleViews.For(FogFixture.Map, basis, null));
        Assert.Null(BattleViews.Summary(FogFixture.Map, basis, basis.Seats[0].Id));
    }

    /// <summary>A watcher sees a battle through its own fog.</summary>
    /// <remarks>
    /// <para>Purpose: Watching must not show a third side what its seat cannot see: the units and marks on hexes it does not see, and the cargo and mercenary marks of other sides.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The unit, march and shot on the hidden margin go, the hidden cell loses its rubble and fortification, the other side's marks go, and the watcher's own unit keeps them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AWatcherSeesTheBattleThroughItsOwnFog()
    {
        SeatKind[] kinds = SeatCounts[0];
        MatchState basis = FogFixture.Start(kinds);
        SeatId watcher = basis.Seats[2].Id;
        HexCell hex = basis.Seats[2].Home.Hexes[0];
        MatchState state = Fought(kinds, hex);
        Battle battle = state.Battle!;
        BattleView plain = BattleViews.For(FogFixture.Map, state, null)!.View!;
        HexCell margin = plain.Cells.First(cell => !cell.IsCore).Cell;
        HexCell core = plain.Cells.First(cell => cell.IsCore && cell.Cell != hex).Cell;
        Owner opposing = battle.Parties.Opposing;
        SubUnit hidden = new(new SubUnitId(new UnitId(state.Seats[1].Code, UnitType.Infantry, 950), 1), opposing, UnitType.Infantry, margin);
        SubUnit marked = new(new SubUnitId(new UnitId(state.Seats[1].Code, UnitType.Infantry, 951), 1), opposing, UnitType.Infantry, core) { StepsLost = 1, IsMercenary = true, EmbarkedOn = battle.SubUnits[1].Id };
        SubUnit own = new(new SubUnitId(new UnitId(state.Seats[2].Code, UnitType.Infantry, 952), 1), Owner.Of(watcher), UnitType.Infantry, core) { IsMercenary = true };
        // The hex next door belongs to another side, so the watcher knows nothing of its cells.
        HexCell nextDoor = FogFixture.Map.Profile.Resolutions.StrategicParentCell(margin);
        state = state with
        {
            Control = state.Control.SetItem(nextDoor, opposing),
            Battle = battle with { SubUnits = [.. battle.SubUnits, hidden, marked, own], Rubble = [margin, core], FortificationOwners = ImmutableSortedDictionary<HexCell, Owner>.Empty.Add(margin, opposing) },
        };
        BattleView whole = BattleViews.For(FogFixture.Map, state, null)!.View!;
        SeatPerspective sight = SeatPerspective.For(FogFixture.Map, state, watcher);
        SeatPerspective narrow = sight with { Visible = new[] { hex }.ToFrozenSet(), Explored = new[] { hex }.ToFrozenSet() };
        var playback = new AgentWars.Core.Battles.Beats.BeatPlayback
        {
            LeadMoves = [new(battle.SubUnits[0].Id, core, margin, null), new(battle.SubUnits[0].Id, core, core, [core])],
            ShotLines = [new(core, margin, default), new(core, core, default)],
            RangedCasualtyCells = [margin, core],
            RangedRemoved = [marked],
            AirStrikeAttempts = 3,
            OpposingFired = true,
            Damaged = [new(marked.Id, opposing, margin), new(marked.Id, opposing, core)],
            DropMoves = [new(marked.Id, opposing, core, core, false, [hidden.Id])],
        };

        BattleView watched = BattleWatch.View(FogFixture.Map, narrow, whole);
        AgentWars.Core.Battles.Beats.BeatPlayback cut = BattleWatch.Playback(FogFixture.Map, narrow, playback);

        Assert.DoesNotContain(watched.Units, unit => unit.Id == hidden.Id.ToString());
        BattleUnitView other = watched.Units.Single(unit => unit.Id == marked.Id.ToString());
        Assert.True(other.EmbarkedOn is null && !other.IsMercenary);
        Assert.Equal((1, 1), (whole.Units.Single(unit => unit.Id == marked.Id.ToString()).StepsLost, other.StepsLost));
        Assert.True(watched.Units.Single(unit => unit.Id == own.Id.ToString()).IsMercenary);
        BattleCellView far = watched.Cells.Single(cell => cell.Cell == margin);
        Assert.True(!far.Rubble && far.Fortified is null);
        Assert.True(watched.Cells.Single(cell => cell.Cell == core).Rubble);
        Assert.Equal(whole.Cells.Length, watched.Cells.Length);
        Assert.Single(cut.LeadMoves);
        Assert.Single(cut.ShotLines);
        SubUnit removed = Assert.Single(cut.RangedRemoved);
        Assert.True(removed.EmbarkedOn is null && !removed.IsMercenary);
        Assert.True(cut.AirStrikeAttempts == 0 && !cut.OpposingFired);
        Assert.Equal([core], cut.RangedCasualtyCells);
        Assert.Empty(cut.DropMoves.Single().Infantry);
        Assert.Equal([core], cut.Damaged.Select(row => row.Cell));
    }
}
