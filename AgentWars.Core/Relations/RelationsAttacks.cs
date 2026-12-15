using AgentWars.Core.Diplomacy;
using AgentWars.Core.Losses;
using AgentWars.Core.Memories;
using AgentWars.Core.State;

namespace AgentWars.Core.Relations;

/// <summary>Counts the attacks that a keeper made on its counterpart under an active agreement.</summary>
/// <remarks>
/// <para>Purpose: An attack is what the reference marks as a breach: a unit of the other side that the keeper destroyed by ranged fire, an air strike or a missile. Close combat cannot say who began the fight.</para>
/// <para>When to use: By <see cref="RelationsRecorder"/>, once for each agreement that was active when a turn resolved.</para>
/// <para>Expected outcome: A count from the keeper's note of the turn, which `AgreementEvidence` reads for the prompts too.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class RelationsAttacks
{
    /// <summary>Counts the units of the counterpart that the keeper destroyed by attack in one turn.</summary>
    /// <remarks>
    /// <para>Purpose: The same source as the evidence a commander reads.</para>
    /// <para>When to use: After a turn resolves.</para>
    /// <para>Expected outcome: The count, zero when the keeper has no note of the turn or destroyed none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="keeper">The commander who recorded the agreement, after the turn.</param>
    /// <param name="counterpart">The other side.</param>
    /// <param name="turn">The turn that ended.</param>
    /// <returns>The units destroyed.</returns>
    public static int Count(MatchSeat keeper, MatchSeat counterpart, int turn)
    {
        TurnNote? note = keeper.Memory.TurnNotes.IsDefault ? null : keeper.Memory.TurnNotes.FirstOrDefault(candidate => candidate.TurnNumber == turn);
        if (note?.EnemyLossJson is null)
        {
            return 0;
        }

        PlayerLossSummary losses = LossSummaryJson.Read(note.EnemyLossJson);
        Owner victim = Owner.Of(counterpart.Id);
        Owner attacker = Owner.Of(keeper.Id);
        return LossBuckets.All
            .Where(bucket => CombatRecordCategories.Of(bucket) == CombatRecordCategory.ResponsibleAttacked)
            .Sum(bucket => losses.Of(bucket).Count(unit => unit.Attribution?.Owner == victim && unit.Attribution.Responsible is { } responsible && responsible.Contains(attacker)));
    }
}
