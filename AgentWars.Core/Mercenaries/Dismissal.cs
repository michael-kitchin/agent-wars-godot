using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Mercenaries;

/// <summary>The result of dismissing a mercenary.</summary>
/// <remarks>
/// <para>Purpose: Carries the new state, or the unchanged state and a refusal.</para>
/// <para>When to use: As the result of <see cref="Dismissal.Dismiss"/>.</para>
/// <para>Expected outcome: A refusal of null means the unit is Neutral now.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="State">The state after the dismissal.</param>
/// <param name="Refusal">Why nothing changed, or null.</param>
/// <param name="Units">The units that became Neutral.</param>
public sealed record DismissResult(MatchState State, string? Refusal, ImmutableArray<UnitId> Units);

/// <summary>Dismisses a mercenary during planning.</summary>
/// <remarks>
/// <para>Purpose: Turns one of the seat's mercenaries Neutral at once, so that it can be rehired. A carrier goes with its cargo, and cargo cannot be dismissed on its own.</para>
/// <para>When to use: When a seat fires a mercenary.</para>
/// <para>Expected outcome: A <see cref="DismissResult"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class Dismissal
{
    /// <summary>Refusal outside planning.</summary>
    /// <remarks>
    /// <para>Purpose: Dismissal is a planning action.</para>
    /// <para>When to use: When the phase is not planning.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal const string NotPlanning = "Mercenaries can only be dismissed during planning.";

    /// <summary>Refusal for a seat that is out.</summary>
    /// <remarks>
    /// <para>Purpose: Only a seat in the match may dismiss.</para>
    /// <para>When to use: When the seat is knocked out.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal const string NotActive = "Only a side still in the match can dismiss a mercenary.";

    /// <summary>Refusal for a unit that is not the seat's.</summary>
    /// <remarks>
    /// <para>Purpose: One text for a missing unit and another owner's unit, so that a hidden unit is not revealed. The reference has a second text for another owner's unit.</para>
    /// <para>When to use: When the seat owns no such unit.</para>
    /// <para>Expected outcome: The reference's text for a missing unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal const string Missing = "That unit is no longer on the map.";

    /// <summary>Refusal for a unit that is not a mercenary.</summary>
    /// <remarks>
    /// <para>Purpose: Only mercenaries can be fired.</para>
    /// <para>When to use: When the unit is not a mercenary.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal const string NotMercenary = "Only a mercenary can be dismissed.";

    /// <summary>The refusal for a mercenary that is aboard a ship or an air unit.</summary>
    /// <remarks>
    /// <para>Purpose: A passenger leaves with its carrier or not at all.</para>
    /// <para>When to use: By <see cref="Dismiss"/>.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal const string Aboard = "A mercenary aboard a ship cannot be dismissed.";

    /// <summary>Refusal for a dismissal that would knock the seat out.</summary>
    /// <remarks>
    /// <para>Purpose: Protects the seat from firing itself out.</para>
    /// <para>When to use: When <see cref="FireRisk.WouldKnockOut"/> is true.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal const string Knockout = "Firing this mercenary would let Neutral take enough of your home or cities to knock you out.";

    /// <summary>Dismisses a mercenary.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the phase, the seat, the unit and the fire risk in the reference's order, then turns the unit Neutral.</para>
    /// <para>When to use: When a seat asks to fire a mercenary.</para>
    /// <para>Expected outcome: The result.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat that dismisses.</param>
    /// <param name="unit">The unit to fire.</param>
    public static DismissResult Dismiss(GameMap map, MatchState state, SeatId seat, UnitId unit)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("{0} dismisses {1}", seat, unit);
        if (state.Phase != MatchPhase.Planning)
        {
            return Refused(state, NotPlanning);
        }

        if (state.Seats.FirstOrDefault(candidate => candidate.Id == seat) is not { IsActive: true })
        {
            return Refused(state, NotActive);
        }

        MatchUnit? found = state.Units.FirstOrDefault(candidate => candidate.Id == unit && candidate.Owner == Owner.Of(seat));
        if (found is null)
        {
            return Refused(state, Missing);
        }

        if (!found.IsMercenary)
        {
            return Refused(state, NotMercenary);
        }

        if (found.Carrier is not null)
        {
            return Refused(state, Aboard);
        }

        if (FireRisk.WouldKnockOut(map, state, seat, found.Cell))
        {
            return Refused(state, Knockout);
        }

        ImmutableArray<UnitId> units = [unit, .. Cargo.Passengers(state, unit).Select(passenger => passenger.Id).OrderBy(id => id.ToString(), StringComparer.Ordinal)];
        return new DismissResult(UnitTransfer.ToNeutral(state, units), null, units);
    }

    /// <summary>Builds a refusal.</summary>
    /// <remarks>
    /// <para>Purpose: Returns the state as it was.</para>
    /// <para>When to use: By the checks above.</para>
    /// <para>Expected outcome: A result with a refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The unchanged state.</param>
    /// <param name="reason">The refusal text.</param>
    private static DismissResult Refused(MatchState state, string reason) => new(state, reason, []);
}
