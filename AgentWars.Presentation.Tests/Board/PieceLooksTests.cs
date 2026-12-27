using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Board;

public class PieceLooksTests
{
    private static readonly HexCell Here = HexCell.TryParse("831f9dfffffffff")!.Value;

    private static readonly Owner One = Owner.Of(new SeatId(1));

    private static readonly Owner Two = Owner.Of(new SeatId(2));

    /// <summary>A board that mirrors every owner but seat 1.</summary>
    private sealed class FakeBoard : IUnitBoard
    {
        public SeatId? Viewer => new SeatId(1);

        public bool IsObserving => false;

        public ImmutableArray<UnitPile> Piles => [];

        public ImmutableArray<LastSeenGroup> LastSeen => [];

        public UnitPile? PileAt(HexCell cell) => null;

        public bool IsMirrored(Owner owner) => owner != One;
    }

    private static BoardUnit Unit(Owner owner, int number, UnitType type = UnitType.Infantry) =>
        new(new UnitId(new SideCode(SeatKind.Human, 1), type, number), owner, Here, 0);

    private static PieceLook Look(params BoardUnit[] units) => PieceLooks.OfPile(new FakeBoard(), new UnitPile(Here, [.. units]), 1f);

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

    [Fact]
    public void NeutralKeepsItsNearBlackAndLightGray()
    {
        PieceLook look = Look(Unit(Owner.Neutral, 1));
        Assert.Equal(SeatPalettes.Neutral.Map, look.Body);
        Assert.Equal(SeatPalettes.Neutral.Text, look.Trim);
        Assert.True(look.Mirror);
    }

    [Fact]
    public void AMixedOwnerPileIsGrayAndCountsEveryUnit()
    {
        PieceLook look = Look(Unit(One, 1), Unit(Two, 2), Unit(Two, 3));
        Assert.Equal(PieceLooks.MixedBody, look.Body);
        Assert.Equal(PieceLooks.MixedTrim, look.Trim);
        Assert.False(look.Mirror);
        Assert.Equal(3, look.Count);
    }

    [Fact]
    public void SeveralTypesTakeTheMixedSymbolWhichNeverMirrors()
    {
        PieceLook look = Look(Unit(Two, 1), Unit(Two, 2, UnitType.Armor));
        Assert.Equal(UnitPictureNames.Mixed, look.Symbol);
        Assert.False(look.Mirror);
    }

    [Fact]
    public void AHiredUnitShowsAMarkerAndUnitsAboardCount()
    {
        BoardUnit carrier = Unit(One, 1, UnitType.Naval);
        PieceLook look = Look(carrier, Unit(One, 2) with { Carrier = carrier.Id, IsMercenary = true });
        Assert.True(look.Hired);
        Assert.Equal(2, look.Count);
    }
}
