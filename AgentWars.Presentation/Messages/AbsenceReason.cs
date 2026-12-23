namespace AgentWars.Presentation.Messages;

/// <summary>Why a commander's tab has no words.</summary>
/// <remarks>
/// <para>Purpose: Electron's message window can say why an opponent was not consulted, so a silent tab is not a mystery.</para>
/// <para>When to use: In <see cref="AbsenceText"/> and in the tabs of the message window.</para>
/// <para>Expected outcome: One value for each reason the port can give.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum AbsenceReason
{
    /// <summary>The commander is out of the match.</summary>
    /// <remarks>
    /// <para>Purpose: The tab says when.</para>
    /// <para>When to use: When the seat is knocked out.</para>
    /// <para>Expected outcome: Reads `Knocked out on turn N.`</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    KnockedOut,

    /// <summary>No commander model is set.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that was meant to have a model has none.</para>
    /// <para>When to use: When the host reports that.</para>
    /// <para>Expected outcome: Reads `No commander model is set.`</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    NoModel,

    /// <summary>The commander did not reply in time.</summary>
    /// <remarks>
    /// <para>Purpose: Its standing orders ran instead.</para>
    /// <para>When to use: When the host reports a time-out.</para>
    /// <para>Expected outcome: Reads `No reply in time on turn N, so its standing orders ran instead.`</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    TimedOut,

    /// <summary>No new consult was needed.</summary>
    /// <remarks>
    /// <para>Purpose: Under event-driven consultation a quiet turn asks nobody.</para>
    /// <para>When to use: When the host reports standing orders.</para>
    /// <para>Expected outcome: Reads `No new consult was required, so its standing orders still apply.`</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    NoNewConsult,

    /// <summary>The commander is not a party of the battle on screen.</summary>
    /// <remarks>
    /// <para>Purpose: The other commanders were not asked for a battle plan.</para>
    /// <para>When to use: While a battle is on screen and the seat is not one of its parties.</para>
    /// <para>Expected outcome: Reads `Not in this battle.`</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    NotInBattle,

    /// <summary>The commander has no units left in the battle.</summary>
    /// <remarks>
    /// <para>Purpose: A party with nothing left on the field is not asked for orders.</para>
    /// <para>When to use: When the host reports that.</para>
    /// <para>Expected outcome: Reads `No units left in this battle.`</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    NoUnitsInBattle,

    /// <summary>The consult failed.</summary>
    /// <remarks>
    /// <para>Purpose: A model call ended in an error.</para>
    /// <para>When to use: When the host reports that.</para>
    /// <para>Expected outcome: Reads `The consult failed.`</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    ConsultFailed,
}
