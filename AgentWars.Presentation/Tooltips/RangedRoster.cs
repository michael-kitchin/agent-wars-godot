using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Reports;

namespace AgentWars.Presentation.Tooltips;

/// <summary>Lists the opponents on a ranged target.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>buildRangedTargetRosterLines</c> and the text of <c>buildRangedTargetRosterHtml</c>. Each opponent seat gets one line with its bold name and colon, then its units.</para>
/// <para>When to use: After the odds have chosen which defenders count.</para>
/// <para>Expected outcome: One line per opponent seat, in seat order. The viewer's own units and Neutral's are left off.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class RangedRoster
{
    /// <summary>Builds the lines.</summary>
    /// <remarks>
    /// <para>Purpose: Units sort by type, then name, then ID, and a type of more than three units collapses to one token.</para>
    /// <para>When to use: Under a legal ranged aim.</para>
    /// <para>Expected outcome: The lines. A seat with no counted unit has none.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null list.</para>
    /// </remarks>
    /// <param name="defenders">The counted defenders.</param>
    /// <param name="seats">The seats of the match, in seat order.</param>
    /// <param name="viewer">The seat that plans, whose own units are left off.</param>
    public static ImmutableArray<ImmutableArray<TipRun>> Lines(IEnumerable<RosterUnit> defenders, IEnumerable<RosterSeat> seats, SeatId viewer)
    {
        ArgumentNullException.ThrowIfNull(defenders);
        ArgumentNullException.ThrowIfNull(seats);
        ImmutableArray<RosterUnit> counted = [.. defenders];
        ImmutableArray<ImmutableArray<TipRun>>.Builder lines = ImmutableArray.CreateBuilder<ImmutableArray<TipRun>>();
        foreach (RosterSeat seat in seats.Where(candidate => candidate.Id != viewer))
        {
            ImmutableArray<RosterUnit> units =
            [
                .. counted
                    .Where(unit => unit.Owner.Seat == seat.Id)
                    .OrderBy(unit => LossEntries.Rank(unit.Unit.Type))
                    .ThenBy(unit => unit.Unit.Name, StringComparer.InvariantCultureIgnoreCase)
                    .ThenBy(unit => unit.Unit.Name, StringComparer.Ordinal)
                    .ThenBy(unit => unit.Unit.Id, StringComparer.Ordinal),
            ];
            if (units.IsEmpty)
            {
                continue;
            }

            lines.Add(Line(seat, units));
        }

        return lines.ToImmutable();
    }

    /// <summary>Builds the line of one opponent.</summary>
    /// <remarks>
    /// <para>Purpose: Named units come first with their origin flag, and the collapsed types follow.</para>
    /// <para>When to use: By <see cref="Lines"/>.</para>
    /// <para>Expected outcome: The bold name, then the tokens separated by commas.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="units">The seat's counted units, in order.</param>
    private static ImmutableArray<TipRun> Line(RosterSeat seat, ImmutableArray<RosterUnit> units)
    {
        LossEntrySplit split = LossEntries.Split(units.Select(unit => unit.Unit));
        ImmutableArray<TipRun>.Builder runs = ImmutableArray.CreateBuilder<TipRun>();
        runs.Add(new TipRun(seat.Name + ":", TipRunStyle.Bold, Seat: seat.Id));
        bool first = true;
        foreach (LossUnit named in split.Named)
        {
            string? origin = units.First(unit => ReferenceEquals(unit.Unit, named)).OriginCode;
            runs.Add(new TipRun(first ? " " : ", "));
            runs.Add(new TipRun(named.Name, FlagCode: origin));
            first = false;
        }

        foreach (LossGroup group in split.Groups)
        {
            runs.Add(new TipRun(first ? " " : ", "));
            runs.Add(new TipRun(group.Text, Icon: TipIcons.ForType(group.Type)));
            first = false;
        }

        return runs.ToImmutable();
    }
}
