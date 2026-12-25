namespace AgentWars.Presentation.Map;

/// <summary>Tells which screen a start of the client opens on.</summary>
/// <remarks>
/// <para>Purpose: The client and the startup splash follow one rule, so the splash cannot show over a start that opens something else.</para>
/// <para>When to use: When the client builds its screens.</para>
/// <para>Expected outcome: A yes or no from the launch options alone.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class LaunchScreens
{
    /// <summary>Tells whether the client opens on its title screen.</summary>
    /// <remarks>
    /// <para>Purpose: A match, a recording, a load, a join and a request for the new-game screen each open something else.</para>
    /// <para>When to use: By the client at startup.</para>
    /// <para>Expected outcome: True only when none of those is asked for.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="options">The launch options.</param>
    /// <returns>Whether the title screen opens.</returns>
    public static bool OpensTitleScreen(MapLaunchOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return options.Match is null && options.Recording is null && options.Load is null && !options.NewGameScreenRequested && options.Network.Join is null;
    }
}
