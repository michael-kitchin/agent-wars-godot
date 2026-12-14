namespace AgentWars.Presentation.Panels;

/// <summary>What a button of the title screen does.</summary>
/// <remarks>
/// <para>Purpose: Names the four buttons.</para>
/// <para>When to use: In <see cref="TitleEntry"/>.</para>
/// <para>Expected outcome: Four values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum TitleAction
{
    /// <summary>Opens the new-game screen.</summary>
    NewGame,

    /// <summary>Opens a recording of the Electron game.</summary>
    WatchRecording,

    /// <summary>Opens Settings, without a match.</summary>
    Settings,

    /// <summary>Closes the program.</summary>
    Quit,
}
