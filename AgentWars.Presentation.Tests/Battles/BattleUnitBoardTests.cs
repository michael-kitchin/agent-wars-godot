using AgentWars.Core.Battles;
using AgentWars.Core.Losses;
using AgentWars.Core.Seats;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Battles;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Tests.Support;
using System.Collections.Immutable;

namespace AgentWars.Presentation.Tests.Battles;

/// <summary>Tests the board that a battle view gives.</summary>
/// <remarks>
/// <para>Purpose: Sub-units of one parent must stay apart, ordered as on the world map, with their carriers named.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleUnitBoardTests
{
    private static readonly HashSet<SeatId> NoAi = [];

    /// <summary>Two sub-units of one parent get different IDs and stay in their own cells.</summary>
    [Fact]
    public void TwoSubUnitsOfOneParentStayApart()
    {
        SubUnitId one = BattleSamples.Sub(1, UnitType.Infantry, 2, 1);
        SubUnitId two = BattleSamples.Sub(1, UnitType.Infantry, 2, 2);
        BattleView view = BattleSamples.View(1, BattleSamples.Row(one, BattleSamples.Cells[0]), BattleSamples.Row(two, BattleSamples.Cells[1]));

        BattleUnitBoard board = BattleUnitBoard.Create(view, null, NoAi);

        Assert.Equal(2, board.Piles.Length);
        Assert.NotEqual(board.PileAt(BattleSamples.Cells[0])!.Units[0].Id, board.PileAt(BattleSamples.Cells[1])!.Units[0].Id);
        Assert.Equal(TacticalLossIds.Encode(one), board.PileAt(BattleSamples.Cells[0])!.Units[0].Id);
        Assert.True(board.IsObserving);
    }

    /// <summary>A pile puts the viewer's own units first, then by type and view order, as on the world map.</summary>
    [Fact]
    public void PilesAreOrderedAsOnTheWorldMap()
    {
        AgentWars.Core.Geometry.HexCell cell = BattleSamples.Cells[0];
        BattleView view = BattleSamples.View(
            1,
            BattleSamples.Row(BattleSamples.Sub(2, UnitType.Infantry, 1, 1), cell),
            BattleSamples.Row(BattleSamples.Sub(1, UnitType.Infantry, 1, 1), cell),
            BattleSamples.Row(BattleSamples.Sub(1, UnitType.Armor, 1, 1), cell));

        BattleUnitBoard board = BattleUnitBoard.Create(view, new SeatId(1), NoAi, observing: true);

        UnitType[] order = [.. board.PileAt(cell)!.Units.Select(unit => unit.Type)];
        Assert.Equal([UnitType.Armor, UnitType.Infantry, UnitType.Infantry], order);
        Assert.Equal(1, board.PileAt(cell)!.Units[0].Owner.Seat!.Value.Number);
    }

    /// <summary>A carried sub-unit names its carrier, and a mirrored side follows the AI seats.</summary>
    [Fact]
    public void ACarriedSubUnitNamesItsCarrier()
    {
        SubUnitId ship = BattleSamples.Sub(2, UnitType.Naval, 1, 1);
        SubUnitId rider = BattleSamples.Sub(2, UnitType.Infantry, 3, 1);
        BattleView view = BattleSamples.View(1, BattleSamples.Row(ship, BattleSamples.Cells[0]), BattleSamples.Row(rider, BattleSamples.Cells[0], ship.ToString()));

        BattleUnitBoard board = BattleUnitBoard.Create(view, null, new HashSet<SeatId> { new(2) });

        Assert.Equal(TacticalLossIds.Encode(ship), board.Piles[0].Units.Single(unit => unit.Type == UnitType.Infantry).Carrier);
        Assert.True(board.IsMirrored(BattleSamples.Opposing));
        Assert.False(board.IsMirrored(BattleSamples.Lead));
        Assert.Empty(board.LastSeen);
    }

    /// <summary>An ID that cannot be read throws.</summary>
    [Fact]
    public void ABadIdThrows()
    {
        BattleView view = BattleSamples.View(1, new BattleUnitView("nonsense", BattleSamples.Lead, UnitType.Infantry, BattleSamples.Cells[0]));

        Assert.Throws<FormatException>(() => BattleUnitBoard.Create(view, null, NoAi));
    }

    /// <summary>The stand-in of every sub-unit keeps its parent's type.</summary>
    [Fact]
    public void AStandInKeepsTheTypeOfItsParent()
    {
        foreach (UnitType type in Enum.GetValues<UnitType>())
        {
            SubUnitId id = BattleSamples.Sub(1, type, 4, 3);

            Assert.Equal(type, TacticalLossIds.Encode(id).Type);
        }
    }

    /// <summary>A battle whose first view is at a late beat with another shape and a Neutral side builds a board at once.</summary>
    [Fact]
    public void ALateFirstViewWithANeutralSideBuildsABoard()
    {
        SubUnitId garrison = BattleSamples.Sub(1, UnitType.Infantry, 9, 2);
        BattleView view = BattleSamples.View(9, BattleSamples.Row(garrison, BattleSamples.Cells[2])) with
        {
            Opposing = AgentWars.Core.State.Owner.Neutral,
            Shape = BattleShape.WithHuman,
            QuietBeatStreak = 2,
        };

        BattleUnitBoard board = BattleUnitBoard.Create(view, null, NoAi);

        Assert.Single(board.Piles);
        Assert.True(board.IsMirrored(AgentWars.Core.State.Owner.Neutral));
        Assert.Equal(10, BattleOutcome.After(view, new AgentWars.Core.Battles.Beats.BeatPlayback()).Beat);
    }

    /// <summary>A damaged sub-unit of either side cracks with step losses on, and none does with them off or with no settings.</summary>
    [Fact]
    public void ADamagedSubUnitCracks()
    {
        SubUnitId own = BattleSamples.Sub(1, UnitType.Armor, 1, 1);
        SubUnitId foe = BattleSamples.Sub(2, UnitType.Infantry, 1, 1);
        BattleView view = BattleSamples.View(1, BattleSamples.Row(own, BattleSamples.Cells[0]) with { StepsLost = 1 }, BattleSamples.Row(foe, BattleSamples.Cells[1]) with { StepsLost = 1 });

        BattleUnitBoard on = BattleUnitBoard.Create(view, new SeatId(1), NoAi, settings: PlainSettings.On);
        BattleUnitBoard off = BattleUnitBoard.Create(view, new SeatId(1), NoAi, settings: PlainSettings.Off);
        BattleUnitBoard unset = BattleUnitBoard.Create(view, new SeatId(1), NoAi);

        Assert.Equal((1, CrackLevel.Light), (on.PileAt(BattleSamples.Cells[0])!.Units[0].StepsLost, on.PileAt(BattleSamples.Cells[0])!.Units[0].Crack));
        Assert.Equal(CrackLevel.Heavy, on.PileAt(BattleSamples.Cells[1])!.Units[0].Crack);
        Assert.Equal(CrackLevel.None, off.PileAt(BattleSamples.Cells[0])!.Units[0].Crack);
        Assert.Equal(CrackLevel.None, unset.PileAt(BattleSamples.Cells[1])!.Units[0].Crack);
    }

    /// <summary>A sub-unit flies the flag of the world unit it came from.</summary>
    /// <remarks>
    /// <para>Purpose: A battle's callout and panel draw a flag from the board's code, and without one they show the gray placeholder.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The sub-unit of a unit with a code carries it, and a sub-unit of an unknown unit carries none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SubUnitsCarryTheirParentsFlag()
    {
        SubUnitId known = BattleSamples.Sub(1, UnitType.Infantry, 2, 1);
        SubUnitId unknown = BattleSamples.Sub(1, UnitType.Armor, 3, 1);
        BattleView view = BattleSamples.View(1, BattleSamples.Row(known, BattleSamples.Cells[0]), BattleSamples.Row(unknown, BattleSamples.Cells[1]));
        var births = ImmutableArray.Create(new UnitBirth(known.Parent, BattleSamples.Cells[0], AgentWars.Core.Terrain.TerrainKind.Plains, null, 1) { OriginCode = "FR" });

        BattleUnitBoard board = BattleUnitBoard.Create(view, null, NoAi, origins: BattleUnitOrigins.Of(null, births));

        Assert.Equal("FR", board.PileAt(BattleSamples.Cells[0])!.Units[0].OriginCode);
        Assert.Null(board.PileAt(BattleSamples.Cells[1])!.Units[0].OriginCode);
    }
}
