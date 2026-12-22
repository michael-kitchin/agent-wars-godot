namespace AgentWars.Presentation.Panels;

/// <summary>What a button of the title screen does.</summary>
/// <remarks>
/// <para>Purpose: Names the buttons.</para>
/// <para>When to use: In <see cref="TitleEntry"/>.</para>
/// <para>Expected outcome: One value for each button.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum TitleAction
{
    /// <summary>Opens the newest unfinished saved match.</summary>
    Continue,

    /// <summary>Opens the new-game screen.</summary>
    NewGame,

    /// <summary>Opens the lobby of a game that this computer hosts.</summary>
    HostMultiplayer,

    /// <summary>Opens the join screen, to join a game that another computer hosts.</summary>
    JoinMultiplayer,

    /// <summary>Opens the list of saved matches.</summary>
    LoadGame,

    /// <summary>Opens a recording of the Electron game.</summary>
    WatchRecording,

    /// <summary>Opens Settings, without a match.</summary>
    Settings,

    /// <summary>Closes the program.</summary>
    Quit,
}
