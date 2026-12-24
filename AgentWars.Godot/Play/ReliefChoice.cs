using AgentWars.Presentation.Map;

namespace AgentWars.Godot.Play;

/// <summary>Picks the relief name that a map is drawn with.</summary>
/// <remarks>
/// <para>Purpose: A relief given on the command line wins over the remembered setting, and every screen that starts a map makes that choice the same way.</para>
/// <para>When to use: When a map starts, a preview opens or a launch option set is passed on.</para>
/// <para>Expected outcome: The launch option's own text when <c>relief=</c> was given, and the setting's name otherwise.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ReliefChoice
{
    /// <summary>Gives the relief name for this run.</summary>
    /// <remarks>
    /// <para>Purpose: One reading of the launch option and the setting.</para>
    /// <para>When to use: Wherever <c>Relief</c> of the launch options is filled in.</para>
    /// <para>Expected outcome: The option's text when <c>ReliefGiven</c> is true, and otherwise the name of the setting's relief.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="options">The launch options.</param>
    /// <param name="settings">The settings of this computer.</param>
    public static string NameFor(MapLaunchOptions options, ClientSettings settings) =>
        options.ReliefGiven ? options.Relief : ClientSettings.NameOf(settings.Relief);
}
