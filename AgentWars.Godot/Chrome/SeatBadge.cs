using System.Globalization;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The numbered flag of a seat.</summary>
/// <remarks>
/// <para>Purpose: A small rounded square in the seat's color with the seat's number, used by the new-game rows and the top bar.</para>
/// <para>When to use: Add one and call <see cref="Show"/> with the seat's number.</para>
/// <para>Expected outcome: A 28 pixel square.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class SeatBadge : Label
{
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
        CustomMinimumSize = new Vector2(28f, 28f);
        AddThemeColorOverride("font_color", Colors.White);
        var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(colors.Bar), BorderColor = ChromeTheme.ToColor(colors.Text), ContentMarginLeft = 0f, ContentMarginRight = 0f };
        box.SetCornerRadiusAll(5);
        box.SetBorderWidthAll(1);
        AddThemeStyleboxOverride("normal", box);
    }
}
