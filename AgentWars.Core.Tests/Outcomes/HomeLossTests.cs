using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Tests.Outcomes;

/// <summary>Tests the home loss and home control counts.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's home control progress cases.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The reference's answers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HomeLossTests
{
    /// <summary>Four hexes that stand for the reference's A, B, C and the empty one.</summary>
    /// <remarks>
    /// <para>Purpose: Valid resolution 3 cells.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Four hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly HexCell[] Hexes = [.. HexGrid.Disk(HexCell.Parse("83391afffffffff"), 1).Take(4)];

    /// <summary>The seats that the tests use.</summary>
    /// <remarks>
    /// <para>Purpose: Seat 1 is the owner.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Seats 1 to 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId One = new(1);

    /// <summary>The second seat.</summary>
    /// <remarks>
    /// <para>Purpose: The rival.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Seat 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId Two = new(2);

    /// <summary>Makes a control map from owners.</summary>
    /// <remarks>
    /// <para>Purpose: Seat numbers 1 and above are seats and 0 is Neutral.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static Dictionary<HexCell, Owner> Control(params (int Hex, int Seat)[] entries) =>
        entries.ToDictionary(entry => Hexes[entry.Hex], entry => entry.Seat == 0 ? Owner.Neutral : Owner.Of(new SeatId(entry.Seat)));

    /// <summary>Gives the urban cells of a hex from a list.</summary>
    /// <remarks>
    /// <para>Purpose: Hex 0, 1 and 2 have the given counts and the rest have none.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static Func<HexCell, int> Urban(params int[] counts) => cell => Array.IndexOf(Hexes, cell) is var index and >= 0 && index < counts.Length ? counts[index] : 0;

    /// <summary>The every hex rule needs every home hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first control case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Met with both hexes, not with one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheEveryHexRuleNeedsEveryHomeHex()
    {
        ImmutableArray<HexCell> home = [Hexes[0], Hexes[1]];

        HomeControlProgress held = HomeLoss.Control(home, One, Control((0, 1), (1, 1)), Urban(60, 30), null);
        HomeControlProgress missing = HomeLoss.Control(home, One, Control((0, 1)), Urban(60, 30), null);

        Assert.True(held.ControlWinMet);
        Assert.Equal(0, held.NeededUrbanCells);
        Assert.False(missing.ControlWinMet);
    }

    /// <summary>A 75 percent share is met by the hexes that hold enough urban cells.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second control case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 75 needed, met by A and B only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeventyFivePercentShareIsMetByEnoughCells()
    {
        ImmutableArray<HexCell> home = [Hexes[0], Hexes[1], Hexes[2]];
        HomeControlProgress Progress(params int[] held) => HomeLoss.Control(home, One, Control([.. held.Select(hex => (hex, 1))]), Urban(60, 30, 10), 0.75);

        Assert.True(Progress(0, 1).ControlWinMet);
        Assert.Equal(75, Progress(0, 1).NeededUrbanCells);
        Assert.False(Progress(0, 2).ControlWinMet);
        Assert.False(Progress(1, 2).ControlWinMet);
    }

    /// <summary>A home with no generated urban cells falls back to every hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third control case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Met only with every hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHomeWithoutUrbanCellsFallsBackToEveryHex()
    {
        ImmutableArray<HexCell> home = [Hexes[0], Hexes[1]];

        HomeControlProgress met = HomeLoss.Control(home, Two, Control((0, 2), (1, 2)), Urban(), 0.75);
        HomeControlProgress missing = HomeLoss.Control(home, Two, Control((0, 2)), Urban(), 0.75);

        Assert.Equal(0, met.TotalUrbanCells);
        Assert.True(met.ControlWinMet);
        Assert.False(missing.ControlWinMet);
    }

    /// <summary>Holding exactly the threshold meets the share.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fourth control case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 75 needed and held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HoldingExactlyTheThresholdMeetsTheShare()
    {
        HomeControlProgress progress = HomeLoss.Control([Hexes[0], Hexes[1]], One, Control((0, 1)), Urban(75, 25), 0.75);

        Assert.Equal(75, progress.NeededUrbanCells);
        Assert.Equal(75, progress.HeldUrbanCells);
        Assert.True(progress.ControlWinMet);
    }

    /// <summary>Cells held by other seats or Neutral are lost, and the home is lost at 90 percent.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first loss case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 15 lost of 14 needed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CellsHeldByOthersOrNeutralAreLost()
    {
        HomeLossProgress loss = HomeLoss.Loss([Hexes[0], Hexes[1], Hexes[2]], One, Control((0, 2), (1, 0), (2, 1)), Urban(10, 5, 0), 0.9);

        Assert.Equal([15, 14, 2, 3], [loss.LostUrbanCells, loss.NeededUrbanCells, loss.LostHexes, loss.TotalHexes]);
        Assert.False(loss.EveryHexRule);
        Assert.True(loss.HomeLost);
    }

    /// <summary>Hexes with no controller or held by the owner are not lost.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second loss case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Not lost.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void UncontrolledAndOwnedHexesAreNotLost()
    {
        ImmutableArray<HexCell> home = [Hexes[0], Hexes[1], Hexes[2]];

        HomeLossProgress uncontrolled = HomeLoss.Loss(home, One, Control((0, 2), (2, 1)), Urban(10, 5, 0), 0.9);
        HomeLossProgress ownerHeld = HomeLoss.Loss(home, One, Control((0, 2), (1, 1), (2, 1)), Urban(10, 5, 0), 0.9);

        Assert.Equal(10, uncontrolled.LostUrbanCells);
        Assert.False(uncontrolled.HomeLost);
        Assert.False(ownerHeld.HomeLost);
    }

    /// <summary>Without a share the home is lost only when every hex is held by others.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third loss case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Lost only with all three.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WithoutAShareEveryHexMustBeLost()
    {
        ImmutableArray<HexCell> home = [Hexes[0], Hexes[1], Hexes[2]];

        HomeLossProgress partial = HomeLoss.Loss(home, One, Control((0, 2), (1, 0)), Urban(10, 5, 0), null);
        HomeLossProgress all = HomeLoss.Loss(home, One, Control((0, 2), (1, 0), (2, 3)), Urban(10, 5, 0), null);

        Assert.True(partial.EveryHexRule);
        Assert.Equal(0, partial.NeededUrbanCells);
        Assert.False(partial.HomeLost);
        Assert.True(all.HomeLost);
    }

    /// <summary>A home with no original urban cells uses the every hex rule.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fourth loss case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The rule applies and the home stands.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHomeWithNoOriginalUrbanCellsUsesTheEveryHexRule()
    {
        HomeLossProgress loss = HomeLoss.Loss([Hexes[0], Hexes[1]], One, Control((0, 2)), Urban(), 0.9);

        Assert.True(loss.EveryHexRule);
        Assert.False(loss.HomeLost);
    }

    /// <summary>The needed cells round up from the share.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the rounding case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 9 of 10.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheNeededCellsRoundUp()
    {
        Assert.Equal(9, HomeLoss.Loss([Hexes[0]], One, Control((0, 2)), Urban(10), 0.9).NeededUrbanCells);
        Assert.Equal(3, HomeLoss.Loss([Hexes[0]], One, Control((0, 2)), Urban(4), 0.51).NeededUrbanCells);
    }

    /// <summary>An empty home has no loss and is not lost.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the empty case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: All zeros.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEmptyHomeIsNeverLost()
    {
        HomeLossProgress empty = HomeLoss.Loss([], One, Control(), Urban(5), 0.9);

        Assert.Equal([0, 0, 0, 0, 0], [empty.LostUrbanCells, empty.TotalUrbanCells, empty.NeededUrbanCells, empty.LostHexes, empty.TotalHexes]);
        Assert.True(empty.EveryHexRule);
        Assert.False(empty.HomeLost);
        Assert.False(HomeLoss.Control([], One, Control(), Urban(5), 0.9).ControlWinMet);
    }
}
