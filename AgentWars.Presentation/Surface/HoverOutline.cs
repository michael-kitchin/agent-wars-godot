using AgentWars.Core.Seats;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Surface;

/// <summary>The thin outline of the player's own coin under the pointer.</summary>
/// <remarks>
/// <para>Purpose: A hover cue that says "this is yours to select". It lies on the coin's face and keeps the coin's size, as the owner asked over the earlier rings outside it: a gold band covers the white rim, from 0.895 of the radius (<see cref="CoinRim.InnerShare"/>) to its edge, with a dark hairline just inside it from 0.855. Electron has no such cue.</para>
/// <para>When to use: When the coin under the pointer changes, and when a new board shows.</para>
/// <para>Expected outcome: The radii and colors of the outline, and whether a pile gets one.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HoverOutline
{
    /// <summary>Where the dark hairline starts, in coin radii.</summary>
    public const double DarkInner = 0.855;

    /// <summary>Where the dark hairline ends and the light band starts, in coin radii.</summary>
    public const double DarkOuter = CoinRim.InnerShare;

    /// <summary>Where the light band ends, in coin radii.</summary>
    public const double LightOuter = 1.0;

    /// <summary>The dark hairline's opacity.</summary>
    public const double DarkAlpha = 0.70;

    /// <summary>The color of the dark hairline.</summary>
    public static readonly RgbColor Dark = RgbColor.FromHex("1A1F28");

    /// <summary>The color of the gold band over the rim.</summary>
    public static readonly RgbColor Light = RgbColor.FromHex("FFC83D");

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
