using AgentWars.Core.Logging;
using AgentWars.Presentation.Settings;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>Applies the Window setting to the game's window.</summary>
/// <remarks>
/// <para>Purpose: Borderless is the engine's full screen mode and FullScreen is its exclusive full screen. The mode is read back, and a refusal is logged.</para>
/// <para>When to use: At start, unless a screenshot or measurement sets its own size, and when the player picks a value.</para>
/// <para>Expected outcome: The window has the chosen mode, or the log holds one line.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class WindowModes
{
    /// <summary>Puts the window in a mode.</summary>
    /// <remarks>
    /// <para>Purpose: Applies one choice.</para>
    /// <para>When to use: See the class.</para>
    /// <para>Expected outcome: Nothing happens without a display, as in a headless run.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="window">The window.</param>
    /// <param name="choice">The choice.</param>
    public static void Apply(Window window, WindowChoice choice)
    {
        if (DisplayServer.GetName() == "headless")
        {
            return;
        }

        Window.ModeEnum wanted = choice switch
        {
            WindowChoice.Borderless => Window.ModeEnum.Fullscreen,
            WindowChoice.FullScreen => Window.ModeEnum.ExclusiveFullscreen,
            _ => Window.ModeEnum.Windowed,
        };
        if (window.Mode == wanted)
        {
            return;
        }

        window.Mode = wanted;
        if (window.Mode != wanted)
        {
            GameLog.Info("The system did not accept the window mode {0}", choice);
        }
    }
}
