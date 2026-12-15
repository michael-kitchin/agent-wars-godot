using AgentWars.Presentation.Lobby;

namespace AgentWars.Presentation.Tests.Lobby;

/// <summary>Checks the new-game panel geometry and the sentence it shows over a match.</summary>
/// <remarks>
/// <para>Purpose: The panel is 432 px wide, held 12 px inside the map, and slides its height in 150 ms.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Clamping, sliding and the sentence follow the reference.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LobbyPanelPlaceTests
{


    /// <summary>A drag that leaves the area is held inside it.</summary>
    /// <remarks>
    /// <para>Purpose: The reference clamps with the inset on every side.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Each edge keeps the inset, and a place inside is left alone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADragIsHeldTwelvePixelsInsideTheArea()
    {
        PanelOffset inside = LobbyPanelPlace.Clamp(new PanelOffset(100f, 80f), 300f, 1280f, 676f);
        Assert.Equal(new PanelOffset(100f, 80f), inside);
        Assert.Equal(new PanelOffset(12f, 12f), LobbyPanelPlace.Clamp(new PanelOffset(-50f, -9f), 300f, 1280f, 676f));
        Assert.Equal(new PanelOffset(1280f - 432f - 12f, 676f - 300f - 12f), LobbyPanelPlace.Clamp(new PanelOffset(9000f, 9000f), 300f, 1280f, 676f));
    }

    /// <summary>A panel that does not fit sits at the inset.</summary>
    /// <remarks>
    /// <para>Purpose: The reference never gives a place under the inset.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The place is 12 and 12.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAreaThatIsTooSmallKeepsThePanelAtTheInset()
    {
        Assert.Equal(new PanelOffset(12f, 12f), LobbyPanelPlace.Clamp(new PanelOffset(400f, 400f), 900f, 300f, 300f));
    }

    /// <summary>The height rises fastest at first and ends exactly at the target.</summary>
    /// <remarks>
    /// <para>Purpose: The reference slides for 150 ms with ease-out.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Zero is the start, the middle is past half way, and the end is the target.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSlideEasesOutAndEndsAtTheTarget()
    {
        Assert.Equal(50f, LobbyPanelPlace.SlideHeight(50f, 300f, 0f), 0.01f);
        Assert.True(LobbyPanelPlace.SlideHeight(50f, 300f, 75f) > 175f);
        Assert.Equal(300f, LobbyPanelPlace.SlideHeight(50f, 300f, 150f));
        Assert.Equal(300f, LobbyPanelPlace.SlideHeight(50f, 300f, 400f));
        Assert.False(LobbyPanelPlace.SlideIsOver(50f, 300f, 100f));
        Assert.True(LobbyPanelPlace.SlideIsOver(50f, 300f, 150f));
    }

    /// <summary>A change under one pixel is over at once.</summary>
    /// <remarks>
    /// <para>Purpose: The reference declines to animate it.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The target is returned and the slide is over.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASmallChangeDoesNotSlide()
    {
        Assert.Equal(100.4f, LobbyPanelPlace.SlideHeight(100f, 100.4f, 0f));
        Assert.True(LobbyPanelPlace.SlideIsOver(100f, 100.4f, 0f));
    }
}
