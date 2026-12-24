using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests which piles get the hover outline.</summary>
/// <remarks>
/// <para>Purpose: Only a seat's own coin gets it: not an enemy's, not a last-seen marker, and nothing for an observer.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HoverOutlineTests
{
    /// <summary>The hex of the piles.</summary>
    private static readonly HexCell Cell = HexCell.Parse("83194bfffffffff");

    /// <summary>The seat that plays.</summary>
    private static readonly SeatId Mine = new(1);

    /// <summary>Makes a unit of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the tests short.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: An infantry unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The owner seat.</param>
    /// <param name="ordinal">The unit number.</param>
    private static BoardUnit Unit(int seat, int ordinal) =>
        new(new UnitId(new SideCode(SeatKind.Ai, seat), UnitType.Infantry, ordinal), Owner.Of(new SeatId(seat)), Cell, ordinal);

    /// <summary>Own, enemy, mixed, missing and observer cases.</summary>
    /// <remarks>
    /// <para>Purpose: The rule of <see cref="HoverOutline.Shows(bool, UnitPile?, SeatId?)"/>.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: As described.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyTheSeatsOwnPileShowsIt()
    {
        var own = new UnitPile(Cell, [Unit(1, 1)]);
        var enemy = new UnitPile(Cell, [Unit(2, 1)]);
        var mixed = new UnitPile(Cell, [Unit(2, 1), Unit(1, 2)]);
        Assert.True(HoverOutline.Shows(false, own, Mine));
        Assert.False(HoverOutline.Shows(false, enemy, Mine));
        Assert.True(HoverOutline.Shows(false, mixed, Mine));
        Assert.False(HoverOutline.Shows(false, null, Mine));
        Assert.False(HoverOutline.Shows(true, own, Mine));
        Assert.False(HoverOutline.Shows(false, own, null));
    }

    /// <summary>The radii rise and the colors are the user's.</summary>
    /// <remarks>
    /// <para>Purpose: The hairline lies inside the band, and both stay outside the coin.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: 1.00 below 1.05 below 1.13, and the two colors.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheRadiiAndColorsAreFixed()
    {
        Assert.True(HoverOutline.DarkInner < HoverOutline.DarkOuter && HoverOutline.DarkOuter < HoverOutline.LightOuter && HoverOutline.LightOuter <= 1.0);
        Assert.Equal(CoinRim.InnerShare, HoverOutline.DarkOuter);
        Assert.Equal("1A1F28", $"{HoverOutline.Dark.R:X2}{HoverOutline.Dark.G:X2}{HoverOutline.Dark.B:X2}");
        Assert.Equal("FFC83D", $"{HoverOutline.Light.R:X2}{HoverOutline.Light.G:X2}{HoverOutline.Light.B:X2}");
        Assert.Equal(0.70, HoverOutline.DarkAlpha);
    }
}
