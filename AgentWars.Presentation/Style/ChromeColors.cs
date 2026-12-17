using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Style;

/// <summary>The colors of the interface that are not a seat's.</summary>
/// <remarks>
/// <para>Purpose: One table of the values in <c>doc/ui-style-guide.md</c>, so no control sets its own. The Godot project builds its theme from it.</para>
/// <para>When to use: When the theme is built, and for the few things drawn on the map in an interface color, such as the selection ring.</para>
/// <para>Expected outcome: The values of the style guide.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ChromeColors
{
    /// <summary>Panels, popups and toasts.</summary>
    /// <remarks>
    /// <para>Purpose: The console, selection panel, stack callout, Settings, dialogs and toast.</para>
    /// <para>When to use: As a panel's fill.</para>
    /// <para>Expected outcome: Navy.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RgbColor Panel { get; } = RgbColor.FromHex("1B2838");

    /// <summary>The top bar and the console footer.</summary>
    /// <remarks>
    /// <para>Purpose: Deeper than a panel, so the bar reads as a frame.</para>
    /// <para>When to use: As their fill.</para>
    /// <para>Expected outcome: Dark navy.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RgbColor Bar { get; } = RgbColor.FromHex("121B27");

    /// <summary>The top bar while a battle shows.</summary>
    /// <remarks>
    /// <para>Purpose: The battle header replaces the top bar's contents and gives it a plum fill, as the reference's does.</para>
    /// <para>When to use: As the bar's fill during a battle.</para>
    /// <para>Expected outcome: Dark plum.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RgbColor BattleBar { get; } = RgbColor.FromHex("17141F");

    /// <summary>The top bar's bottom edge while a battle shows.</summary>
    /// <remarks>
    /// <para>Purpose: The line under the battle header.</para>
    /// <para>When to use: As the bar's border during a battle.</para>
    /// <para>Expected outcome: Muted plum.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RgbColor BattleBorder { get; } = RgbColor.FromHex("4A3247");

    /// <summary>The console's tab rail.</summary>
    /// <remarks>
    /// <para>Purpose: A step between the panel and the bar.</para>
    /// <para>When to use: As the rail's fill.</para>
    /// <para>Expected outcome: Dark navy.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RgbColor Rail { get; } = RgbColor.FromHex("141F2D");

    /// <summary>Dividers inside the bar and the rail.</summary>
    /// <remarks>
    /// <para>Purpose: Separates groups.</para>
    /// <para>When to use: As a line color.</para>
    /// <para>Expected outcome: Navy.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RgbColor Divider { get; } = RgbColor.FromHex("243246");

    /// <summary>A panel's edge, before it is halved in strength.</summary>
    /// <remarks>
    /// <para>Purpose: Muted steel blue, the reference's border color.</para>
    /// <para>When to use: As a border color.</para>
    /// <para>Expected outcome: Steel blue.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RgbColor Border { get; } = RgbColor.FromHex("5A7090");

    /// <summary>Body text.</summary>
    /// <remarks>
    /// <para>Purpose: Off-white on navy.</para>
    /// <para>When to use: As the default font color.</para>
    /// <para>Expected outcome: Near white.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RgbColor Text { get; } = RgbColor.FromHex("F4F6F8");

    /// <summary>Secondary text.</summary>
    /// <remarks>
    /// <para>Purpose: Secondary lines.</para>
    /// <para>When to use: For hints and labels.</para>
    /// <para>Expected outcome: Light gray blue.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RgbColor MutedText { get; } = RgbColor.FromHex("B7C4D4");

    /// <summary>Error text on navy.</summary>
    /// <remarks>
    /// <para>Purpose: Errors and refusals.</para>
    /// <para>When to use: On navy surfaces only.</para>
    /// <para>Expected outcome: Light red.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RgbColor ErrorText { get; } = RgbColor.FromHex("F0A8A8");

    /// <summary>The face of every button.</summary>
    /// <remarks>
    /// <para>Purpose: Every button looks the same, whatever it does.</para>
    /// <para>When to use: As a button's fill, with white text.</para>
    /// <para>Expected outcome: Teal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RgbColor ButtonFace { get; } = RgbColor.FromHex("115E59");

    /// <summary>The border of a button.</summary>
    /// <remarks>
    /// <para>Purpose: A light teal edge.</para>
    /// <para>When to use: As a button's border.</para>
    /// <para>Expected outcome: Light teal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RgbColor ButtonBorder { get; } = RgbColor.FromHex("7DCEC8");

    /// <summary>A disabled button, a toggle that is off and an unselected tab.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps its place and reads as unavailable.</para>
    /// <para>When to use: As the fill of such a control, with <see cref="DisabledText"/>.</para>
    /// <para>Expected outcome: Gray teal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RgbColor ButtonDisabled { get; } = RgbColor.FromHex("3B5654");

    /// <summary>The green that means done: a seat's Ready check and a hit die.</summary>
    /// <remarks>
    /// <para>Purpose: One light green for good news on dark panels.</para>
    /// <para>When to use: For the check on a side's chip and for the dice chips.</para>
    /// <para>Expected outcome: <c>#86EFAC</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RgbColor ReadyMark { get; } = RgbColor.FromHex("86EFAC");

    /// <summary>The border of a disabled button.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the button's edge while it is dimmed.</para>
    /// <para>When to use: For disabled buttons.</para>
    /// <para>Expected outcome: <c>#6B8A87</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RgbColor ButtonDisabledBorder { get; } = RgbColor.FromHex("6B8A87");

    /// <summary>The text of a disabled control.</summary>
    /// <remarks>
    /// <para>Purpose: Pairs with <see cref="ButtonDisabled"/>.</para>
    /// <para>When to use: As the text of such a control.</para>
    /// <para>Expected outcome: Light gray teal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RgbColor DisabledText { get; } = RgbColor.FromHex("B5C9C7");

    /// <summary>The fill of text fields and dropdowns.</summary>
    /// <remarks>
    /// <para>Purpose: Light, so they read as editable.</para>
    /// <para>When to use: As a field's fill, with dark text.</para>
    /// <para>Expected outcome: Light teal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RgbColor Field { get; } = RgbColor.FromHex("D4EFEC");

    /// <summary>The selection.</summary>
    /// <remarks>
    /// <para>Purpose: The ring under a selected stack, and a selected row.</para>
    /// <para>When to use: For anything selected, together with a ring or a bold row, never alone.</para>
    /// <para>Expected outcome: Gold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RgbColor Selection { get; } = RgbColor.FromHex("F2C14E");

    /// <summary>Ranged attacks, strikes, launches and the reach outline.</summary>
    /// <remarks>
    /// <para>Purpose: Attack lines, which also differ by dash pattern and arrowhead.</para>
    /// <para>When to use: For anything aggressive.</para>
    /// <para>Expected outcome: Crimson.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RgbColor Attack { get; } = RgbColor.FromHex("B91C1C");

    /// <summary>A hex where a fight took place, during playback.</summary>
    /// <remarks>
    /// <para>Purpose: The combat mark.</para>
    /// <para>When to use: During playback.</para>
    /// <para>Expected outcome: Yellow.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RgbColor Combat { get; } = RgbColor.FromHex("F5C400");

    /// <summary>A hex where a unit was lost, during playback.</summary>
    /// <remarks>
    /// <para>Purpose: The loss mark.</para>
    /// <para>When to use: During playback.</para>
    /// <para>Expected outcome: Red.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RgbColor Loss { get; } = RgbColor.FromHex("E53935");

    /// <summary>The face of a hovered button.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's hover color.</para>
    /// <para>When to use: As the fill of a hovered or pressed button.</para>
    /// <para>Expected outcome: Steel blue.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RgbColor ButtonHover { get; } = RgbColor.FromHex("3A6A8F");

    /// <summary>The text of a field or dropdown.</summary>
    /// <remarks>
    /// <para>Purpose: Dark teal on the light field.</para>
    /// <para>When to use: As the text color on <see cref="Field"/>.</para>
    /// <para>Expected outcome: Dark teal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RgbColor FieldText { get; } = RgbColor.FromHex("0B3B37");

    /// <summary>The border of a field or dropdown.</summary>
    /// <remarks>
    /// <para>Purpose: Teal edge of a light field.</para>
    /// <para>When to use: As the border on <see cref="Field"/>.</para>
    /// <para>Expected outcome: Teal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RgbColor FieldBorder { get; } = RgbColor.FromHex("0F766E");

    /// <summary>A raised bar, such as a hovered cell of the top bar or the rail.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>--chrome-bg-raised</c>.</para>
    /// <para>When to use: As the fill of a hovered cell.</para>
    /// <para>Expected outcome: A lighter navy.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RgbColor Raised { get; } = RgbColor.FromHex("243044");

    /// <summary>The light teal edge.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>--chrome-accent-edge</c>, the mark of a selected tab and of a focused control.</para>
    /// <para>When to use: As an edge or a line.</para>
    /// <para>Expected outcome: A light teal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RgbColor Accent { get; } = RgbColor.FromHex("7DCEC8");

    /// <summary>The gray of a disabled icon or label on the bars.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>--chrome-disabled</c>.</para>
    /// <para>When to use: For a disabled cell of the top bar or the rail.</para>
    /// <para>Expected outcome: A blue gray.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RgbColor DisabledGray { get; } = RgbColor.FromHex("8AA0B8");
}
