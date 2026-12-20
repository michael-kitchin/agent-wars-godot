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

    /// <summary>The widest the middle column gets, so that a very wide window keeps the map in view.</summary>
    public const float MiddleCap = 1200f;

    /// <summary>The middle width under which the seat table folds the commander under the player's name.</summary>
    public const float CompactBelow = 712f;

    /// <summary>Works out the columns for a window.</summary>
    /// <remarks>
    /// <para>Purpose: One rule for the widths, so that the screen holds no numbers of its own.</para>
    /// <para>When to use: By the screen.</para>
    /// <para>Expected outcome: The side columns take 27 and 20 percent within 440 to 520 and 240 to 420 (the left column holds the forces row, which cannot be narrower), the middle takes the rest within 500 to 1,200 so that the columns fill a 1,920 wide window, and a window under about 1,250 wide narrows the middle first, down to 500.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="windowWidth">The window's width in pixels.</param>
    public static NetworkLobbyColumns For(float windowWidth)
    {
        float left = Math.Clamp(MathF.Round(windowWidth * 0.27f), 440f, 520f);
        float right = Math.Clamp(MathF.Round(windowWidth * 0.2f), 240f, 420f);
        float room = windowWidth - (4f * Gap) - left - right;
        float middle = Math.Clamp(room, MiddleFloor, MiddleCap);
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

    /// <summary>Says whether the seat table is too narrow for a column of its own for the commander.</summary>
    /// <remarks>
    /// <para>Purpose: At about 1,280 wide the six columns of a seat row do not fit, so the commander goes under the player's name.</para>
    /// <para>When to use: By the screen, each time its size changes.</para>
    /// <para>Expected outcome: True when the middle column is under <see cref="CompactBelow"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool CompactSeats => Middle < CompactBelow;

    /// <summary>The narrowest each seat row column gets in the folded table: Player (without its swatch), Seat, Home region, Commander (unused) and Status.</summary>
    public static readonly float[] CompactColumnMinimums = [92f, 88f, 88f, 0f, 84f];

    /// <summary>The width of the column that holds a seat row's own buttons, wide enough for "Remove player".</summary>
    public const float ActionColumnWidth = 100f;

    /// <summary>The width that the swatch and its gap add to the Player column.</summary>
    public const float SwatchWidth = 28f;

    /// <summary>The gap between the columns of a seat row.</summary>
    public const float RowSeparation = 4f;

    /// <summary>The space that the seat panel keeps on both sides of its rows.</summary>
    public const float PanelPadding = 32f;

    /// <summary>Gives the narrowest the seat panel can be when its rows are folded and carry buttons.</summary>
    /// <remarks>
    /// <para>Purpose: The window's middle column must hold this, or the whole screen grows past the window and the right column is cut off.</para>
    /// <para>When to use: By the tests, which compare it with the middle column of a 1,280 wide window.</para>
    /// <para>Expected outcome: The four folded columns, the button column, the gaps and the panel's padding added up.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static float FoldedPanelMinimum => CompactColumnMinimums.Sum() + SwatchWidth + ActionColumnWidth + (4f * RowSeparation) + PanelPadding;
}
