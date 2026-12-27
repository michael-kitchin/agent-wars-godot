using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>Tests the colors, symbol and tabs of a piece's look.</summary>
/// <remarks>
/// <para>Purpose: Every state of today's coins keeps its colors on a piece.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PieceLooksTests
{
    /// <summary>The hex that every test pile stands on.</summary>
    private static readonly HexCell Here = HexCell.TryParse("831f9dfffffffff")!.Value;

    /// <summary>The viewer's seat.</summary>
    private static readonly Owner One = Owner.Of(new SeatId(1));

    /// <summary>Another seat.</summary>
    private static readonly Owner Two = Owner.Of(new SeatId(2));

    /// <summary>A board that mirrors every owner but seat 1.</summary>
    private sealed class FakeBoard : IUnitBoard
    {
        /// <summary>Seat 1 views.</summary>
        public SeatId? Viewer => new SeatId(1);

        /// <summary>The viewer plays.</summary>
        public bool IsObserving => false;

        /// <summary>No piles: the tests build their own.</summary>
        public ImmutableArray<UnitPile> Piles => [];

        /// <summary>No last-seen groups.</summary>
        public ImmutableArray<LastSeenGroup> LastSeen => [];

        /// <summary>No pile at any hex.</summary>
        /// <param name="cell">The hex.</param>
        public UnitPile? PileAt(HexCell cell) => null;

        /// <summary>Every owner but seat 1 is mirrored.</summary>
        /// <param name="owner">The owner.</param>
        public bool IsMirrored(Owner owner) => owner != One;
    }

    /// <summary>Makes a unit of an owner on the test hex.</summary>
    /// <param name="owner">The owner.</param>
    /// <param name="number">The unit's ordinal.</param>
    /// <param name="type">The unit's type.</param>
    private static BoardUnit Unit(Owner owner, int number, UnitType type = UnitType.Infantry) =>
        new(new UnitId(new SideCode(SeatKind.Human, 1), type, number), owner, Here, 0);

    /// <summary>Gives the look of a pile of units on the test hex.</summary>
    /// <param name="units">The units.</param>
    private static PieceLook Look(params BoardUnit[] units) => PieceLooks.OfPile(new FakeBoard(), new UnitPile(Here, [.. units]), 1f);

    /// <summary>A seat's piece is its map color with cream trim.</summary>
    [Fact]
    public void ASeatIsItsMapColorWithCreamTrim()
    {
        PieceLook look = Look(Unit(One, 1));
        Assert.Equal(SeatPalettes.Of(One).Map, look.Body);
        Assert.Equal(PieceColors.Cream, look.Trim);
        Assert.False(look.Mirror);
        Assert.Equal(1, look.Count);
        Assert.False(look.Hired);
    }

    /// <summary>Neutral keeps its near-black body and light gray trim.</summary>
    [Fact]
    public void NeutralKeepsItsNearBlackAndLightGray()
    {
        PieceLook look = Look(Unit(Owner.Neutral, 1));
        Assert.Equal(SeatPalettes.Neutral.Map, look.Body);
        Assert.Equal(SeatPalettes.Neutral.Text, look.Trim);
        Assert.True(look.Mirror);
    }

    /// <summary>A pile of several owners is gray and counts every unit.</summary>
    [Fact]
    public void AMixedOwnerPileIsGrayAndCountsEveryUnit()
    {
        PieceLook look = Look(Unit(One, 1), Unit(Two, 2), Unit(Two, 3));
        Assert.Equal(PieceLooks.MixedBody, look.Body);
        Assert.Equal(PieceLooks.MixedTrim, look.Trim);
        Assert.False(look.Mirror);
        Assert.Equal(3, look.Count);
    }

    /// <summary>A pile of several types shows the mixed symbol, which never mirrors.</summary>
    [Fact]
    public void SeveralTypesTakeTheMixedSymbolWhichNeverMirrors()
    {
        PieceLook look = Look(Unit(Two, 1), Unit(Two, 2, UnitType.Armor));
        Assert.Equal(UnitPictureNames.Mixed, look.Symbol);
        Assert.False(look.Mirror);
    }

    /// <summary>A hired unit shows a marker, and units aboard count in the layers.</summary>
    [Fact]
    public void AHiredUnitShowsAMarkerAndUnitsAboardCount()
    {
        BoardUnit carrier = Unit(One, 1, UnitType.Naval);
        PieceLook look = Look(carrier, Unit(One, 2) with { Carrier = carrier.Id, IsMercenary = true });
        Assert.True(look.Hired);
        Assert.Equal(2, look.Count);
    }
}
