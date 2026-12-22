using AgentWars.Core.State;

namespace AgentWars.Core.Battles;

/// <summary>The two sides of a battle.</summary>
/// <remarks>
/// <para>Purpose: Keeps the owners of the two parties and the shape that tells how they play. In the reference's human battle the snapshot has an opposing party only, and the human is understood. Here the human seat is named, in <see cref="Lead"/>.</para>
/// <para>When to use: In <see cref="Battle.Parties"/>, and wherever the beat runner needs to tell the two sides.</para>
/// <para>Expected outcome: Two different owners.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Lead">The human seat of a battle with a human, or the lead party of a two-party battle.</param>
/// <param name="Opposing">The other owner.</param>
/// <param name="Shape">How the parties are arranged.</param>
public sealed record BattleParties(Owner Lead, Owner Opposing, BattleShape Shape)
{
    /// <summary>Works out the parties of a battle from the owners that stand in its hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ported from the reference's <c>tacticalBattlePartiesForOwners</c>. A battle needs exactly two owners. When one is a human seat, that seat leads and the other opposes. Otherwise Neutral may not take part, and the seat that comes first in the match's seat order leads. Two human seats are ordered the same way as two AI seats.</para>
    /// <para>When to use: When a battle is placed, and when the strategic phase checks whether a hex can be fought over.</para>
    /// <para>Expected outcome: The parties, or null when the hex is not contested by exactly two sides.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match, which tells the seats' kinds and order.</param>
    /// <param name="owners">The distinct owners of the units in the hex.</param>
    public static BattleParties? For(MatchState state, IReadOnlyList<Owner> owners)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(owners);
        if (owners.Count != 2)
        {
            return null;
        }

        Owner first = owners[0];
        Owner second = owners[1];
        bool firstHuman = state.CountsAsHuman(first);
        bool secondHuman = state.CountsAsHuman(second);
        if (firstHuman != secondHuman)
        {
            return firstHuman ? new BattleParties(first, second, BattleShape.WithHuman) : new BattleParties(second, first, BattleShape.WithHuman);
        }

        if (first.Seat is null || second.Seat is null)
        {
            return null;
        }

        int firstOrder = OrderOf(state, first);
        int secondOrder = OrderOf(state, second);
        bool firstLeads = firstOrder < secondOrder || (firstOrder == secondOrder && first.Seat?.Number < second.Seat?.Number);
        return firstLeads ? new BattleParties(first, second, BattleShape.TwoParty) : new BattleParties(second, first, BattleShape.TwoParty);
    }

    /// <summary>Gives the place of a seat in the match's seat order.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's seat order, with 0 for an owner that has no seat.</para>
    /// <para>When to use: By <see cref="For"/> only.</para>
    /// <para>Expected outcome: The position of the seat in the list of seats, counted from 1, or 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="owner">The owner.</param>
    private static int OrderOf(MatchState state, Owner owner)
    {
        for (int index = 0; index < state.Seats.Length; index++)
        {
            if (Owner.Of(state.Seats[index].Id) == owner)
            {
                return index + 1;
            }
        }

        return 0;
    }
}
