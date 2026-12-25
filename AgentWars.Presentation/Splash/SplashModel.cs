using AgentWars.Core.Logging;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Splash;

/// <summary>What the startup splash says, what color it has, and when it shows.</summary>
/// <remarks>
/// <para>Purpose: Keeps the splash's facts out of the Godot project, so they are tested.</para>
/// <para>When to use: By the client when it starts.</para>
/// <para>Expected outcome: A subtitle, two colors and a yes or no.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SplashModel
{
    /// <summary>The solid ground behind the splash, the background of the Electron game's icon.</summary>
    public const string BackgroundHex = "14141C";

    /// <summary>The yellow of the icon's letters.</summary>
    public const string LogoHex = "FFD740";

    /// <summary>Gets the subtitle under the logo.</summary>
    /// <remarks>
    /// <para>Purpose: Names the game and its version in capitals.</para>
    /// <para>When to use: When the splash is built.</para>
    /// <para>Expected outcome: <c>AGENT WARS (V0.1.0)</c>, with the version's text before any pre-release part, or <c>AGENT WARS (DEVELOPMENT BUILD)</c> for a build with no version.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="informationalVersion">The assembly's informational version, or null.</param>
    /// <returns>The subtitle.</returns>
    public static string Subtitle(string? informationalVersion)
    {
        if (BuildVersion.Of(informationalVersion) is not { } version)
        {
            return "AGENT WARS (DEVELOPMENT BUILD)";
        }

        string core = version.Split('-')[0];
        return $"AGENT WARS (V{core.ToUpperInvariant()})";
    }

    /// <summary>Tells whether a start of the client shows the splash.</summary>
    /// <remarks>
    /// <para>Purpose: The splash belongs to a start that opens the title screen. A start for a picture or a measurement opens what it asks for.</para>
    /// <para>When to use: When the client builds its screens.</para>
    /// <para>Expected outcome: False with any option that opens another screen, takes a picture or measures, and for a host of a network match. True for the documentation picture of the splash.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="options">The launch options.</param>
    /// <returns>Whether the splash shows.</returns>
    public static bool ShowsFor(MapLaunchOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        bool plain = LaunchScreens.OpensTitleScreen(options)
            && !options.Network.Host
            && !options.OpensMapProof
            && options.Screenshot is null
            && options.Measure is null
            && options.BuildTime is null
            && options.DocShot == DocShot.None
            && options.Panel == LaunchPanel.None;
        return plain || options.DocShot == DocShot.SplashScreen;
    }
}
