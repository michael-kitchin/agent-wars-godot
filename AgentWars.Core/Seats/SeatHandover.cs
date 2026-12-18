using AgentWars.Core.Battles;
using AgentWars.Core.Logging;
using AgentWars.Core.State;

namespace AgentWars.Core.Seats;

/// <summary>Hands a seat from a person to an AI commander, and back.</summary>
/// <remarks>
/// <para>Purpose: A match that is loaded, or that waits for its players, can go on with one side's person replaced by an AI commander, and a side that an AI played in the meantime can be given back to a person.</para>
/// <para>When to use: By <see cref="LoadedStates.Prepare"/> and by the host when it hands a seat over while the match waits.</para>
/// <para>Expected outcome: The side's code, units, orders, builds, credits, tally, sent messages and agreement records stay. An open battle goes on with the parties that the new kinds give.</para>
/// <para>Exceptions: <see cref="ArgumentException"/> for a seat that may not be named.</para>
/// </remarks>
public static class SeatHandover
{
    /// <summary>Hands an active human seat to an AI commander.</summary>
    /// <remarks>
    /// <para>Purpose: The side goes on under a scripted commander with the balanced doctrine, and the person's nickname is kept for a later hand back.</para>
    /// <para>When to use: When a person leaves a seat for good, or does not return to a loaded match.</para>
    /// <para>Expected outcome: The seat is an AI seat with no nickname (so it shows its home's name), a balanced doctrine, no commander (scripted) and no unsent drafts, and its former nickname is in <see cref="MatchSeat.FormerPlayer"/>.</para>
    /// <para>Exceptions: <see cref="ArgumentException"/> when the seat is not in the match, is not a human seat or is knocked out.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="seat">The seat to hand over.</param>
    public static MatchState ToAi(MatchState state, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(state);
        MatchSeat row = state.Seats.FirstOrDefault(candidate => candidate.Id == seat)
            ?? throw new ArgumentException("The seat is not in the match.", nameof(seat));
        if (row.Kind != SeatKind.Human || !row.IsActive)
        {
            throw new ArgumentException("Only an active human seat can be handed to an AI commander.", nameof(seat));
        }

        GameLog.Debug("Handing {0} to an AI commander", seat);
        MatchState changed = state.WithSeat(seat, own => own with
        {
            Kind = SeatKind.Ai,
            Nickname = null,
            FormerPlayer = new FormerPlayer(own.Nickname),
            Doctrine = new SeatDoctrine(DoctrineChoice.Balanced, Doctrine.Balanced),
            Commander = null,
        });
        changed = changed with { Diplomacy = changed.Diplomacy with { Drafts = [.. changed.Diplomacy.Drafts.Where(draft => draft.From != seat)] } };
        return BattleHandover.Apply(changed);
    }

    /// <summary>Gives an AI seat that a person played back to a person.</summary>
    /// <remarks>
    /// <para>Purpose: A person comes back to the side they played, with its units, orders and credits as the AI left them.</para>
    /// <para>When to use: Only when a match is loaded.</para>
    /// <para>Expected outcome: The seat is a human seat with its former nickname, no doctrine and no commander. Its callbacks, spared sides, planned attacks and battle notes are cleared, so that no AI promise holds a person's fire.</para>
    /// <para>Exceptions: <see cref="ArgumentException"/> when the seat is not in the match, is not an AI seat that a person played before, or is knocked out.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="seat">The seat to give back.</param>
    public static MatchState ToHuman(MatchState state, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(state);
        MatchSeat row = state.Seats.FirstOrDefault(candidate => candidate.Id == seat)
            ?? throw new ArgumentException("The seat is not in the match.", nameof(seat));
        if (row.Kind != SeatKind.Ai || row.FormerPlayer is null || !row.IsActive)
        {
            throw new ArgumentException("Only an active AI seat that a person played before can be given back.", nameof(seat));
        }

        GameLog.Debug("Giving {0} back to a person", seat);
        MatchState changed = state.WithSeat(seat, own => own with
        {
            Kind = SeatKind.Human,
            Nickname = own.FormerPlayer?.Nickname,
            FormerPlayer = null,
            Doctrine = null,
            Commander = null,
            BattleNotes = [],
            Memory = own.Memory with { Callbacks = [], SparedSides = [], PlannedAttacks = [] },
        });
        return BattleHandover.Apply(changed);
    }
}
