using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Views;
using AgentWars.Presentation.Battles.Entry;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Battles;

/// <summary>Tests the model of the Tactical Battles list.</summary>
/// <remarks>
/// <para>Purpose: The reference's words and order: both columns, the dash, Neutral, three sides, two other sides, the player and one other side, and no second part when the list is empty.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class BattleListModelTests(MapFixture maps)
{
    private static readonly HexCell First = HexCell.TryParse("831f9dfffffffff")!.Value;

    private static readonly HexCell Second = HexCell.TryParse("831f8dfffffffff")!.Value;

    private static string Code(HexCell cell) => cell == First ? "AA" : "BB";

    private static OfferSide Seat(string name, string units) => new(name, units, Owner.Of(new SeatId(2)));

    private static OfferSide Own => new("Aurora", string.Empty, Owner.Of(new SeatId(1)));

    private static OfferSide Garrison(string units) => new("Neutral", units, Owner.Neutral);

    /// <summary>A row has the code, both columns and the enemy's name and summary, with a dash for nothing.</summary>
    [Fact]
    public void ARowHasBothColumnsAndADashForNothing()
    {
        BattleListModel model = BattleListModel.Of([new OfferHex(First, "3 Infantry", [Seat("Borea", "2 Armored")]), new OfferHex(Second, null, [Seat("Borea", string.Empty)])], [], Code, Own);

        Assert.Equal("Tactical Battles (2)", model.Title);
        Assert.Equal("Choose one battle to fight. The others resolve on the world map.", model.Intro);
        Assert.Equal(new BattleListRow(First, "(AA)", "3 Infantry", "Borea", "2 Armored", Owner.Of(new SeatId(2))), model.Rows[0]);
        Assert.Equal("—", model.Rows[1].Yours);
        Assert.Equal("—", model.Rows[1].EnemySummary);
        Assert.Null(model.WorldMapHeading);
        Assert.Empty(model.WorldMap);
    }

    /// <summary>A Neutral garrison reads ", defends in place".</summary>
    [Fact]
    public void ANeutralGarrisonDefendsInPlace()
    {
        BattleListModel model = BattleListModel.Of([new OfferHex(First, "1 Infantry", [Garrison("4 Infantry")])], [], Code, Own);

        Assert.Equal("Neutral", model.Rows[0].Enemy);
        Assert.Equal("4 Infantry, defends in place", model.Rows[0].EnemySummary);
    }

    /// <summary>The world-map part names three sides, two other sides, and the player against one other side.</summary>
    [Fact]
    public void TheWorldMapPartNamesThreeSidesTwoOthersAndTheOnePair()
    {
        BattleListModel model = BattleListModel.Of(
            [new OfferHex(First, "1 Infantry", [Seat("Borea", "1 Infantry")])],
            [
                new OfferHex(First, "1 Infantry", [Seat("Borea", "x"), Seat("Cinder", "y")]),
                new OfferHex(Second, null, [Seat("Borea", "x"), Seat("Cinder", "y")]),
                new OfferHex(Second, "1 Infantry", [Seat("Cinder", "y")]),
            ],
            Code,
            Own);

        Assert.Equal("Resolve on the world map this turn", model.WorldMapHeading);
        Assert.Equal("Three sides: you, Borea, Cinder", model.WorldMap[0].Text);
        Assert.Equal("Borea vs Cinder", model.WorldMap[1].Text);
        Assert.Equal("Aurora vs Cinder", model.WorldMap[2].Text);
        Assert.Equal("(AA)", model.WorldMap[0].Code);
        Assert.Equal([new WorldMapSide("Three sides: you, ", "Borea", Owner.Of(new SeatId(2))), new WorldMapSide(", ", "Cinder", Owner.Of(new SeatId(2)))], model.WorldMap[0].Sides);
        Assert.Equal([new WorldMapSide(string.Empty, "Aurora", Owner.Of(new SeatId(1))), new WorldMapSide(" vs ", "Cinder", Owner.Of(new SeatId(2)))], model.WorldMap[2].Sides);
    }

    /// <summary>A side is found by its home's name, shown with its nickname, and the garrison is Neutral.</summary>
    [Fact]
    public void ASideIsFoundByItsHomeNameAndShownWithItsNickname()
    {
        GameMap map = maps.Map("western_europe");
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai), 1);
        SeatSummary ai = view.Seats[1];
        string homeName = map.Homes.First(home => home.Id == ai.HomeId).DisplayName;
        MatchView named = view with { Seats = [view.Seats[0], ai with { Nickname = "Rex" }] };

        Assert.Equal(new OfferSide("Rex", "2 Armored", Owner.Of(ai.Id)), BattleListModel.SideOf(map, named, homeName, "2 Armored"));
        Assert.Equal(new OfferSide("Neutral", "1 Infantry", Owner.Neutral), BattleListModel.SideOf(map, named, "Neutral", "1 Infantry"));
        Assert.Null(BattleListModel.SideOf(map, named, "Nowhere", "x").Owner);
    }

    /// <summary>A row carries the tip of its hex when the caller gives tips, and none otherwise.</summary>
    /// <remarks>
    /// <para>Purpose: The list's second column holds the hex tooltip of each strategic hex.</para>
    /// <para>When to use: Runs with the class.</para>
    /// <para>Expected outcome: The tip of the hex, or null without a tip function.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARowCarriesTheTipOfItsHex()
    {
        OfferHex[] offered = [new OfferHex(First, "3 Infantry", [Seat("Borea", "2 Armored")])];
        BattleListModel with = BattleListModel.Of([.. offered], [], Code, Own, hex => AgentWars.Presentation.Tooltips.TipText.Plain("Tip of " + hex));
        BattleListModel without = BattleListModel.Of([.. offered], [], Code, Own);

        Assert.Equal("Tip of " + First, with.Rows[0].Tip!.Lines[0][0].Text);
        Assert.Null(without.Rows[0].Tip);
    }
}
