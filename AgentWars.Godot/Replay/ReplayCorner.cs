using AgentWars.Godot.Chrome;
using AgentWars.Godot.Play;
using AgentWars.Presentation.Replay;
using Godot;

namespace AgentWars.Godot.Replay;

/// <summary>Places the replay panel in its corner of the screen.</summary>
/// <remarks>
/// <para>Purpose: The replay of turns and the replay of a battle's beats put their panel in the same place and remember one shift, so a panel that the player moved stays there.</para>
/// <para>When to use: Every frame while a replay panel shows.</para>
/// <para>Expected outcome: The panel sits 12 px from the left and the bottom, moved by <see cref="Shift"/> and kept between the top bar, the console and the window's edges.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ReplayCorner
{
    /// <summary>The distance of the panel from the left and the bottom edge.</summary>
    private const float Margin = 12f;

    /// <summary>Gets or sets how far the player moved the panel from its home, kept until the program closes and not saved.</summary>
    public static Vector2 Shift { get; set; }

    /// <summary>Puts the panel at its home, moved by the shift and kept inside the map's area.</summary>
    /// <remarks>
    /// <para>Purpose: A resize or the console unfolding must not leave the panel outside.</para>
    /// <para>When to use: Every frame while a replay shows.</para>
    /// <para>Expected outcome: The panel is between the top bar, the console and the window's edges.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="corner">The box that holds the panel, or null.</param>
    /// <param name="root">The control that the box is added to.</param>
    /// <param name="chrome">The interface, which names the console's left edge.</param>
    public static void Place(VBoxContainer? corner, Control root, MatchChrome chrome)
    {
        if (corner is null)
        {
            return;
        }

        Vector2 size = corner.GetCombinedMinimumSize();
        Vector2 window = root.Size;
        float homeX = Margin;
        float homeY = window.Y - Margin - size.Y;
        Shift = new Vector2((float)PanelShift.Clamp(Shift.X, homeX, size.X, 0.0, chrome.ConsoleLeft()), (float)PanelShift.Clamp(Shift.Y, homeY, size.Y, TopBar.BarHeight, window.Y));
        corner.Size = size;
        corner.Position = new Vector2(homeX, homeY) + Shift;
    }
}
