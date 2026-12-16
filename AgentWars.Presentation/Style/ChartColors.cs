using AgentWars.Core.Campaigns;
using AgentWars.Core.Diplomacy;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Style;

/// <summary>The colors of the charts dialog's stances, postures and agreement levels.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's stance, posture and agreement CSS variables. Seat colors come from <see cref="SeatPalettes"/>, and the rest of the dialog from <see cref="ChromeColors"/>.</para>
/// <para>When to use: By the charts dialog's strips and stacks.</para>
/// <para>Expected outcome: Constants and pure functions.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ChartColors
{
    /// <summary>The color of a stance.</summary>
    /// <remarks>
    /// <para>Purpose: Hostile red through friendly green.</para>
    /// <para>When to use: A stance pill or cell.</para>
    /// <para>Expected outcome: One color for each stance.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for a value that is not a stance.</para>
    /// </remarks>
    /// <param name="stance">The stance.</param>
    /// <returns>The color.</returns>
    public static RgbColor StanceColor(Stance stance) => stance switch
    {
        Stance.Hostile => RgbColor.FromHex("E24B4A"),
        Stance.Wary => RgbColor.FromHex("EF9F27"),
        Stance.Neutral => RgbColor.FromHex("9AA5A3"),
        Stance.Cordial => RgbColor.FromHex("5DCAA5"),
        Stance.Friendly => RgbColor.FromHex("7FB93A"),
        _ => throw new ArgumentOutOfRangeException(nameof(stance), stance, "Not a stance."),
    };

    /// <summary>The color of a posture.</summary>
    /// <remarks>
    /// <para>Purpose: One hue for each posture.</para>
    /// <para>When to use: A posture strip cell.</para>
    /// <para>Expected outcome: One color for each posture.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for a value that is not a posture.</para>
    /// </remarks>
    /// <param name="posture">The posture.</param>
    /// <returns>The color.</returns>
    public static RgbColor PostureColor(Posture posture) => posture switch
    {
        Posture.Overland => RgbColor.FromHex("C08A4E"),
        Posture.Maritime => RgbColor.FromHex("4BA3E3"),
        Posture.Strangle => RgbColor.FromHex("B07CD8"),
        Posture.Blitz => RgbColor.FromHex("F2C14E"),
        _ => throw new ArgumentOutOfRangeException(nameof(posture), posture, "Not a posture."),
    };

    /// <summary>The fill of an agreement cell.</summary>
    /// <remarks>
    /// <para>Purpose: One hue from dark to light for one, two, or three or more active agreements.</para>
    /// <para>When to use: A cell with at least one active agreement.</para>
    /// <para>Expected outcome: The color of level 1, 2 or 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="activeCount">How many agreements are active.</param>
    /// <returns>The color.</returns>
    public static RgbColor AgreementColor(int activeCount) => Math.Clamp(activeCount, 1, 3) switch
    {
        1 => RgbColor.FromHex("4F6F99"),
        2 => RgbColor.FromHex("7D9CC4"),
        _ => RgbColor.FromHex("B3C9E6"),
    };
}
