using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Campaigns;

/// <summary>Applies a posture that a commander named in its reply.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>postureChoice.ts</c>. A posture holds for <see cref="Postures.MinHoldTurns"/> turns before it can change.</para>
/// <para>When to use: When a reply carries a <c>posture</c>.</para>
/// <para>Expected outcome: The state with the posture stored, or the reason it was dropped.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PostureChoice
{
    /// <summary>Applies a posture.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>applyPostureChoice</c>. The same posture as stored keeps its turn. A different one is dropped until the hold ends. A seat with no stored posture may set one at once, overland included.</para>
    /// <para>When to use: When a reply names a posture.</para>
    /// <para>Expected outcome: The result.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The commander's seat.</param>
    /// <param name="posture">The posture the reply names.</param>
    public static ReplyChoiceResult Apply(MatchState state, SeatId seat, Posture posture)
    {
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Applying the posture {0} for {1}", posture, seat);
        StoredPosture? stored = state.Seats.First(candidate => candidate.Id == seat).Memory.Posture;
        Posture current = stored?.Posture ?? Postures.Default;
        if (stored is not null && stored.Posture == posture)
        {
            return ReplyChoiceResult.Kept(state);
        }

        if (stored is not null && state.TurnNumber - stored.SinceTurn < Postures.MinHoldTurns)
        {
            return ReplyChoiceResult.Dropped(state, $"posture dropped: you set {Postures.Name(current)} on turn {stored.SinceTurn} and may change it from turn {stored.SinceTurn + Postures.MinHoldTurns}.");
        }

        return ReplyChoiceResult.Kept(state.WithSeat(seat, own => own with { Memory = own.Memory with { Posture = new StoredPosture(posture, state.TurnNumber) } }));
    }

    /// <summary>Applies the posture of a reply, if it names one.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>applyReplyPosture</c>.</para>
    /// <para>When to use: When a reply is applied.</para>
    /// <para>Expected outcome: The result of <see cref="Apply"/>, or the state with no drop reason when the reply names no posture.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The commander's seat.</param>
    /// <param name="posture">The posture the reply names, or null.</param>
    public static ReplyChoiceResult ApplyReply(MatchState state, SeatId seat, Posture? posture) =>
        posture is { } named ? Apply(state, seat, named) : ReplyChoiceResult.Kept(state);
}
