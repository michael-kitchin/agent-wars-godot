namespace AgentWars.Presentation.Tooltips;

/// <summary>The control tips of a battle's parts.</summary>
/// <remarks>
/// <para>Purpose: Holds the reference's sentences for Exit Battle, the result dialog's buttons, the force bar, the tactical entry marker, Fight and Ignore. They live apart from <see cref="ControlTips"/> because its kind list is already long.</para>
/// <para>When to use: When a control of the battle screen, the battles list or a battle marker sets its tip.</para>
/// <para>Expected outcome: Constants, word for word from the reference's <c>controlTooltipText.ts</c> unless a constant says otherwise.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleControlTips
{
    /// <summary>The tip of the header's Exit Battle for a party.</summary>
    /// <remarks>
    /// <para>Purpose: Says world-map orders return and the button does nothing while a beat resolves or plays.</para>
    /// <para>When to use: On the header's Exit button when this client fights the battle.</para>
    /// <para>Expected outcome: The reference's sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string HumanExit = "Leave the battle, bring back your world-map orders, and play that turn. The button does nothing while a battle turn is resolving or playing back.";

    /// <summary>The tip of the result dialog's Exit Battle button.</summary>
    /// <remarks>
    /// <para>Purpose: Says the world-map turn plays as it does when leaving during the fight.</para>
    /// <para>When to use: On the dialog that follows a wipe-out.</para>
    /// <para>Expected outcome: The reference's sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string AnnihilationExit = "Close this result and leave the battle. The world-map turn then plays, as it does when you exit during the fight.";

    /// <summary>The tip of the header's Exit Battle for an observer.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's sentence without its words on world-map orders, which an observer has none of.</para>
    /// <para>When to use: On the header's Exit button when this client does not fight the battle.</para>
    /// <para>Expected outcome: One sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string ObserverExit = "Leave the battle and return to the world map. The button does nothing while a battle turn is resolving or playing back.";

    /// <summary>The tip of the Ok button of a result that waits for a click.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's own sentence.</para>
    /// <para>When to use: On the result dialog of a battle between AI sides.</para>
    /// <para>Expected outcome: One sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string ResultOk = "Close this result and return to the world map. The next turn does not start until you press Ready.";

    /// <summary>The tip of the Ok button of a timed result.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's own sentence.</para>
    /// <para>When to use: On the result dialog of a battle between AI sides, when a timer also closes it.</para>
    /// <para>Expected outcome: One sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string ResultTimedOk = "Close this result now and return to the world map. The next turn starts then if \"Start the next turn when every commander is ready\" is checked.";

    /// <summary>The tip of the battle header's force bar.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's sentence with its claim about fog of war left out, because a side with fog counts only the sub-units that it sees.</para>
    /// <para>When to use: On the force bar.</para>
    /// <para>Expected outcome: One sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string ForceBar = "Sub-units each side has in this battle, counting any carried by a ship. A side that does not see every sub-unit counts only those it sees.";

    /// <summary>The tip of a battle marker on the map.</summary>
    /// <remarks>
    /// <para>Purpose: Says the click starts or resumes the battle and when it does nothing.</para>
    /// <para>When to use: On each tactical entry marker.</para>
    /// <para>Expected outcome: The reference's sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string TacticalEntry = "Click to start or resume the battle in this hex. That also stops world-map playback, and the click does nothing while you are aiming an order.";

    /// <summary>The tip of the Fight button.</summary>
    /// <remarks>
    /// <para>Purpose: Says a row must be selected first.</para>
    /// <para>When to use: On the battles list's Fight button.</para>
    /// <para>Expected outcome: The reference's sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Fight = "Fight the row you selected as a battle, after the rest of this turn resolves. Select a row first; until you do, Fight does nothing.";

    /// <summary>The tip of the Ignore button.</summary>
    /// <remarks>
    /// <para>Purpose: Says Escape and a click on the dimmed area do the same.</para>
    /// <para>When to use: On the battles list's Ignore button.</para>
    /// <para>Expected outcome: The reference's sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Ignore = "Skip every melee this turn and continue. Press Escape, or click the dimmed area around this list, to do the same.";
}
