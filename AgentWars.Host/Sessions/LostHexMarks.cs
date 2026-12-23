using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Turns;

namespace AgentWars.Host.Sessions;

/// <summary>Names the hexes that a seat lost to another controller without a unit left on them.</summary>
/// <remarks>
/// <para>Purpose: The melee combat stage of a playback marks them, as the reference marks the hexes its human lost with no unit of theirs standing there at the end of the turn.</para>
/// <para>When to use: By <see cref="SessionBroadcast"/> when it sends the playback of a resolved turn.</para>
/// <para>Expected outcome: Hexes in hex order with no repeats. A hex that went to nobody the seat knows of is left out, because the reference marks only a loss to a named controller.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class LostHexMarks
{
    /// <summary>Picks the marked hexes from the reports of some seats.</summary>
    /// <remarks>
    /// <para>Purpose: A seated client passes its own report, and an observer of every side passes every report, which goes beyond the reference's one human.</para>
    /// <para>When to use: Once for each recipient of a playback.</para>
    /// <para>Expected outcome: The lost hexes where the reporting seat has no unit after the turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reports">The reports of the seats to count.</param>
    /// <param name="after">The state after the turn.</param>
    public static ImmutableArray<HexCell> Of(IEnumerable<TurnReport> reports, MatchState after)
    {
        ArgumentNullException.ThrowIfNull(reports);
        ArgumentNullException.ThrowIfNull(after);
        SortedSet<HexCell> marked = [];
        foreach (TurnReport report in reports)
        {
            Owner owner = Owner.Of(report.Seat);
            foreach (LostHex lost in report.Lost)
            {
                if (lost.TakenBy is not null && !after.Units.Any(unit => unit.Owner == owner && unit.Cell == lost.Cell))
                {
                    marked.Add(lost.Cell);
                }
            }
        }

        return [.. marked];
    }
}
