namespace AgentWars.Presentation.Map;

/// <summary>A dialog that the <c>panel=</c> launch option opens for a picture.</summary>
/// <remarks>
/// <para>Purpose: Names the dialogs whose layout a picture proves.</para>
/// <para>When to use: In <see cref="MapLaunchOptions.Panel"/> and <see cref="LaunchPanels"/>.</para>
/// <para>Expected outcome: <see cref="None"/> when no panel was asked for or the option was refused.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum LaunchPanel
{
    /// <summary>No panel.</summary>
    None,

    /// <summary>Settings, the This computer tab, over the new-game screen.</summary>
    SettingsComputer,

    /// <summary>Settings, the About tab, over the new-game screen.</summary>
    SettingsAbout,

    /// <summary>Settings, the Match tab, in a match that was started or loaded.</summary>
    SettingsMatch,

    /// <summary>The new-game screen's Game Options popover.</summary>
    GameOptions,

    /// <summary>The new-game screen's commander popover of the first AI side.</summary>
    Commander,

    /// <summary>The multiplayer lobby, whose setup column shows at once.</summary>
    LobbyOptions,

    /// <summary>The seat dialog of a saved match, with sample seats.</summary>
    LoadSeats,
}
