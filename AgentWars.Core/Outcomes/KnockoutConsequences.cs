using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Memories;
using AgentWars.Core.Operations;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Outcomes;

/// <summary>What a knockout does to the match.</summary>
/// <remarks>
/// <para>Purpose: Every hex the seat controls becomes Neutral and loses its production. Every unit it owns becomes Neutral through <see cref="UnitTransfer"/>, keeping its ID, origin and hex, and gets a defend or hold fire order dated with the turn that just ended. The seat's credits, hire orders, intel and standing orders are removed. A hex with no controller stays that way. Every commander's note about agreements that were not recorded is cleared, and then the limits on agreements are enforced once on the turn that is ending, so agreements the smaller match no longer allows end. The caller marks every knocked-out seat before it applies the first knockout, so each enforcement sees all of them gone. The reference also clears AI memory, which the port does through the commander's memory.</para>
/// <para>When to use: By <c>TurnLifecycle.FinishTurn</c>.</para>
/// <para>Expected outcome: A new state.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class KnockoutConsequences
{
    /// <summary>Applies the consequences of one knockout.</summary>
    /// <remarks>
    /// <para>Purpose: Turns the seat's hexes and units Neutral, clears the limit notes, and ends the agreements that the smaller match no longer allows.</para>
    /// <para>When to use: Once for each knocked-out seat.</para>
    /// <para>Expected outcome: The new state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The knocked-out seat.</param>
    public static MatchState Apply(MatchState state, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Applying the knockout of {0}", seat);
        Owner owner = Owner.Of(seat);
        HashSet<HexCell> held = [.. state.Control.Where(pair => pair.Value == owner).Select(pair => pair.Key)];
        MatchState cleared = state with
        {
            Control = state.Control.ToImmutableSortedDictionary(pair => pair.Key, pair => pair.Value == owner ? Owner.Neutral : pair.Value),
            Production = state.Production.RemoveRange(held),
            StandingOrders = state.StandingOrders.RemoveRange(state.StandingOrders.Where(pair => pair.Value.Owner == owner).Select(pair => pair.Key)),
        };
        cleared = cleared.WithSeat(seat, own => own with { Credits = 0, HireOrders = [], Intel = SeatIntel.Empty });
        cleared = cleared with { Seats = [.. cleared.Seats.Select(candidate => candidate.Id == seat ? candidate with { Memory = Forgotten(candidate.Memory) } : candidate.Memory.Spares(seat) ? candidate with { Memory = candidate.Memory with { SparedSides = [.. candidate.Memory.SparedSides.Where(spared => spared.Side != seat)] } } : candidate)] };
        cleared = cleared with { Diplomacy = AgreementLimitNotes.Clear(cleared.Diplomacy) };
        cleared = UnitTransfer.ToNeutral(cleared, state.Units.Where(unit => unit.Owner == owner).Select(unit => unit.Id));
        return AgreementEnforcement.Enforce(cleared, AgreementEnforcementCause.Knockout, state.TurnNumber).State;
    }

    /// <summary>Clears what a fallen seat's commander remembers.</summary>
    /// <remarks>
    /// <para>Purpose: Follows the reference's knockout, which deletes the seat's notes, callbacks, combat and loss events, new contacts, operations, offer, event turn, note, posture and spared sides, and keeps its turn notes, broadcasts, campaign, last consultation turn and plan picks.</para>
    /// <para>When to use: By <see cref="Apply"/> for the seat that fell.</para>
    /// <para>Expected outcome: The memory with the cleared parts empty and the kept parts as they were.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="memory">The memory of the fallen seat.</param>
    private static CommanderMemory Forgotten(CommanderMemory memory) => memory with
    {
        Entries = [],
        Callbacks = [],
        CombatSinceConsultation = [],
        LossEvents = [],
        NewContacts = [],
        Operations = [],
        OperationOffer = OperationOffer.Empty,
        OperationEventTurn = null,
        OperationNote = null,
        Posture = null,
        SparedSides = [],
    };
}
