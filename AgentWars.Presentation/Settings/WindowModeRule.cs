namespace AgentWars.Presentation.Settings;

/// <summary>The states of the game's window that matter to the Window setting.</summary>
/// <remarks>
/// <para>Purpose: Mirrors the engine's window modes without referencing the engine.</para>
/// <para>When to use: By <see cref="WindowModeRule"/> and the client's window code.</para>
/// <para>Expected outcome: Each engine mode maps to one value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum WindowState
{
    /// <summary>An ordinary window.</summary>
    Windowed,

    /// <summary>A window shrunk to the task bar.</summary>
    Minimized,

    /// <summary>A window enlarged to the work area by the player.</summary>
    Maximized,

    /// <summary>A borderless window that covers the screen.</summary>
    Fullscreen,

    /// <summary>Exclusive full screen.</summary>
    ExclusiveFullscreen,
}

/// <summary>Decides whether the Window setting needs the window's state changed.</summary>
/// <remarks>
/// <para>Purpose: A visual setting must never change the window's size or state, so the window is touched only when its state does not satisfy the choice.</para>
/// <para>When to use: At start, and when the Window value itself changes.</para>
/// <para>Expected outcome: Windowed accepts a maximized or minimized window as it is.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class WindowModeRule
{
    /// <summary>Gives the state to set for a choice, or none.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a maximized window maximized under Windowed.</para>
    /// <para>When to use: Before setting the window's mode.</para>
    /// <para>Expected outcome: Null when the current state already satisfies the choice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="choice">The chosen Window value.</param>
    /// <param name="current">The window's state now.</param>
    /// <returns>The state to set, or null to leave the window alone.</returns>
    public static WindowState? Needs(WindowChoice choice, WindowState current) => choice switch
    {
        WindowChoice.Borderless => current == WindowState.Fullscreen ? null : WindowState.Fullscreen,
        WindowChoice.FullScreen => current == WindowState.ExclusiveFullscreen ? null : WindowState.ExclusiveFullscreen,
        _ => current is WindowState.Fullscreen or WindowState.ExclusiveFullscreen ? WindowState.Windowed : null,
    };

    /// <summary>Tells whether a preference change moved the Window value.</summary>
    /// <remarks>
    /// <para>Purpose: Only a change of the Window value may touch the window.</para>
    /// <para>When to use: In the handler of every preference change.</para>
    /// <para>Expected outcome: True only when the value differs from the last one applied, or none was applied.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="applied">The value applied last, or null.</param>
    /// <param name="now">The value in the preferences.</param>
    /// <returns>True when the window should be asked again.</returns>
    public static bool Changed(WindowChoice? applied, WindowChoice now) => applied != now;
}
