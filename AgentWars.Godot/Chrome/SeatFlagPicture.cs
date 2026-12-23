using AgentWars.Core.Seats;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>Makes the numbered flag of a seat as a small picture.</summary>
/// <remarks>
/// <para>Purpose: A rich text label takes pictures and not controls, so tips and Reports draw the flag that <see cref="SeatBadge"/> shows as a control. The size, color and corner radius are the badge's, and the digits come from a small baked bitmap font, so no font or viewport is needed.</para>
/// <para>When to use: By <see cref="TipPictures"/> when a tip run names a seat.</para>
/// <para>Expected outcome: One cached texture for each seat, made at twice the size it is drawn at so it stays sharp.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class SeatFlagPicture
{
    /// <summary>The width the picture is drawn at, as the badge's 1.125 em of 13 px text.</summary>
    public const int DrawnWidth = 15;

    /// <summary>The height the picture is drawn at, as the badge's 0.75 em.</summary>
    public const int DrawnHeight = 10;

    private const int Scale = 2;

    private const int CornerRadius = 4;

    /// <summary>The digits 1 to 6 as five rows of three cells.</summary>
    private static readonly string[][] Digits =
    [
        ["010", "110", "010", "010", "111"],
        ["111", "001", "111", "100", "111"],
        ["111", "001", "111", "001", "111"],
        ["101", "101", "111", "001", "001"],
        ["111", "100", "111", "001", "111"],
        ["111", "100", "111", "101", "111"],
    ];

    private static readonly Dictionary<int, Texture2D> Made = [];

    /// <summary>Gives the flag of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Draws the seat's map color in a rounded box with its white number, once.</para>
    /// <para>When to use: When a run carries a seat.</para>
    /// <para>Expected outcome: The same texture for the same seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat, from 1 to 6.</param>
    public static Texture2D Of(SeatId seat)
    {
        if (Made.TryGetValue(seat.Number, out Texture2D? cached))
        {
            return cached;
        }

        int width = DrawnWidth * Scale;
        int height = DrawnHeight * Scale;
        Color fill = ChromeTheme.ToColor(SeatPalettes.Of(seat).Map);
        Image image = Image.CreateEmpty(width, height, false, Image.Format.Rgba8);
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (InsideCorners(x, y, width, height))
                {
                    image.SetPixel(x, y, fill);
                }
            }
        }

        DrawDigit(image, seat.Number, width, height);
        var texture = ImageTexture.CreateFromImage(image);
        Made[seat.Number] = texture;
        return texture;
    }

    private static bool InsideCorners(int x, int y, int width, int height)
    {
        int dx = x < CornerRadius ? CornerRadius - x - 1 : x >= width - CornerRadius ? x - (width - CornerRadius) : -1;
        int dy = y < CornerRadius ? CornerRadius - y - 1 : y >= height - CornerRadius ? y - (height - CornerRadius) : -1;
        if (dx < 0 || dy < 0)
        {
            return true;
        }

        return ((dx + 0.5f) * (dx + 0.5f)) + ((dy + 0.5f) * (dy + 0.5f)) <= CornerRadius * CornerRadius;
    }

    private static void DrawDigit(Image image, int seat, int width, int height)
    {
        if (seat < 1 || seat > Digits.Length)
        {
            return;
        }

        string[] rows = Digits[seat - 1];
        int glyphWidth = 3 * Scale;
        int glyphHeight = 5 * Scale;
        int left = (width - glyphWidth) / 2;
        int top = (height - glyphHeight) / 2;
        for (int row = 0; row < rows.Length; row++)
        {
            for (int column = 0; column < 3; column++)
            {
                if (rows[row][column] != '1')
                {
                    continue;
                }

                for (int dy = 0; dy < Scale; dy++)
                {
                    for (int dx = 0; dx < Scale; dx++)
                    {
                        image.SetPixel(left + (column * Scale) + dx, top + (row * Scale) + dy, Colors.White);
                    }
                }
            }
        }
    }
}
