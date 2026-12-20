namespace AgentWars.Presentation.Lobby;

/// <summary>The widths of the three columns of the multiplayer lobby.</summary>
/// <remarks>
/// <para>Purpose: Settings and map on the left, seats in the middle and invitation and chat on the right (the mockup of the host lobby) must fit a 1,280 by 720 window, and must leave the map behind them visible where the window is wider.</para>
/// <para>When to use: When the screen is built and each time its size changes.</para>
/// <para>Expected outcome: The columns sit left to right from the inset, never wider than their caps, and never wider together than the window.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Left">The width of the settings column.</param>
/// <param name="Middle">The width of the seat table.</param>
/// <param name="Right">The width of the invitation and chat column.</param>
public sealed record NetworkLobbyColumns(float Left, float Middle, float Right)
{
    /// <summary>The space around the columns and between them.</summary>
    public const float Gap = 12f;

    /// <summary>The narrowest the middle column gets before the side columns give way.</summary>
    public const float MiddleFloor = 500f;

    /// <summary>Works out the columns for a window.</summary>
    /// <remarks>
    /// <para>Purpose: One rule for the widths, so that the screen holds no numbers of its own.</para>
    /// <para>When to use: By the screen.</para>
    /// <para>Expected outcome: The side columns take 27 and 20 percent within 440 to 470 and 260 to 400 (the left column holds the forces row, which cannot be narrower), the middle takes the rest within 500 to 760, and a window under about 1,250 wide narrows the middle first, down to 500.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="windowWidth">The window's width in pixels.</param>
    public static NetworkLobbyColumns For(float windowWidth)
    {
        float left = Math.Clamp(MathF.Round(windowWidth * 0.27f), 440f, 470f);
        float right = Math.Clamp(MathF.Round(windowWidth * 0.2f), 260f, 400f);
        float room = windowWidth - (4f * Gap) - left - right;
        float middle = Math.Clamp(room, MiddleFloor, 760f);
        return new NetworkLobbyColumns(left, middle, right);
    }

    /// <summary>Gives the total width that the columns and their gaps take.</summary>
    /// <remarks>
    /// <para>Purpose: Shows how much of the window is left for the map.</para>
    /// <para>When to use: By the screen and the tests.</para>
    /// <para>Expected outcome: The columns plus the gaps on both sides and between them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public float Total => Left + Middle + Right + (4f * Gap);
}
