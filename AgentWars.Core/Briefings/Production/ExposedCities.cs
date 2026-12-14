using AgentWars.Core.Geometry;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Briefings.Production;

/// <summary>Finds the seat's cities that an enemy is near.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>listExposedCityHexes</c>: a controlled city is exposed when a unit or a last-known contact of an active enemy is within four hexes.</para>
/// <para>When to use: By the production briefing, for the Exposed column and the fortification rule.</para>
/// <para>Expected outcome: The set of exposed hexes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ExposedCities
{
    /// <summary>Lists the exposed city hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Counts the visible units and the contacts of the seat, both from sides that are still in the match, using the hop distance with a path fallback.</para>
    /// <para>When to use: By the production briefing.</para>
    /// <para>Expected outcome: The exposed hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    public static HashSet<HexCell> For(CommanderView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        SeatId seat = view.Seat;
        HashSet<SeatId> active = [.. view.State.Seats.Where(other => other.Id != seat && other.IsActive).Select(other => other.Id)];
        HashSet<HexCell> threats =
        [
            .. view.Units.Where(unit => unit.Owner.Seat is { } owner && active.Contains(owner)).Select(unit => unit.Cell),
            .. view.Contacts.Where(contact => contact.Owner.Seat is { } owner && active.Contains(owner)).Select(contact => contact.Cell),
        ];
        Owner own = Owner.Of(seat);
        HashSet<HexCell> exposed = [];
        foreach ((HexCell cell, Owner controller) in view.State.Control)
        {
            if (controller != own || view.State.Infrastructure.GetValueOrDefault(cell).UrbanCells <= 0)
            {
                continue;
            }

            if (threats.Any(threat => HexRange.Distance(cell, threat) is { } distance && distance <= ProductionExposure.ExposedRadius))
            {
                exposed.Add(cell);
            }
        }

        return exposed;
    }
}
