using AgentWars.Core.Seats;
using AgentWars.Core.Units;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Tests.Tooltips;

/// <summary>Checks how every tip icon is drawn.</summary>
/// <remarks>
/// <para>Purpose: The client draws the icons, so every icon must have a picture or a color.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: No icon is left without a way to draw it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TipIconsTests
{

    /// <summary>Checks that each unit type maps to its own picture.</summary>
    /// <remarks>
    /// <para>Purpose: A group in a tip must never lose its picture.</para>
    /// <para>When to use: Runs with the class.</para>
    /// <para>Expected outcome: Every type gives a distinct icon with a picture name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryUnitTypeHasItsOwnPicture()
    {
        var seen = new HashSet<TipIcon>();
        foreach (UnitType type in Enum.GetValues<UnitType>())
        {
            TipIcon icon = TipIcons.ForType(type);
            Assert.NotEqual(TipIcon.None, icon);
            Assert.NotNull(TipIcons.UnitPictureOf(icon));
            Assert.True(seen.Add(icon));
        }
    }

    /// <summary>Checks that runs with no seat stay equal and a seat tells them apart.</summary>
    /// <remarks>
    /// <para>Purpose: The new field must not disturb existing comparisons.</para>
    /// <para>When to use: Runs with the class.</para>
    /// <para>Expected outcome: Equal without a seat, unequal with different seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARunKeepsEqualityWithNoSeat()
    {
        Assert.Equal(new TipRun("x"), new TipRun("x"));
        Assert.Null(new TipRun("x").Seat);
        Assert.NotEqual(new TipRun("x", Seat: new SeatId(1)), new TipRun("x", Seat: new SeatId(2)));
    }

    /// <summary>Each icon but None is a chip with a color or has a file.</summary>
    /// <remarks>
    /// <para>Purpose: A missing mapping would draw nothing in a tooltip.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Chips have colors, the others have files.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryIconIsAChipOrAPicture()
    {
        foreach (TipIcon icon in Enum.GetValues<TipIcon>().Where(icon => icon != TipIcon.None))
        {
            if (TipIcons.IsSwatch(icon))
            {
                Assert.Null(TipIcons.AssetOf(icon));
                _ = TipIcons.SwatchColor(icon);
            }
            else
            {
                Assert.True(TipIcons.AssetOf(icon) is not null || TipIcons.UnitPictureOf(icon) is not null);
            }
        }
    }
}
