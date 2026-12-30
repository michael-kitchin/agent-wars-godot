using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Support;
using AgentWars.Presentation.Tests.Surface;
using System.Collections.Immutable;

namespace AgentWars.Presentation.Tests.Panels;

/// <summary>Checks the game menu, the tips of the readouts and the unit counts on the side chips.</summary>
/// <remarks>
/// <para>Purpose: These port the reference game menu and the tips of its top bar.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: The menu has its order and states, and the tips read as the reference reads them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class GameMenuAndReadoutTipsTests
{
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
    public GameMenuAndReadoutTipsTests(MapFixture maps) => _maps = maps;

    /// <summary>Makes a bar for a seat of an opening match.</summary>
    /// <remarks>
    /// <para>Purpose: The chip and readout tests need a bar.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The map, the view and the model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="viewer">The seat that plays, or null to observe.</param>
    private (GameMap Map, MatchView View, TopBarModel Bar) Bar(int? viewer)
    {
        GameMap map = _maps.Map("western_europe");
        MatchState state = OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        MatchView view = OpeningMatch.ViewOf(map, state, viewer ?? 1);
        ImmutableArray<SeatReadiness> seats = [new(new SeatId(1), SeatKind.Human, false, false), new(new SeatId(2), SeatKind.Ai, false, false), new(new SeatId(3), SeatKind.Ai, false, false)];
        return (map, view, TopBarModel.Create(map, view, seats, viewer is { } seat ? new SeatId(seat) : null, null));
    }

    /// <summary>The menu lists its entries in the reference order, with Leave match before Quit.</summary>
    /// <remarks>
    /// <para>Purpose: Playback and Charts carry their keys, and the lines group the rest.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Twelve entries in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheMenuListsTheEntriesInTheReferenceOrder()
    {
        ImmutableArray<GameMenuItem> items = GameMenuModel.Create(new GameMenuState(false));
        Assert.Equal(["New game…", "Save game…", "Load game…", string.Empty, "Playback…", "Charts…", string.Empty, "Offer tactical battles", "How to play", string.Empty, "Leave match", "Quit"], items.Select(item => item.Label));
        Assert.Equal(["P", "C"], items.Where(item => item.Key is not null).Select(item => item.Key!));
        Assert.Equal([GameMenuAction.Playback, GameMenuAction.Charts, GameMenuAction.OfferBattles], items.Where(item => item.IsCheckbox).Select(item => item.Action));
    }

    /// <summary>Without the facts of a match, Save, Load and Playback stay disabled.</summary>
    /// <remarks>
    /// <para>Purpose: A menu that was not given the facts disables the entries that need them, and says so in their tips.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The disabled entries read that they are not available in this version.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WhatTheMenuDoesNotKnowStaysDisabled()
    {
        ImmutableArray<GameMenuItem> items = GameMenuModel.Create(new GameMenuState(false));
        Assert.Equal([GameMenuAction.NewGame, GameMenuAction.HowToPlay, GameMenuAction.LeaveMatch, GameMenuAction.Quit], items.Where(item => item.IsEnabled).Select(item => item.Action));
        Assert.Equal("Save game is not available in this version.", items.First(item => item.Action == GameMenuAction.SaveGame).Tip);
        Assert.Equal("Playback is not available in this version.", items.First(item => item.Action == GameMenuAction.Playback).Tip);
        Assert.Equal("Offer tactical battles is not available in this version.", items.First(item => item.Action == GameMenuAction.OfferBattles).Tip);
    }

    /// <summary>Charts works while a match is loaded, and shows checked while it is open.</summary>
    /// <remarks>
    /// <para>Purpose: The entry follows the state of the charts.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Enabled with its tip, and checked only when open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ChartsWorksWhileTheyMayOpen()
    {
        GameMenuItem closed = GameMenuModel.Create(new GameMenuState(false, true)).First(item => item.Action == GameMenuAction.Charts);
        GameMenuItem open = GameMenuModel.Create(new GameMenuState(false, true, true)).First(item => item.Action == GameMenuAction.Charts);

        Assert.True(closed.IsEnabled);
        Assert.False(closed.IsChecked);
        Assert.Equal(GameMenuModel.ChartsTip, closed.Tip);
        Assert.True(open.IsChecked);
        Assert.False(GameMenuModel.Create(new GameMenuState(false)).First(item => item.Action == GameMenuAction.Charts).IsEnabled);
    }

    /// <summary>New game works while a turn resolves, and is disabled while the new-game screen is open.</summary>
    /// <remarks>
    /// <para>Purpose: Leave match follows the screen, and Quit always works.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Only the open screen disables New game.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NewGameWaitsWhileTheScreenIsOpen()
    {
        GameMenuItem free = GameMenuModel.Create(new GameMenuState(false)).First(item => item.Action == GameMenuAction.NewGame);
        Assert.True(free.IsEnabled);
        Assert.Equal("Open the new-game screen. The current match keeps going underneath; close the screen to return to it, or start a new match to replace it.", free.Tip);
        ImmutableArray<GameMenuItem> open = GameMenuModel.Create(new GameMenuState(true));
        Assert.False(open.First(item => item.Action == GameMenuAction.NewGame).IsEnabled);
        Assert.Equal("The new-game screen is already open.", open.First(item => item.Action == GameMenuAction.NewGame).Tip);
        Assert.False(open.First(item => item.Action == GameMenuAction.LeaveMatch).IsEnabled);
        Assert.True(open.First(item => item.Action == GameMenuAction.Quit).IsEnabled);
    }

    /// <summary>New game waits in a match between computers, where it would end the match for the other players.</summary>
    [Fact]
    public void NewGameWaitsInAMatchBetweenComputers()
    {
        ImmutableArray<GameMenuItem> items = GameMenuModel.Create(new GameMenuState(false) { NetworkMatch = true });

        GameMenuItem newGame = items.First(item => item.Action == GameMenuAction.NewGame);
        Assert.False(newGame.IsEnabled);
        Assert.Equal(GameMenuModel.NewGameNetworkTip, newGame.Tip);
        Assert.True(items.First(item => item.Action == GameMenuAction.LeaveMatch).IsEnabled);
    }

    /// <summary>Each readout carries its tip, and the all-sides production tip differs.</summary>
    /// <remarks>
    /// <para>Purpose: The reference shows a tip on the readouts.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Production, Credits, Forces and the homes have tips.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheReadoutsCarryTheirTips()
    {
        (_, _, TopBarModel bar) = Bar(1);
        Assert.All(bar.Readouts, readout => Assert.NotEmpty(readout.Tip));
        Assert.Equal(ReadoutTips.Production, bar.Readouts[0].Tip);
        Assert.StartsWith("Credits pay for mercenaries. You hold ¤0.", bar.Readouts[1].Tip, StringComparison.Ordinal);
        Assert.StartsWith("Units you have fielded, out of the most this game size allows: infantry ", bar.Readouts[2].Tip, StringComparison.Ordinal);
        (_, _, TopBarModel all) = Bar(null);
        Assert.Equal(ReadoutTips.AllSidesProduction, all.Readouts[0].Tip);
        Assert.StartsWith("Units every side still playing has fielded", all.Readouts[1].Tip, StringComparison.Ordinal);
    }

    /// <summary>A replayed turn of a seat keeps the seat's own readouts when the hired units are named.</summary>
    /// <remarks>
    /// <para>Purpose: The replay over a running match names the hired units, and its bar must still read as the seat's live bar, never as the sum of every side.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The seat's bar is unchanged, and only a null seat gives the readouts of every side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NamedMercenariesKeepTheSeatsOwnReadouts()
    {
        (GameMap map, MatchView view, TopBarModel bar) = Bar(1);
        HashSet<UnitId> none = [];
        Assert.Equal(bar.Readouts, bar.WithMercenaries(map, view, new SeatId(1), none).Readouts);
        TopBarModel all = bar.WithMercenaries(map, view, null, none);
        Assert.Equal(ReadoutTips.AllSidesProduction, all.Readouts[0].Tip);
        Assert.DoesNotContain(all.Readouts, readout => readout.Caption == "Your home");
    }

    /// <summary>The Forces tip lists each type against its cap, and an all-sides view multiplies the caps.</summary>
    /// <remarks>
    /// <para>Purpose: The reference lists infantry, armor, naval, air and missile.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Five types, and the cap in the all-sides tip is the sides count times one side cap.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheForcesTipListsEveryTypeAgainstItsCap()
    {
        (_, _, TopBarModel one) = Bar(1);
        string tip = one.Readouts[2].Tip;
        Assert.Contains("infantry ", tip, StringComparison.Ordinal);
        Assert.Contains(", missile ", tip, StringComparison.Ordinal);
        Assert.EndsWith(".", tip, StringComparison.Ordinal);
        (_, _, TopBarModel all) = Bar(null);
        string[] one12 = [.. one.Readouts[2].Tip.Split(" of ").Skip(1).Select(part => part.Split(',')[0].TrimEnd('.'))];
        string[] all12 = [.. all.Readouts[1].Tip.Split(" of ").Skip(1).Select(part => part.Split(',')[0].TrimEnd('.'))];
        Assert.Equal(one12.Skip(1).Select(cap => int.Parse(cap.Replace(",", string.Empty, StringComparison.Ordinal), System.Globalization.CultureInfo.InvariantCulture) * 3), all12.Skip(1).Select(cap => int.Parse(cap.Replace(",", string.Empty, StringComparison.Ordinal), System.Globalization.CultureInfo.InvariantCulture)));
    }

    /// <summary>A player gets unit counts on the own chip only, and an observer on every AI chip.</summary>
    /// <remarks>
    /// <para>Purpose: The reference shows no counts for another side to a player.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The own chip has counts and the others none, while an observer has counts on the AI chips.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFieldChipHasCountsOnlyForTheOwnSeatOrForObservedAiSeats()
    {
        (_, _, TopBarModel player) = Bar(1);
        Assert.NotNull(player.Chips.First(chip => chip.IsYou).Counts);
        Assert.All(player.Chips.Where(chip => !chip.IsYou), chip => Assert.Null(chip.Counts));
        (_, _, TopBarModel observer) = Bar(null);
        Assert.Equal([2, 3], observer.Chips.Where(chip => chip.Counts is not null).Select(chip => chip.Seat.Number));
    }

    /// <summary>The counts list the types cheapest first and end with a total.</summary>
    /// <remarks>
    /// <para>Purpose: The reference lists them as 10 Infantry and ends with Total.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The text has a line for each type and a total that adds up.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCountsListTheTypesCheapestFirstWithATotal()
    {
        (GameMap map, MatchView view, TopBarModel bar) = Bar(1);
        SideUnitCounts counts = bar.Chips.First(chip => chip.IsYou).Counts!;
        Assert.Equal(view.Own.Units.Length, counts.Total);
        Assert.EndsWith($"Total: {counts.Total}", counts.Text, StringComparison.Ordinal);
        Assert.Equal(counts.Rows.Select(row => row.Count), SideUnitCounts.Of(map, view, new SeatId(1)).Rows.Select(row => row.Count));
        int[] costs = [.. counts.Rows.Select(row => AgentWars.Core.Production.BuildRules.UnitCost(map.Profile.Rules, PlainSettings.Off, row.Type))];
        Assert.Equal(costs.Order(), costs);
        Assert.All(counts.Tip.Lines.Take(counts.Rows.Length), (line, index) => Assert.Equal(AgentWars.Presentation.Tooltips.TipIcons.ForType(counts.Rows[index].Type), line[0].Icon));
    }

    /// <summary>Equal counts compare equal, so the bar is not redrawn for nothing.</summary>
    /// <remarks>
    /// <para>Purpose: The look test compares the chips.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Two counts with the same rows are equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EqualCountsMakeEqualChips()
    {
        (_, _, TopBarModel first) = Bar(1);
        (_, _, TopBarModel second) = Bar(1);
        Assert.True(first.HasSameLook(second));
    }

    /// <summary>"Offer tactical battles" works in a played match, and shows its tick and the reference's tip.</summary>
    /// <remarks>
    /// <para>Purpose: Unticking it skips the list of battles.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Disabled by default, and enabled with the state's flag, checked as the setting says.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OfferTacticalBattlesWorksWhenAvailable()
    {
        GameMenuItem off = GameMenuModel.Create(new GameMenuState(false)).First(item => item.Action == GameMenuAction.OfferBattles);
        GameMenuItem ticked = GameMenuModel.Create(new GameMenuState(false) { OfferAvailable = true, OfferOn = true }).First(item => item.Action == GameMenuAction.OfferBattles);
        GameMenuItem unticked = GameMenuModel.Create(new GameMenuState(false) { OfferAvailable = true }).First(item => item.Action == GameMenuAction.OfferBattles);

        Assert.False(off.IsEnabled);
        Assert.True(ticked.IsEnabled);
        Assert.True(ticked.IsChecked);
        Assert.False(unticked.IsChecked);
        Assert.Equal(GameMenuModel.OfferTip, ticked.Tip);
    }
}
