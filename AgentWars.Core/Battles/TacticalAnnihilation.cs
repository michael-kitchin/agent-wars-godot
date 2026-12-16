using AgentWars.Core.Logging;
using AgentWars.Core.State;

namespace AgentWars.Core.Battles;

/// <summary>How a battle ends when a side has no sub-units left.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's tacticalAnnihilation. A battle with a human ends when one side is empty, and a battle of two parties ends when one of the two is.</para>
/// <para>When to use: After a beat, and when the end of a battle is decided.</para>
/// <para>Expected outcome: Pure functions of the sub-units.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TacticalAnnihilation
{
    /// <summary>The ending of a battle with a human, from the human's side.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>human_win</c>, <c>human_loss</c> and <c>mutual</c>.</para>
    /// <para>When to use: By <see cref="OfHumanBattle"/>.</para>
    /// <para>Expected outcome: Ongoing when both sides still have sub-units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public enum HumanOutcome
    {
        /// <summary>Both sides still have sub-units.</summary>
        Ongoing,

        /// <summary>Only the human's side has sub-units.</summary>
        HumanWin,

        /// <summary>The human's side has none and the others have.</summary>
        HumanLoss,

        /// <summary>No sub-unit is left.</summary>
        Mutual,
    }

    /// <summary>Tells how a battle with a human has ended, if it has.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>getTacticalAnnihilationOutcome</c>. Every sub-unit that is not the human's counts for the opponent.</para>
    /// <para>When to use: After a beat of a battle with a human.</para>
    /// <para>Expected outcome: The outcome.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owners">The owner of each sub-unit.</param>
    /// <param name="human">The human's side.</param>
    public static HumanOutcome OfHumanBattle(IEnumerable<Owner> owners, Owner human)
    {
        ArgumentNullException.ThrowIfNull(owners);
        GameLog.Trace("Reading the annihilation outcome of a battle with a human");
        int own = 0;
        int others = 0;
        foreach (Owner owner in owners)
        {
            if (owner == human)
            {
                own++;
            }
            else
            {
                others++;
            }
        }

        return (own > 0, others > 0) switch
        {
            (true, true) => HumanOutcome.Ongoing,
            (true, false) => HumanOutcome.HumanWin,
            (false, true) => HumanOutcome.HumanLoss,
            _ => HumanOutcome.Mutual,
        };
    }

    /// <summary>Tells whether a battle with a human ends for want of sub-units.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>shouldEndTacticalBattleForAnnihilation</c>.</para>
    /// <para>When to use: After a beat of a battle with a human.</para>
    /// <para>Expected outcome: True unless both sides still have sub-units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owners">The owner of each sub-unit.</param>
    /// <param name="human">The human's side.</param>
    public static bool ShouldEnd(IEnumerable<Owner> owners, Owner human) => OfHumanBattle(owners, human) != HumanOutcome.Ongoing;

    /// <summary>Tells how a battle of two parties has ended, if it has.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>getTwoPartyAnnihilationOutcome</c>. Sub-units of other owners are not counted.</para>
    /// <para>When to use: After a beat of a battle of two parties.</para>
    /// <para>Expected outcome: Null while both parties have sub-units, the party that is left, or <see cref="Mutual"/> as a pair of nulls when none is.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owners">The owner of each sub-unit.</param>
    /// <param name="first">The first party.</param>
    /// <param name="second">The second party.</param>
    public static TwoPartyOutcome? OfTwoParties(IEnumerable<Owner> owners, Owner first, Owner second)
    {
        ArgumentNullException.ThrowIfNull(owners);
        GameLog.Trace("Reading the annihilation outcome of two parties");
        int countFirst = 0;
        int countSecond = 0;
        foreach (Owner owner in owners)
        {
            if (owner == first)
            {
                countFirst++;
            }
            else if (owner == second)
            {
                countSecond++;
            }
        }

        return (countFirst > 0, countSecond > 0) switch
        {
            (true, true) => null,
            (true, false) => new TwoPartyOutcome(first),
            (false, true) => new TwoPartyOutcome(second),
            _ => TwoPartyOutcome.Mutual,
        };
    }

    /// <summary>The end of a battle of two parties.</summary>
    /// <remarks>
    /// <para>Purpose: Names the party that is left, or none when both were wiped out.</para>
    /// <para>When to use: As the result of <see cref="OfTwoParties"/>.</para>
    /// <para>Expected outcome: A survivor, or the mutual outcome.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Survivor">The party left, or null when both were wiped out.</param>
    public readonly record struct TwoPartyOutcome(Owner? Survivor)
    {
        /// <summary>Both parties were wiped out.</summary>
        /// <remarks>
        /// <para>Purpose: The reference's <c>mutual</c>.</para>
        /// <para>When to use: To compare or build the outcome with no survivor.</para>
        /// <para>Expected outcome: An outcome with no survivor.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public static TwoPartyOutcome Mutual => new(null);

        /// <summary>Tells whether both parties were wiped out.</summary>
        /// <remarks>
        /// <para>Purpose: Reads the outcome without comparing.</para>
        /// <para>When to use: When the end reason is chosen.</para>
        /// <para>Expected outcome: True when there is no survivor.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public bool IsMutual => Survivor is null;
    }
}
