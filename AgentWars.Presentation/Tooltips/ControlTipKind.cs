namespace AgentWars.Presentation.Tooltips;

/// <summary>Names every control that has a fixed tip.</summary>
/// <remarks>
/// <para>Purpose: One value for each control whose sentence does not change. Controls whose sentence depends on a fact have a method on <see cref="ControlTips"/>.</para>
/// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
/// <para>Expected outcome: One value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum ControlTipKind
{
    /// <summary>The tip of the global tab control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    GlobalTab,

    /// <summary>The tip of the regional tab control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    RegionalTab,

    /// <summary>The tip of the region select control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    RegionSelect,

    /// <summary>The tip of the randomize region control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    RandomizeRegion,

    /// <summary>The tip of the observe only control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    ObserveOnly,

    /// <summary>The tip of the add opponent control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    AddOpponent,

    /// <summary>The tip of the start game control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    StartGame,

    /// <summary>The tip of the hide choices control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    HideChoices,

    /// <summary>The tip of the show choices control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    ShowChoices,

    /// <summary>The tip of the new game grip control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    NewGameGrip,

    /// <summary>The tip of the ready control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Ready,

    /// <summary>The tip of the orders tab control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    OrdersTab,

    /// <summary>The tip of the reports tab control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    ReportsTab,

    /// <summary>The tip of the commanders tab control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    CommandersTab,

    /// <summary>The tip of the build tab control.</summary>
    /// <remarks>
    /// <para>Purpose: Says what the Build tab lists, in the form of the other tab tips.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    BuildTab,

    /// <summary>The tip of the forces tab control.</summary>
    /// <remarks>
    /// <para>Purpose: Says what the Forces tab lists, in the form of the other tab tips.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    ForcesTab,

    /// <summary>The tip of the selection close control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    SelectionClose,

    /// <summary>The tip of the selection grip control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    SelectionGrip,

    /// <summary>The tip of the selection expand control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    SelectionExpand,

    /// <summary>The tip of the selection collapse control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    SelectionCollapse,

    /// <summary>The tip of the dismiss mercenary control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    DismissMercenary,

    /// <summary>The tip of the dismiss cancel control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    DismissCancel,

    /// <summary>The tip of the dismiss confirm control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    DismissConfirm,

    /// <summary>The tip of the minimap collapse control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    MinimapCollapse,

    /// <summary>The tip of the minimap expand control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    MinimapExpand,

    /// <summary>The tip of the map mode tabs show control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    MapModeTabsShow,

    /// <summary>The tip of the map mode tabs hide control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    MapModeTabsHide,

    /// <summary>The tip of the weather map mode control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence, with the port's difference for the legend.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    MapModeWeather,

    /// <summary>The tip of the tech map mode control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence, with the port's difference for the legend.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    MapModeTech,

    /// <summary>The tip of the control map mode control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence, with the port's difference for the legend.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    MapModeControl,

    /// <summary>The tip of the production map mode control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence, with the port's difference for the legend.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    MapModeProduction,

    /// <summary>The tip of the terrain legend control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence, with the port's difference for the legend.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    MapLegend,

    /// <summary>The tip of the settings button control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    SettingsButton,

    /// <summary>The tip of the game menu button control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    GameMenuButton,

    /// <summary>The tip of the stack close control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    StackClose,

    /// <summary>The tip of the stack select all control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    StackSelectAll,

    /// <summary>The tip of the stack add all control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    StackAddAll,

    /// <summary>The tip of the stack callout select tab control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    StackSelectTab,

    /// <summary>The tip of the stack callout transport tab control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    StackTransportTab,

    /// <summary>The tip of the cargo slot choice control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    SealiftSlot,

    /// <summary>The tip of the cargo slot landing button control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    SealiftDebark,

    /// <summary>The tip of the stack remove all control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    StackRemoveAll,

    /// <summary>The tip of the stack unit select control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    StackUnitSelect,

    /// <summary>The tip of the stack unit unselect control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    StackUnitUnselect,

    /// <summary>The tip of the air strike target control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    AirStrikeTarget,

    /// <summary>The tip of the ranged aim control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    RangedAim,

    /// <summary>The tip of the ranged stop control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    RangedStop,

    /// <summary>The tip of the strike aim control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    StrikeAim,

    /// <summary>The tip of the strike stop control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    StrikeStop,

    /// <summary>The tip of the launch aim control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    LaunchAim,

    /// <summary>The tip of the launch stop control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    LaunchStop,

    /// <summary>The tip of the air drop aim control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    AirDropAim,

    /// <summary>The tip of the air drop stop control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    AirDropStop,

    /// <summary>The tip of the air drop disabled control.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    AirDropDisabled,

    /// <summary>The tip of the chat panel's expand control.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's own sentence, with the delivery wording of this port.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    ChatExpand,

    /// <summary>The tip of the chat panel's collapse control.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's own sentence, with the delivery wording of this port.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    ChatCollapse,

    /// <summary>The tip of a side's tab in the chat panel.</summary>
    /// <remarks>
    /// <para>Purpose: The reference has no tabs, so the sentence is this port's.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    ChatTab,

    /// <summary>The tip of the chat panel's Public tab.</summary>
    /// <remarks>
    /// <para>Purpose: The reference has no Public channel, so the sentence is this port's.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    ChatPublicTab,

    /// <summary>The tip of the chat panel's message field.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's own sentence, with the delivery wording of this port.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    ChatField,

    /// <summary>The tip of the chat panel's send control.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's own sentence, with the delivery wording of this port.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    ChatSend,

    /// <summary>The tip of the chat panel's edit control.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's own sentence, with the delivery wording of this port.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    ChatEdit,

    /// <summary>The tip of the chat panel's cancel control.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's own sentence, with the delivery wording of this port.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    ChatCancel,

    /// <summary>The tip of the chat panel's grip control.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's own sentence, with the delivery wording of this port.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    ChatGrip,

    /// <summary>The tip of the battle header's Exit Battle button.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's sentence without its words on world-map orders, which an observer has none of.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    ExitBattle,

    /// <summary>The tip of the Ok button of an AI-only battle's result.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    BattleResultOk,

    /// <summary>The tip of the Ok button of a timed result notice.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's own sentence.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    BattleResultTimedOk,

    /// <summary>The tip of the Exit Battle button of a result that a player fought.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's own sentence for a wiped-out human battle.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    BattleResultExit,

    /// <summary>The tip of the header's Exit button when the player fights the battle.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's own sentence: the world-map orders come back and the turn plays.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    HumanExitBattle,

    /// <summary>The tip of the battle header's force bar.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's sentence with its claim about fog of war left out, because a side with fog counts only the sub-units that it sees.</para>
    /// <para>When to use: Pass to <see cref="ControlTips.Text(ControlTipKind)"/>.</para>
    /// <para>Expected outcome: One kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    BattleForceBar
}
