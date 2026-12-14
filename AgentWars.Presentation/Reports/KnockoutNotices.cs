using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;

namespace AgentWars.Presentation.Reports;

/// <summary>Writes the notice for each side that went out of the match.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>knockoutNotice.ts</c> and <c>knockoutNotices.ts</c>. A notice says who is out, why, what happens to its land and what its last units do. It is made when a seat's knockout appears in a view that the previous view did not have, so each notice comes once.</para>
/// <para>When to use: When a new view arrives.</para>
/// <para>Expected outcome: One sentence block for each newly knocked-out seat. Nothing keeps state.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class KnockoutNotices
{
    /// <summary>The order the reasons are given in.</summary>
    private static readonly SeatOutReason[] ReasonOrder = [SeatOutReason.HomeControl, SeatOutReason.NoCityHexes, SeatOutReason.HomeCitiesDestroyed];

    /// <summary>Writes the notices of seats that are out in this view and were not in the last.</summary>
    /// <remarks>
    /// <para>Purpose: Compares two views so a notice comes once.</para>
    /// <para>When to use: For each view that follows another.</para>
    /// <para>Expected outcome: A notice for each new knockout, in seat order, or none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map, for names and the control share.</param>
    /// <param name="before">The previous view, or null for the first.</param>
    /// <param name="after">The new view.</param>
    /// <param name="unitsOf">Counts the units a seat still had in the previous view.</param>
    public static ImmutableArray<string> Between(GameMap map, MatchView? before, MatchView after, Func<SeatId, int> unitsOf)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(after);
        ArgumentNullException.ThrowIfNull(unitsOf);
        if (before is null)
        {
            return [];
        }

        HashSet<SeatId> already = [.. before.Seats.Where(seat => seat.Knockout is not null).Select(seat => seat.Id)];
        return [.. after.Seats.Where(seat => seat.Knockout is not null && !already.Contains(seat.Id)).Select(seat => Notice(map, after, seat, unitsOf(seat.Id)))];
    }

    /// <summary>Writes one notice.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's sentences in its order. The viewer's own knockout reads "You are out of the match."</para>
    /// <para>When to use: By <see cref="Between"/>, and by tests.</para>
    /// <para>Expected outcome: The sentences joined with spaces.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view that shows the knockout.</param>
    /// <param name="seat">The seat that is out.</param>
    /// <param name="remainingUnits">How many units it had left.</param>
    public static string Notice(GameMap map, MatchView view, SeatSummary seat, int remainingUnits)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(seat);
        SeatKnockout knockout = seat.Knockout ?? throw new ArgumentException("The seat is not out.", nameof(seat));
        string victim = SideNames.Of(map, seat);
        List<string> sentences = [seat.Kind == SeatKind.Human ? "You are out of the match." : $"{victim} is out of the match."];
        string most = knockout.By is { } by && view.Seats.FirstOrDefault(candidate => candidate.Id == by) is { } outBy ? $", {SideNames.Of(map, outBy)} the most" : string.Empty;
        foreach (SeatOutReason reason in ReasonOrder.Where(knockout.Reasons.Contains))
        {
            sentences.Add(reason switch
            {
                SeatOutReason.HomeControl => string.Create(CultureInfo.InvariantCulture, $"Other sides and Neutral hold {Math.Round(map.Profile.HomeLossShare * 100, MidpointRounding.AwayFromZero)}% of its home's cities{most}."),
                SeatOutReason.NoCityHexes => "It holds no city hexes.",
                _ => "Its home has no cities left.",
            });
        }

        sentences.Add("Its land is now neutral and its cities stop building.");
        if (remainingUnits > 0)
        {
            sentences.Add(string.Create(CultureInfo.InvariantCulture, $"Its last {remainingUnits} units hold their hexes as neutral garrisons and fire on any unit in range."));
        }

        return string.Join(' ', sentences);
    }
}
