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
    /// <summary>The Window choice last applied or remembered, which a preference change compares with.</summary>
    private static WindowChoice? _applied;

    /// <summary>Applies the saved choice at start, and follows the Window setting from then on.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the first mode, or only remembers the choice when a screenshot or measurement sets its own size.</para>
    /// <para>When to use: Once, from the client's start.</para>
    /// <para>Expected outcome: Each later preference change goes through <see cref="Follow"/>, which compares with this choice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="window">The window.</param>
    /// <param name="settings">The saved choices.</param>
    /// <param name="apply">False to leave the window as it is.</param>
    public static void Start(Window window, ClientSettings settings, bool apply)
    {
        WindowChoice choice = settings.Current.Window;
        if (apply)
        {
            Apply(window, choice);
        }

        _applied = choice;
        settings.Changed += preferences => Follow(window, preferences.Window);
    }

    /// <summary>Applies the choice only when the Window value itself changed.</summary>
    /// <remarks>
    /// <para>Purpose: A relief, palette or sound change must not take a maximized window out of its state.</para>
    /// <para>When to use: On every preference change.</para>
    /// <para>Expected outcome: The window is touched only for a new Window value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="window">The window.</param>
    /// <param name="choice">The choice in the preferences.</param>
    public static void Follow(Window window, WindowChoice choice)
    {
        if (!WindowModeRule.Changed(_applied, choice))
        {
            return;
        }

        _applied = choice;
        Apply(window, choice);
    }

    /// <summary>Puts the window in a mode.</summary>
    /// <remarks>
    /// <para>Purpose: Applies one choice, leaving a window that already satisfies it alone.</para>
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

        WindowState? wanted = WindowModeRule.Needs(choice, StateOf(window.Mode));
        if (wanted is null)
        {
            return;
        }

        Window.ModeEnum mode = wanted switch
        {
            WindowState.Fullscreen => Window.ModeEnum.Fullscreen,
            WindowState.ExclusiveFullscreen => Window.ModeEnum.ExclusiveFullscreen,
            _ => Window.ModeEnum.Windowed,
        };
        window.Mode = mode;
        if (window.Mode != mode)
        {
            GameLog.Info("The system did not accept the window mode {0}", choice);
        }
    }

    private static WindowState StateOf(Window.ModeEnum mode) => mode switch
    {
        Window.ModeEnum.Minimized => WindowState.Minimized,
        Window.ModeEnum.Maximized => WindowState.Maximized,
        Window.ModeEnum.Fullscreen => WindowState.Fullscreen,
        Window.ModeEnum.ExclusiveFullscreen => WindowState.ExclusiveFullscreen,
        _ => WindowState.Windowed,
    };
}
