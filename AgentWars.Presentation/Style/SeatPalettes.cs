using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Style;

/// <summary>The three shades of one seat's color, or of Neutral.</summary>
/// <remarks>
/// <para>Purpose: Map colors territory, coins and lines. Bar colors the seat's chip and force bars and is brighter, so it reads on the dark bar. Text colors the seat's name on a navy surface. Outline is the hex outline of Neutral and is the same as Map for a seat.</para>
/// <para>When to use: Take it from <see cref="SeatPalettes"/>.</para>
/// <para>Expected outcome: The values of <c>doc/ui-style-guide.md</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Map">The color on the map.</param>
/// <param name="Bar">The color of the seat's chip and bars.</param>
/// <param name="Text">The color of the seat's name.</param>
/// <param name="Outline">The color of the hex outline.</param>
public readonly record struct SeatColors(RgbColor Map, RgbColor Bar, RgbColor Text, RgbColor Outline);

/// <summary>The colors of the six seats and of Neutral.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>seatPalette.ts</c>, with six seats, and taking its values from <c>doc/ui-style-guide.md</c>. One table so the map, the bar, the console and the minimap agree.</para>
/// <para>When to use: Whenever something is drawn in a seat's color.</para>
/// <para>Expected outcome: Six distinct colors for seats one to six, and Neutral's own.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SeatPalettes
{
    /// <summary>The colors of Neutral.</summary>
    /// <remarks>
    /// <para>Purpose: Units that nobody plays and unclaimed land.</para>
    /// <para>When to use: By <see cref="Of(Owner)"/>.</para>
    /// <para>Expected outcome: Dark gray for the map and a lighter gray for the bar and text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static SeatColors Neutral { get; } = new(RgbColor.FromHex("141414"), RgbColor.FromHex("9CA3AF"), RgbColor.FromHex("D9D9D9"), RgbColor.FromHex("1F1F1F"));

    /// <summary>The colors of seats one to six, in order.</summary>
    /// <remarks>
    /// <para>Purpose: A seat's number picks its color.</para>
    /// <para>When to use: By <see cref="Of(SeatId)"/>.</para>
    /// <para>Expected outcome: Six entries.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<SeatColors> Seats { get; } =
    [
        Seat("115E59", "1B8A82", "7DCEC8"),
        Seat("9D174D", "B02A62", "F0B4C8"),
        Seat("C2410C", "EA580C", "FDBA74"),
        Seat("2563EB", "3B82F6", "A9C1F5"),
        Seat("6B21A8", "8B3FD1", "D3B4F0"),
        Seat("CA8A04", "E0A416", "FDE08A"),
    ];

    /// <summary>Gives the colors of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: A seat's number, from one to six, picks its color.</para>
    /// <para>When to use: When the seat is known.</para>
    /// <para>Expected outcome: The seat's colors.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public static SeatColors Of(SeatId seat) => Seats[seat.Number - 1];

    /// <summary>Gives the colors of an owner.</summary>
    /// <remarks>
    /// <para>Purpose: Neutral has colors of its own.</para>
    /// <para>When to use: When something belongs to a seat or to Neutral.</para>
    /// <para>Expected outcome: The seat's colors or Neutral's.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owner">The owner.</param>
    public static SeatColors Of(Owner owner) => owner.Seat is { } seat ? Of(seat) : Neutral;

    /// <summary>Builds one seat's colors from its three shades.</summary>
    /// <remarks>
    /// <para>Purpose: A seat's outline is its map color.</para>
    /// <para>When to use: By the table above.</para>
    /// <para>Expected outcome: The colors.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map shade.</param>
    /// <param name="bar">The bar shade.</param>
    /// <param name="text">The text shade.</param>
    private static SeatColors Seat(string map, string bar, string text) =>
        new(RgbColor.FromHex(map), RgbColor.FromHex(bar), RgbColor.FromHex(text), RgbColor.FromHex(map));
}
