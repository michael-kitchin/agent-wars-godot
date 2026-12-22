using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Mercenaries;

/// <summary>Names a seat as the reference does in seed text.</summary>
/// <remarks>
/// <para>Purpose: The reference's desertion seed names its seats human, opponent, opponent2 and so on. The first human is <c>human</c>, AI seats are numbered in seat order, and further humans are <c>human2</c>, <c>human3</c>, which the reference has no case for.</para>
/// <para>When to use: When building the seed text of a desertion draw. This is one of the two places where a rule may look at a seat's kind.</para>
/// <para>Expected outcome: The same text for the same seat of the same match.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ReferenceSeatText
{
    /// <summary>Gives the reference's text for a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Counts the seats of the same kind up to and including this one. A seat that the stand-in plays counts as human, so that the seed of a draw does not change when the player drops and returns.</para>
    /// <para>When to use: When building a desertion seed.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: <see cref="ArgumentException"/> when the seat is not in the list.</para>
    /// </remarks>
    /// <param name="seats">The seats in seat order.</param>
    /// <param name="seat">The seat.</param>
    public static string Of(ImmutableArray<MatchSeat> seats, SeatId seat)
    {
        GameLog.Trace("Naming {0} for seed text", seat);
        MatchSeat found = seats.FirstOrDefault(candidate => candidate.Id == seat) ?? throw new ArgumentException("The seat is not in the match.", nameof(seat));
        int number = seats.TakeWhile(candidate => candidate.Id != seat).Count(candidate => candidate.CountsAsHuman == found.CountsAsHuman) + 1;
        string name = found.CountsAsHuman ? "human" : "opponent";
        return number == 1 ? name : name + number.ToString(CultureInfo.InvariantCulture);
    }
}
