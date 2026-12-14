using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Text;

namespace AgentWars.Core.Briefings.Notes;

/// <summary>Names and orders the sides in the loss lines of the briefing.</summary>
/// <remarks>
/// <para>Purpose: Holds what <c>recentTurnLossLines.ts</c> reads from its input: the side that reads, the seat order, the home names and the hex codes.</para>
/// <para>When to use: Built once for each Recent Turn Notes section.</para>
/// <para>Expected outcome: Labels and ranks that give the same order as the reference.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Own">The side that reads.</param>
/// <param name="Seats">The seats in roster order.</param>
/// <param name="HexCodeFor">Gives the briefing code of a hex, or null.</param>
internal sealed record LossNaming(Owner Own, ImmutableArray<MatchSeat> Seats, Func<Geometry.HexCell, string?> HexCodeFor)
{
    /// <summary>Gives the rank of a side in the listing order.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's rankOf: seats first in roster order, then Neutral.</para>
    /// <para>When to use: By Compare.</para>
    /// <para>Expected outcome: The rank.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owner">The side.</param>
    public double Rank(Owner owner)
    {
        if (owner.Seat is not { } seat)
        {
            return Seats.Length;
        }

        for (int index = 0; index < Seats.Length; index++)
        {
            if (Seats[index].Id == seat)
            {
                return index;
            }
        }

        return Seats.Length - 0.5;
    }

    /// <summary>Gives the label of a side.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's sideLabel: you, Neutral, or the side code.</para>
    /// <para>When to use: By the loss lines.</para>
    /// <para>Expected outcome: The label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owner">The side.</param>
    public string Label(Owner owner)
    {
        if (owner == Own)
        {
            return "you";
        }

        return owner.Seat is { } seat ? Seats.First(candidate => candidate.Id == seat).Code.ToString() : "Neutral";
    }

    /// <summary>Names a side that is responsible for a loss.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's responsibleSideName: the label, then the home name in parentheses for other seats.</para>
    /// <para>When to use: By the loss lines.</para>
    /// <para>Expected outcome: The name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owner">The side.</param>
    public string ResponsibleName(Owner owner)
    {
        string label = Label(owner);
        if (owner == Own || owner.Seat is not { } seat)
        {
            return label;
        }

        string home = ShortSideName.HomeKey(Seats.First(candidate => candidate.Id == seat).Home.DisplayName);
        return home.Length > 0 ? $"{label} ({home})" : label;
    }

    /// <summary>Compares two sides.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's compareOwners: by rank, then by label in the English locale order.</para>
    /// <para>When to use: By the sorts of the loss lines.</para>
    /// <para>Expected outcome: A sign.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The first side.</param>
    /// <param name="right">The second side.</param>
    public int Compare(Owner left, Owner right)
    {
        int byRank = Rank(left).CompareTo(Rank(right));
        return byRank != 0 ? byRank : ReferenceOrder.Compare(Label(left), Label(right));
    }
}
