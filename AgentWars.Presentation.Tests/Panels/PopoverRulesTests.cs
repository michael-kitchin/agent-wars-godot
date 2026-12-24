using System.Numerics;
using AgentWars.Presentation.Panels;

namespace AgentWars.Presentation.Tests.Panels;

/// <summary>Checks where an anchored popover goes and which inputs close it.</summary>
/// <remarks>
/// <para>Purpose: The commander popover and the game options popover share <see cref="PopoverPlacement"/> and <see cref="PopoverClosing"/>, and the reference closes them by Escape and by a press outside the popover and its anchor.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: The popover stays inside a 12 px margin, sits 6 px off its anchor, and only Escape and a press outside both rectangles close it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PopoverRulesTests
{
    /// <summary>The window used by the placement tests, 1,920 by 1,080 pixels.</summary>
    /// <remarks>
    /// <para>Purpose: The window size the screenshots use.</para>
    /// <para>When to use: As the room of a placement.</para>
    /// <para>Expected outcome: A fixed size.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Vector2 Window = new(1920f, 1080f);

    /// <summary>A popover with room below its anchor is centered under it.</summary>
    /// <remarks>
    /// <para>Purpose: The usual placement.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The left edge centers the popover on the anchor, and the top edge is 6 px below the anchor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APopoverWithRoomIsCenteredBelowItsAnchor()
    {
        Vector2 corner = PopoverPlacement.Place(new PopoverRect(900f, 100f, 120f, 30f), new Vector2(300f, 200f), Window);

        Assert.Equal(new Vector2(810f, 136f), corner);
    }

    /// <summary>A popover that would leave the window on either side is pushed back inside the margin.</summary>
    /// <remarks>
    /// <para>Purpose: Anchors near the left or right edge.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The left edge is 12 px from the window's left or the right edge 12 px from its right.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APopoverNearAnEdgeStaysInsideTheMargin()
    {
        Vector2 left = PopoverPlacement.Place(new PopoverRect(0f, 100f, 40f, 30f), new Vector2(300f, 200f), Window);
        Vector2 right = PopoverPlacement.Place(new PopoverRect(1900f, 100f, 20f, 30f), new Vector2(300f, 200f), Window);

        Assert.Equal(PopoverPlacement.WindowMargin, left.X);
        Assert.Equal(Window.X - 300f - PopoverPlacement.WindowMargin, right.X);
    }

    /// <summary>A popover wider than the window keeps its left edge at the margin.</summary>
    /// <remarks>
    /// <para>Purpose: The high bound of the clamp never falls below the margin.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A left edge of 12.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APopoverWiderThanTheWindowStartsAtTheMargin()
    {
        Vector2 corner = PopoverPlacement.Place(new PopoverRect(900f, 100f, 120f, 30f), new Vector2(2000f, 200f), Window);

        Assert.Equal(PopoverPlacement.WindowMargin, corner.X);
    }

    /// <summary>A popover with no room below its anchor goes above it.</summary>
    /// <remarks>
    /// <para>Purpose: Anchors near the bottom of the window.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The bottom edge is 6 px above the anchor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APopoverWithNoRoomBelowGoesAbove()
    {
        Vector2 corner = PopoverPlacement.Place(new PopoverRect(900f, 1000f, 120f, 30f), new Vector2(300f, 200f), Window);

        Assert.Equal(1000f - PopoverPlacement.AnchorGap - 200f, corner.Y);
    }

    /// <summary>A popover that fits exactly above the bottom margin still goes below.</summary>
    /// <remarks>
    /// <para>Purpose: The room test allows the popover's bottom edge to touch the margin.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The top edge is 6 px below the anchor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APopoverThatFitsExactlyGoesBelow()
    {
        Vector2 corner = PopoverPlacement.Place(new PopoverRect(900f, 832f, 120f, 30f), new Vector2(300f, 200f), Window);

        Assert.Equal(868f, corner.Y);
    }

    /// <summary>A popover taller than the room above and below keeps its top edge at the margin.</summary>
    /// <remarks>
    /// <para>Purpose: The popover never goes above the top margin.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A top edge of 12.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APopoverWithNoRoomAboveStartsAtTheMargin()
    {
        Vector2 corner = PopoverPlacement.Place(new PopoverRect(900f, 300f, 120f, 30f), new Vector2(300f, 900f), Window);

        Assert.Equal(PopoverPlacement.WindowMargin, corner.Y);
    }

    /// <summary>Escape closes the popover, wherever the mouse is.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's Escape.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Escape.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EscapeCloses()
    {
        Assert.Equal(PopoverClose.Escape, PopoverClosing.Of(true, null, Popover(), Anchor()));
    }

    /// <summary>A press outside the popover and its anchor closes the popover, and a press inside either does not.</summary>
    /// <remarks>
    /// <para>Purpose: The anchor's own button opens and closes the popover, so a press on it must not close it first.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: PressOutside only for the point outside both rectangles.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyAPressOutsideBothCloses()
    {
        Assert.Equal(PopoverClose.PressOutside, PopoverClosing.Of(false, new Vector2(10f, 10f), Popover(), Anchor()));
        Assert.Equal(PopoverClose.None, PopoverClosing.Of(false, new Vector2(150f, 250f), Popover(), Anchor()));
        Assert.Equal(PopoverClose.None, PopoverClosing.Of(false, new Vector2(110f, 110f), Popover(), Anchor()));
    }

    /// <summary>An input that is neither Escape nor a press does not close the popover.</summary>
    /// <remarks>
    /// <para>Purpose: Mouse motion and other keys leave the popover open.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: None.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OtherInputDoesNotClose()
    {
        Assert.Equal(PopoverClose.None, PopoverClosing.Of(false, null, Popover(), Anchor()));
    }

    /// <summary>The left and top edges of a rectangle are inside it, and the right and bottom edges are outside.</summary>
    /// <remarks>
    /// <para>Purpose: Matches Godot's <c>Rect2.HasPoint</c>, so a press on an edge closes the popover exactly as before.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Inside at the top left corner, outside at the right and bottom edges.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EdgesFollowGodotsPointTest()
    {
        var rect = new PopoverRect(100f, 200f, 50f, 40f);

        Assert.True(rect.Contains(100f, 200f));
        Assert.False(rect.Contains(150f, 220f));
        Assert.False(rect.Contains(120f, 240f));
        Assert.False(rect.Contains(99.5f, 220f));
    }

    /// <summary>Makes the popover's rectangle of the closing tests.</summary>
    /// <remarks>
    /// <para>Purpose: A popover below its anchor.</para>
    /// <para>When to use: In the closing tests.</para>
    /// <para>Expected outcome: A 300 by 200 pixel rectangle at (50, 136).</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static PopoverRect Popover() => new(50f, 136f, 300f, 200f);

    /// <summary>Makes the anchor's rectangle of the closing tests.</summary>
    /// <remarks>
    /// <para>Purpose: The button that opened the popover, above it.</para>
    /// <para>When to use: In the closing tests.</para>
    /// <para>Expected outcome: A 120 by 30 pixel rectangle at (100, 100).</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static PopoverRect Anchor() => new(100f, 100f, 120f, 30f);
}
