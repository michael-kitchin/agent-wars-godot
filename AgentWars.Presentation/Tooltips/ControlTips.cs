namespace AgentWars.Presentation.Tooltips;

/// <summary>The sentences of the controls' tips.</summary>
/// <remarks>
/// <para>Purpose: Ports Electron's <c>controlTooltipText.ts</c>, <c>frameTooltipText.ts</c> and <c>popupControlTooltipText.ts</c> letter for letter, so no screen writes a sentence of its own.</para>
/// <para>When to use: Every control that shows a tip asks here.</para>
/// <para>Expected outcome: A sentence. The replay panel keeps its own in its model.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ControlTips
{
    /// <summary>Gives the sentence of a control.</summary>
    /// <remarks>
    /// <para>Purpose: One sentence for each kind.</para>
    /// <para>When to use: By tip providers.</para>
    /// <para>Expected outcome: A non-empty sentence.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for a value that is not a kind.</para>
    /// </remarks>
    /// <param name="kind">The control.</param>
    public static string Text(ControlTipKind kind) => kind switch
    {
        ControlTipKind.GlobalTab => "Start on the world map. Each side picks a different home region.",
        ControlTipKind.RegionalTab => "Start on one region. Each side picks a different home.",
        ControlTipKind.RegionSelect => "Pick the region. Changing it draws a new home for each side.",
        ControlTipKind.RandomizeRegion => "Pick one of the listed regions at random, including the region already shown.",
        ControlTipKind.ObserveOnly => "Leave this checked to watch. An AI commander plays every side, including the first.",
        ControlTipKind.AddOpponent => "Add a side on the next free home.",
        ControlTipKind.StartGame => "Start the match with the choices on this screen. If the start fails, the screen stays open.",
        ControlTipKind.HideChoices => "Hide the new game choices to see more of the map.",
        ControlTipKind.ShowChoices => "Show the new game choices.",
        ControlTipKind.NewGameGrip => "Drag to move this screen. It goes back to the corner each time it opens.",
        ControlTipKind.Ready => "End this planning step and play out the orders you have queued, on the world map or in a battle. It stays unavailable while the match is over, while the opponent is still planning, or while playback is already running.",
        ControlTipKind.OrdersTab => "Show the orders queued for this turn or beat. Click the selected tab to hide the console and widen the map.",
        ControlTipKind.ReportsTab => "Show the turn reports, opponent messages, and notices from this match, newest first. Click the selected tab to hide the console and widen the map.",
        ControlTipKind.CommandersTab => "Show each commander's status, cost, and settings, the tool groups, and the AI activity log. Click the selected tab to hide the console and widen the map.",
        ControlTipKind.BuildTab => "Show every build queue you own, with production, credits and fielded units against their caps. Click the selected tab to hide the console and widen the map.",
        ControlTipKind.ForcesTab => "Show your order of battle, grouped by unit type, with each unit's hex and status. Click the selected tab to hide the console and widen the map.",
        ControlTipKind.SelectionClose => "Clear the selection. Queued orders stay.",
        ControlTipKind.SelectionGrip => "Drag to resize this panel. The size lasts until the app closes.",
        ControlTipKind.SelectionExpand => "Show the hex, its terrain, and each selected unit's orders.",
        ControlTipKind.SelectionCollapse => "Hide the details. The bar stays.",
        ControlTipKind.DismissMercenary => "Fire this mercenary. It becomes Neutral now.",
        ControlTipKind.DismissCancel => "Keep this mercenary.",
        ControlTipKind.DismissConfirm => "Fire this mercenary now. You can rehire it for the next turn.",
        ControlTipKind.MinimapCollapse => "Hide the minimap to see more of the map.",
        ControlTipKind.MinimapExpand => "Show the minimap.",
        ControlTipKind.MapModeTabsShow => "Show the map-mode buttons under the overview.",
        ControlTipKind.MapModeTabsHide => "Hide the map-mode buttons. Hiding them also closes the terrain legend.",
        ControlTipKind.MapModeWeather => "Show or hide each hex's weather icon on the world map, while the weather bonus is on.",
        ControlTipKind.MapModeTech => "Show or hide each hex's tech tier icon on the world map, while the tech bonus is on. Holding T shows them too, while the key is down.",
        ControlTipKind.MapModeControl => "Show or hide the borders that mark who controls each hex, and the home-region outlines.",
        ControlTipKind.MapModeProduction => "Show or hide production on every world hex, the way holding T does. Off shows it only on hexes you control.",
        ControlTipKind.MapLegend => "Show or hide the terrain legend.",
        ControlTipKind.SettingsButton => "Show the game options for this match. Some can be changed while you plan a turn.",
        ControlTipKind.GameMenuButton => "Open the game menu to start a new game, choose whether Ready offers tactical battles, or quit.",
        ControlTipKind.StackClose => "Close this list.",
        ControlTipKind.StackSelectAll => "Select every unit you can select in this hex and close the list.",
        ControlTipKind.StackAddAll => "Add every unit you can select in this hex. The list stays open.",
        ControlTipKind.StackSelectTab => "Show the units in this hex to select.",
        ControlTipKind.StackTransportTab => "Load and unload ships and air units in this hex.",
        ControlTipKind.SealiftSlot => "Choose a land unit to load on this ship, or (none) to empty the slot. This applies immediately, not when you press Ready, and in a battle it also cancels marches for the units you changed.",
        ControlTipKind.SealiftDebark => "Land the unit in this slot now. In a battle, that unit's march is cancelled too.",
        ControlTipKind.StackRemoveAll => "Remove every unit you can select in this hex. The list stays open.",
        ControlTipKind.StackUnitSelect => "Select only this unit and close the list. Shift toggles it and leaves the list open.",
        ControlTipKind.StackUnitUnselect => "Remove this unit from the selection and close the list. Shift toggles it and leaves the list open.",
        ControlTipKind.AirStrikeTarget => "Choose enemy units, production, airports, or seaports. Your next double-click uses that choice until you stop aiming.",
        ControlTipKind.RangedAim => "Aim a ranged attack. Turn this on, then double-click the target on the map.",
        ControlTipKind.RangedStop => "Stop aiming a ranged attack. Attacks already in the list stay there.",
        ControlTipKind.StrikeAim => "Aim an air strike. Turn this on, pick a target type in the list beside it, then double-click the target on the map.",
        ControlTipKind.StrikeStop => "Stop aiming an air strike. Strikes already in the list stay there.",
        ControlTipKind.LaunchAim => "Aim a missile launch. Turn this on, then double-click any explored hex in range. Each missile launches once.",
        ControlTipKind.LaunchStop => "Stop aiming a missile launch. Launches already in the list stay there.",
        ControlTipKind.AirDropAim => "Aim an air drop. Double-click a land hex within strike range. The carried infantry lands there, and the air unit returns to its airport.",
        ControlTipKind.AirDropStop => "Stop aiming an air drop. Drops already in the list stay there.",
        ControlTipKind.AirDropDisabled => "Air drop needs every selected air unit to be carrying infantry.",
        ControlTipKind.ChatExpand => "Show every message sent this match.",
        ControlTipKind.ChatCollapse => "Hide the message history.",
        ControlTipKind.ChatTab => "Show the messages of this side, and write to it.",
        ControlTipKind.ChatPublicTab => "Public reaches every human. AI commanders never see it.",
        ControlTipKind.ChatField => "Write to the side of the chosen tab. Press Enter to stage the message. Shift+Enter starts a new line. It is sent when the turn resolves.",
        ControlTipKind.ChatSend => "Stage this message. It is sent when the turn resolves.",
        ControlTipKind.ChatEdit => "Put this message back in the text field to change it.",
        ControlTipKind.ChatCancel => "Discard this message. It has not been sent.",
        ControlTipKind.ChatGrip => "Drag to resize this panel. The size lasts until the app closes.",
        ControlTipKind.ExitBattle => "Leave the battle and return to the world map. The button does nothing while a battle turn is resolving or playing back.",
        ControlTipKind.BattleResultOk => "Close this result and return to the world map. The next turn does not start until you press Ready.",
        ControlTipKind.BattleResultTimedOk => "Close this result now and return to the world map. The next turn starts then if \"Start the next turn when every commander is ready\" is checked.",
        ControlTipKind.BattleResultExit => BattleControlTips.AnnihilationExit,
        ControlTipKind.HumanExitBattle => BattleControlTips.HumanExit,
        ControlTipKind.BattleForceBar => "Sub-units each side has in this battle, counting any carried by a ship. A side that does not see every sub-unit counts only those it sees.",
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    /// <summary>Gives the sentence of a disabled placeholder.</summary>
    /// <remarks>
    /// <para>Purpose: A control that this version does not have shows this tip while disabled.</para>
    /// <para>When to use: For Help, the Build and Forces tabs, Players and the like.</para>
    /// <para>Expected outcome: "{name} is not available in this version."</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null name.</para>
    /// </remarks>
    /// <param name="name">The control's name.</param>
    public static string Unavailable(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return $"{name} is not available in this version.";
    }

    /// <summary>Gives the sentence of Add another opponent.</summary>
    /// <remarks>
    /// <para>Purpose: While the button is disabled the tip is the reason.</para>
    /// <para>When to use: Each time the new-game screen's sides change.</para>
    /// <para>Expected outcome: The reason, or the usual sentence when there is none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="blockedReason">The reason that no side can be added, or null.</param>
    public static string AddOpponent(string? blockedReason) => blockedReason ?? Text(ControlTipKind.AddOpponent);

    /// <summary>Gives the sentence of a button that aims an order.</summary>
    /// <remarks>
    /// <para>Purpose: Aim while it is off and Stop while it is on, for the three kinds.</para>
    /// <para>When to use: Each time the aim changes.</para>
    /// <para>Expected outcome: A sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind of order.</param>
    /// <param name="aiming">Whether it is aimed now.</param>
    public static string Aim(AimTipKind kind, bool aiming) => (kind, aiming) switch
    {
        (AimTipKind.Strike, true) => Text(ControlTipKind.StrikeStop),
        (AimTipKind.Strike, false) => Text(ControlTipKind.StrikeAim),
        (AimTipKind.Launch, true) => Text(ControlTipKind.LaunchStop),
        (AimTipKind.Launch, false) => Text(ControlTipKind.LaunchAim),
        (AimTipKind.AirDrop, true) => Text(ControlTipKind.AirDropStop),
        (AimTipKind.AirDrop, false) => Text(ControlTipKind.AirDropAim),
        (_, true) => Text(ControlTipKind.RangedStop),
        _ => Text(ControlTipKind.RangedAim),
    };

    /// <summary>Gives the sentence of a unit's toggle in the stack list.</summary>
    /// <remarks>
    /// <para>Purpose: Select or remove, by the unit's state.</para>
    /// <para>When to use: Each time the list is drawn.</para>
    /// <para>Expected outcome: A sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="selected">Whether the unit is selected.</param>
    public static string StackUnit(bool selected) => Text(selected ? ControlTipKind.StackUnitUnselect : ControlTipKind.StackUnitSelect);

    /// <summary>Gives the sentence of a button that folds a panel.</summary>
    /// <remarks>
    /// <para>Purpose: Show or hide, by the panel's state.</para>
    /// <para>When to use: Each time the panel folds or opens.</para>
    /// <para>Expected outcome: A sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="expanded">Whether the new-game choices show.</param>
    public static string NewGameFold(bool expanded) => Text(expanded ? ControlTipKind.HideChoices : ControlTipKind.ShowChoices);
}
