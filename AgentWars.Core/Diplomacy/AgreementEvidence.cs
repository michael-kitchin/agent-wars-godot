using System.Collections.Immutable;
using AgentWars.Core.Briefings.Notes;
using AgentWars.Core.Losses;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Diplomacy;

/// <summary>The evidence of how a partner has treated a commander since an agreement began.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>formatSideAgreementEvidence</c>: the game counts losses from the turn notes, and the line says so without a claim by any side.</para>
/// <para>When to use: When an open agreement is shown to its commander.</para>
/// <para>Expected outcome: One line of text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AgreementEvidence
{
    /// <summary>The line for a window with no resolved turn.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>NO_RESOLVED_TURN_TEXT</c>.</para>
    /// <para>When to use: When no turn has resolved since the start.</para>
    /// <para>Expected outcome: The fixed text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NoResolvedTurn = "No turn has resolved since this agreement began.";

    /// <summary>Formats the evidence for one agreement.</summary>
    /// <remarks>
    /// <para>Purpose: Counts the turns from the start turn on and writes the record of the partner.</para>
    /// <para>When to use: When a view of an open agreement is built.</para>
    /// <para>Expected outcome: The record line, or the fixed text when there is no turn or no record.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The commander.</param>
    /// <param name="counterpart">The partner.</param>
    /// <param name="startTurn">The first turn of the agreement.</param>
    /// <param name="turns">The turns of the commander's record.</param>
    public static string Format(MatchSeat seat, MatchSeat counterpart, int startTurn, IReadOnlyList<CombatRecordTurn> turns)
    {
        ArgumentNullException.ThrowIfNull(seat);
        ArgumentNullException.ThrowIfNull(counterpart);
        ArgumentNullException.ThrowIfNull(turns);
        CombatRecordTurn[] since = [.. turns.Where(turn => turn.TurnNumber >= startTurn)];
        SideCombatRecordSet? set = since.Length > 0 ? SideCombatRecords.Build(Owner.Of(seat.Id), [Owner.Of(counterpart.Id)], since) : null;
        SideCombatRecord? record = set?.Records.FirstOrDefault(entry => entry.Side == Owner.Of(counterpart.Id));
        return set is null || record is null ? NoResolvedTurn : SideRecordsSection.Text(record, counterpart.Code.ToString(), set.FirstTurn, set.LastTurn);
    }
}
