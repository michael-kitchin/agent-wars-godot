namespace AgentWars.Core.Consultations;

/// <summary>What the after-beat evaluation decided for one seat.</summary>
/// <remarks>
/// <para>Purpose: Names the reference's skips of <c>afterTacticalBeatResolution</c> in the order it tests them, with the one outcome that consults.</para>
/// <para>When to use: In <see cref="BattleConsultDecision.Status"/>.</para>
/// <para>Expected outcome: One of the values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum BattleConsultStatus
{
    /// <summary>The seat is consulted, apart from an unread message, which the loop adds.</summary>
    /// <remarks>
    /// <para>Purpose: A mandatory reason, a subscription, an idle seat or an enemy that acted called for it.</para>
    /// <para>When to use: When the policy asks.</para>
    /// <para>Expected outcome: The loop speaks in the talk round and then asks the model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Consult,

    /// <summary>The battle between two sides has ended already.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing is asked of a battle that is over. The reference gives no absence reason.</para>
    /// <para>When to use: When the battle carries an end reason.</para>
    /// <para>Expected outcome: No consultation, and no plan is attached.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    BattleEnded,

    /// <summary>No model leads the seat.</summary>
    /// <remarks>
    /// <para>Purpose: A seat with no model or no key is never asked. The reference reports <c>consult_failed</c>.</para>
    /// <para>When to use: When the caller says the seat has no model and key.</para>
    /// <para>Expected outcome: No consultation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    NoModel,

    /// <summary>One side has no sub-unit left.</summary>
    /// <remarks>
    /// <para>Purpose: The battle is over by the roster. The reference reports <c>no_units_in_battle</c>.</para>
    /// <para>When to use: When the roster is a win, a loss or a mutual wipe-out.</para>
    /// <para>Expected outcome: No consultation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    NoUnits,

    /// <summary>The opposing party is the neutral garrison.</summary>
    /// <remarks>
    /// <para>Purpose: Neutral has no commander. The reference gives no absence reason.</para>
    /// <para>When to use: When the opposing party is not a seat.</para>
    /// <para>Expected outcome: No consultation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    NeutralParty,

    /// <summary>The asked seat does not fight in the battle.</summary>
    /// <remarks>
    /// <para>Purpose: Only the two parties are consulted. The reference gives no absence reason.</para>
    /// <para>When to use: When a battle between two sides is asked about a third seat.</para>
    /// <para>Expected outcome: No consultation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    NotInBattle,

    /// <summary>Nothing called for a consultation.</summary>
    /// <remarks>
    /// <para>Purpose: The seat acted, the enemy did nothing to see and no event fired. The reference reports <c>no_new_consult</c>.</para>
    /// <para>When to use: When the policy says no. An unread message can still call for one.</para>
    /// <para>Expected outcome: No consultation unless a message is unread.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    NoNewConsult,
}
