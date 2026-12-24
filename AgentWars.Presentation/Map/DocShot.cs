namespace AgentWars.Presentation.Map;

/// <summary>A state of the client that the <c>docshot=</c> launch option stages for a documentation picture.</summary>
/// <remarks>
/// <para>Purpose: Names the pictures of the README and the how-to-play guide that need a state which no launch option reaches by itself.</para>
/// <para>When to use: In <see cref="MapLaunchOptions.DocShot"/> and <see cref="DocShots"/>.</para>
/// <para>Expected outcome: <see cref="None"/> when no shot was asked for or the option was refused.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum DocShot
{
    /// <summary>No shot.</summary>
    None,

    /// <summary>The title screen.</summary>
    TitleScreen,

    /// <summary>The new-game screen on its Global tab with two homes picked.</summary>
    NewGameGlobal,

    /// <summary>The new-game screen's Start game button, with its footer.</summary>
    StartButton,

    /// <summary>A commander row of the new-game screen that has no model.</summary>
    NoModelButton,

    /// <summary>The commander popover of the new-game screen.</summary>
    ModelPopover,

    /// <summary>The new-game screen's Regional tab on Western Europe.</summary>
    RegionalPreview,

    /// <summary>The multiplayer lobby of a hosted match.</summary>
    NetworkLobby,

    /// <summary>The console's Command tab in a loaded match.</summary>
    CommandTab,

    /// <summary>The console's Ready control in a loaded match.</summary>
    ReadyDoneOpen,

    /// <summary>The game menu in a loaded match.</summary>
    SaveLoadMenu,

    /// <summary>A loaded match, the way it opens, in a full picture.</summary>
    MatchOpener,
}
