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

    /// <summary>The result of a finished observed match on the new-game screen.</summary>
    FirstEndGame,

    /// <summary>The question that Load game asks over a live match.</summary>
    LoadConfirm,

    /// <summary>The whole screen with the chat panel open.</summary>
    MessagesWholeScreen,

    /// <summary>The chat field with a side picked and a sample sentence typed.</summary>
    MessagesTyping,

    /// <summary>A draft waiting above the chat field.</summary>
    MessagesSent,

    /// <summary>The chat history, expanded.</summary>
    MessagesHistory,

    /// <summary>The end-of-turn update toast.</summary>
    StatusPopup,

    /// <summary>The charts dialog, whole screen.</summary>
    ChartsWholeScreen,

    /// <summary>A relationship card of the charts dialog.</summary>
    ChartsRelationship,



    /// <summary>The line charts of the charts dialog.</summary>
    ChartsLineGraphs,

    /// <summary>The playback of an earlier turn, whole screen.</summary>
    PlaybackWholeScreen,

    /// <summary>The playback panel, expanded.</summary>
    PlaybackExpanded,

    /// <summary>The playback panel, collapsed on the last turn.</summary>
    PlaybackLastTurn,

    /// <summary>An opened recording of the Electron game.</summary>
    RecordingReplay,

    /// <summary>The Tactical Battles list that Ready offers.</summary>
    TacticalBattleDialog,


    /// <summary>The stack callout with one unit picked.</summary>
    StackSelectOne,

    /// <summary>The stack callout with several units picked.</summary>
    StackSelectSeveral,

    /// <summary>Units selected, with the route preview to a hovered hex.</summary>
    MovementPlanningRoute,

    /// <summary>A unit selected with the ranged aim on.</summary>
    RangedAttackPanel,

    /// <summary>An air unit aiming a strike.</summary>
    AirStrike,

    /// <summary>A move that is ordered, with its row in the Orders tab.</summary>
    MovementPlanningOrdered,
}
