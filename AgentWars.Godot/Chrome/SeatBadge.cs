using System.Globalization;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The numbered flag of a seat.</summary>
/// <remarks>
/// <para>Purpose: A small flag in the seat's color with the seat's number, used by the new-game rows and the top bar.</para>
/// <para>When to use: Add one and call <see cref="Show"/> with the seat's number.</para>
/// <para>Expected outcome: A flag of 1.125 by 0.75 em in the seat's map color.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class SeatBadge : Label
{
    /// <summary>The flag's width, 1.125 em of the reference's 13 px text.</summary>
    private const float Width = 14.6f;

    /// <summary>The flag's height, 0.75 em.</summary>
    private const float Height = 9.75f;

    /// <summary>Sets the number and color.</summary>
    /// <remarks>
    /// <para>Purpose: Shows which seat the badge stands for.</para>
    /// <para>When to use: After the badge is created, and when the seat changes.</para>
    /// <para>Expected outcome: A badge in the seat's palette color.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat's number, from 1 to 6.</param>
    public void Show(int seat)
    {
        SeatColors colors = SeatPalettes.Of(new SeatId(seat));
        Text = seat.ToString(CultureInfo.InvariantCulture);
        HorizontalAlignment = HorizontalAlignment.Center;
        VerticalAlignment = VerticalAlignment.Center;
        CustomMinimumSize = new Vector2(Width, Height);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        AddThemeColorOverride("font_color", Colors.White);
        AddThemeFontSizeOverride("font_size", 8);
        var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(colors.Map), ContentMarginLeft = 0f, ContentMarginRight = 0f, ContentMarginTop = 0f, ContentMarginBottom = 0f };
        box.SetCornerRadiusAll(2);
        AddThemeStyleboxOverride("normal", box);
    }
}
