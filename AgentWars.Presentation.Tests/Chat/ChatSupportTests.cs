using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Chat;

namespace AgentWars.Presentation.Tests.Chat;

/// <summary>Tests the size, visibility and draft echo rules of the chat panel.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's tests of <c>chatPanelSize</c>, <c>chatPanelShouldShow</c> and the placement of the message band.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ChatSupportTests
{
    /// <summary>A dragged size stays inside its limits.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the clamp.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Clamped and rounded sizes, and 140 on a short map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ClampKeepsTheSizeInsideItsLimits()
    {
        Assert.Equal((280f, 140f), ChatPanelSize.Clamp(10f, 10f, 800f));
        Assert.Equal((640f, 776f), ChatPanelSize.Clamp(900f, 900f, 800f));
        Assert.Equal((301f, 201f), ChatPanelSize.Clamp(300.5f, 200.5f, 800f));
        Assert.Equal(140f, ChatPanelSize.Clamp(400f, 400f, 100f).Height);
    }

    /// <summary>An open legend beside the panel narrows the band, and a legend that leaves too little room moves the band back to the inset.</summary>
    /// <remarks>
    /// <para>Purpose: The reference starts the free space past the legend while it is open, so the default width follows the legend's right edge.</para>
    /// <para>When to use: Runs with the class.</para>
    /// <para>Expected outcome: A wider obstacle gives a narrower band, down to the rule for a space under 280.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheBandStartsPastTheLegend()
    {
        Assert.Equal(400f, ChatPanelSize.BandWidth(1200f, 300f));
        Assert.Equal(376f, ChatPanelSize.BandWidth(1200f, 800f));
        Assert.Equal(400f, ChatPanelSize.BandWidth(1200f, 1000f));
    }

    /// <summary>The band width is a third of the map, or the space beside the minimap.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>toastBandSpan</c> and <c>messageToastBandWidth</c>.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The smaller of the space and a third, and the map's inset when the space is under 280.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BandWidthFollowsTheReference()
    {
        Assert.Equal(300f, ChatPanelSize.BandWidth(900f, 200f));
        Assert.Equal(500f, ChatPanelSize.BandWidth(1500f, 100f));
        Assert.Equal(1000f / 3f, ChatPanelSize.BandWidth(1000f, 700f), 3);
        Assert.Equal(100f / 3f, ChatPanelSize.BandWidth(100f, 90f), 3);
        Assert.Equal(300f, ChatPanelSize.MaxHistoryHeight(601f));
    }

    /// <summary>The message window's band is the chat panel's band, wider only for its tabs.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>messageToastBandWidth</c> with a tab row, so the window over the map is as wide as the chat panel under it unless its tabs need more.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: A short tab row gives the band, a long one gives its own width, never more than the map less its insets, and a row that is not a number counts as none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheMessageBandGrowsOnlyForItsTabs()
    {
        Assert.Equal(500f, ChatPanelSize.MessageBandWidth(1500f, 100f, 200f));
        Assert.Equal(640f, ChatPanelSize.MessageBandWidth(1500f, 100f, 640f));
        Assert.Equal(876f, ChatPanelSize.MessageBandWidth(900f, 200f, 2000f));
        Assert.Equal(500f, ChatPanelSize.MessageBandWidth(1500f, 100f, float.NaN));
    }

    /// <summary>The panel shows only when nothing hides it.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>chatPanelShouldShow</c> and <c>chatMessagingAvailable</c>.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Each condition hides it alone, and an all-AI match with messages off and no human has nobody to message.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void VisibilityNeedsEveryCondition()
    {
        Assert.True(ChatVisibility.ShouldShow(Input()));
        Assert.False(ChatVisibility.ShouldShow(Input() with { PlaybackRunning = true }));
        Assert.False(ChatVisibility.ShouldShow(Input() with { MapToastShowing = true }));
        Assert.False(ChatVisibility.ShouldShow(Input() with { AutoAdvance = true }));
        Assert.False(ChatVisibility.ShouldShow(Input() with { EndScreenShowing = true }));
        Assert.False(ChatVisibility.ShouldShow(Input() with { MatchOnScreen = false }));
        Assert.False(ChatVisibility.ShouldShow(Input() with { MessagingAvailable = ChatVisibility.MessagingAvailable(false, false) }));
        Assert.True(ChatVisibility.MessagingAvailable(true, false));
        Assert.True(ChatVisibility.MessagingAvailable(false, true));
    }

    /// <summary>The echo matches the cleaned text and the same recipient only.</summary>
    /// <remarks>
    /// <para>Purpose: Only the draft itself proves that a stage landed.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: "  hi  " matches the draft "hi", and a draft to another side does not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DraftEchoMatchesCleanedText()
    {
        ImmutableArray<MessageDraft> drafts = [new(new SeatId(1), new SeatId(2), "hi")];

        Assert.True(ChatDraftEcho.Holds(drafts, new SeatId(2), "  hi  "));
        Assert.False(ChatDraftEcho.Holds(drafts, new SeatId(3), "hi"));
        Assert.False(ChatDraftEcho.Holds(drafts, null, "hi"));
        Assert.False(ChatTexts.CanStage("  \n "));
    }

    /// <summary>Makes an input that shows the panel.</summary>
    /// <remarks>
    /// <para>Purpose: Each test changes one condition.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: An input for which the panel shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ChatVisibilityInput Input() => new()
    {
        MatchOnScreen = true,
        PlaybackRunning = false,
        MapToastShowing = false,
        AutoAdvance = false,
        EndScreenShowing = false,
        MessagingAvailable = true,
    };
}
