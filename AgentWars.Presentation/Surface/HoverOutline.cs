using AgentWars.Core.Seats;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Surface;

/// <summary>The thin outline of the player's own coin under the pointer.</summary>
/// <remarks>
/// <para>Purpose: A hover cue that says "this is yours to select". A dark hairline from 1.00 to 1.05 of the coin's radius separates a light band from 1.05 to 1.13 from the coin's white rim. Electron has no such cue.</para>
/// <para>When to use: When the coin under the pointer changes, and when a new board shows.</para>
/// <para>Expected outcome: The radii and colors of the outline, and whether a pile gets one.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HoverOutline
{
    /// <summary>Where the dark hairline starts, in coin radii.</summary>
    public const double DarkInner = 1.00;

    /// <summary>Where the dark hairline ends and the light band starts, in coin radii.</summary>
    public const double DarkOuter = 1.05;

    /// <summary>Where the light band ends, in coin radii.</summary>
    public const double LightOuter = 1.13;

    /// <summary>The dark hairline's opacity.</summary>
    public const double DarkAlpha = 0.70;

    /// <summary>The color of the dark hairline.</summary>
    public static readonly RgbColor Dark = RgbColor.FromHex("1A1F28");

    /// <summary>The color of the light band.</summary>
    public static readonly RgbColor Light = RgbColor.FromHex("FFF6D6");

    /// <summary>Tells whether a pile gets the outline.</summary>
    /// <remarks>
    /// <para>Purpose: Only a seat's own coin, never an enemy's, a last-seen marker or anything for an observer.</para>
    /// <para>When to use: For the pile under the pointer.</para>
    /// <para>Expected outcome: True when the seat is not null, the board is not an observer's, and the pile holds at least one unit of the seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="board">The board.</param>
    /// <param name="pile">The pile under the pointer, or null for a last-seen marker or no pile.</param>
    /// <param name="seat">The seat that plays, or null for an observer.</param>
    public static bool Shows(IUnitBoard board, UnitPile? pile, SeatId? seat)
    {
        ArgumentNullException.ThrowIfNull(board);
        return Shows(board.IsObserving, pile, seat);
    }

    /// <summary>Tells whether a pile gets the outline, without a board.</summary>
    /// <remarks>
    /// <para>Purpose: The rule itself, so a test needs no board.</para>
    /// <para>When to use: By the board overload and the tests.</para>
    /// <para>Expected outcome: As the board overload.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="observing">Whether the viewer only watches.</param>
    /// <param name="pile">The pile under the pointer, or null.</param>
    /// <param name="seat">The seat that plays, or null for an observer.</param>
    public static bool Shows(bool observing, UnitPile? pile, SeatId? seat) =>
        !observing && seat is { } own && pile is not null && pile.Units.Any(unit => unit.Owner.Seat == own);
}
