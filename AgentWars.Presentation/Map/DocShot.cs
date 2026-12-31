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

    /// <summary>The startup splash, held at a fixed step.</summary>
    SplashScreen,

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

    /// <summary>The build popup with two rows queued.</summary>
    UnitBuilding,

    /// <summary>A hex whose queue has fortified it, with the wall of its fortifications.</summary>
    FortificationMap,

    /// <summary>The Hire tab of the build popup with a raise ordered.</summary>
    HirePanel,

    /// <summary>The Credits readout of the top bar, with the upkeep of a mercenary.</summary>
    CreditsTopbar,

    /// <summary>The infantry token, on a transparent background.</summary>
    TokenInfantry,

    /// <summary>The armor token, on a transparent background.</summary>
    TokenArmor,

    /// <summary>The naval token, on a transparent background.</summary>
    TokenNaval,

    /// <summary>The air token, on a transparent background.</summary>
    TokenAir,

    /// <summary>The missile token, on a transparent background.</summary>
    TokenMissile,

    /// <summary>The mercenary token, on a transparent background.</summary>
    TokenMercenary,

    /// <summary>The fortification token, on a transparent background.</summary>
    TokenFortification,

    /// <summary>The Bonuses tip of an armor unit's origin flag.</summary>
    UnitBonusesArmored,

    /// <summary>The Bonuses tip of an infantry unit's origin flag.</summary>
    UnitOrigin,

    /// <summary>A battle unit's move preview through terrain it has a bonus in.</summary>
    TerrainBonusMovement,

    /// <summary>A battle unit's move preview along a road.</summary>
    TacticalRoadMovement,

    /// <summary>A battle unit's move preview along a railway.</summary>
    TacticalRailMovement,

    /// <summary>A fleet selected with a march queued across an ocean of the global map.</summary>
    GlobalFleetCrossing,

    /// <summary>The stack callout of a hex that holds a ship and ground units, on its Transport tab.</summary>
    Sealift,

    /// <summary>An armor unit aiming at an enemy unit on the next hex.</summary>
    RangedAttackTarget,

    /// <summary>A missile aiming a launch at an explored hex.</summary>
    MissileLaunch,

    /// <summary>Three lone armor pieces on the map: whole, one step lost and two steps lost.</summary>
    DamageMapPieces,

    /// <summary>The stack list of a hex with a whole, a damaged and a badly damaged armor unit.</summary>
    DamageStackList,

    /// <summary>The tip of a damaged armor unit's flag in the stack list, with its Strength line.</summary>
    DamageUnitTip,

    /// <summary>The update of a turn that damaged, repaired and wore units by weather.</summary>
    DamageReport,

    /// <summary>The tip of an Old Guard armor unit's flag, with its service record.</summary>
    ServiceOldGuardArmor,

    /// <summary>The tip of a Veteran mercenary air unit's flag, with its service record.</summary>
    ServiceVeteranAir,

    /// <summary>The tip of an empty hex in snow, with its Attrition line.</summary>
    WeatherAttritionHexTip,

    /// <summary>The stack list of a hex in snow with a Green and a Veteran armor unit.</summary>
    WeatherAttritionStackList,
}
