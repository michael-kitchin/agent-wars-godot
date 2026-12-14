using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Diplomacy;

/// <summary>What the wording about messages and agreements depends on, for one seat.</summary>
/// <remarks>
/// <para>Purpose: Reads the match once, so that no two texts of a prompt can disagree about the mode, the offered kinds or the sides a seat may write to.</para>
/// <para>When to use: Build it with <see cref="For"/> at the start of a prompt, and pass it to every text that has a variant for messages.</para>
/// <para>Expected outcome: The mode, whether agreements are in play, the offered kinds and pact kinds, whether a promise to hold fire is allowed, the sides the seat may exchange messages with, and the wording of the hold fire paragraph.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TalkEnabled">Whether the talk stage is on, which is the consultation's messages setting.</param>
/// <param name="Mode">Who may write to whom.</param>
/// <param name="AgreementsEnabled">Whether agreements are in play: AI messages are on and a kind is offered.</param>
/// <param name="Kinds">The kinds of agreement that the match offers, in the reference's order.</param>
/// <param name="PactKinds">The offered kinds that stop fighting, which are empty while agreements are not in play.</param>
/// <param name="PromisesAllowed">Whether a promise to hold fire is allowed.</param>
/// <param name="Partners">The other active seats that the seat may exchange messages with, in seat order.</param>
public sealed record TalkGates(bool TalkEnabled, SideMessageMode Mode, bool AgreementsEnabled, ImmutableArray<AgreementKind> Kinds, ImmutableArray<AgreementKind> PactKinds, bool PromisesAllowed, ImmutableArray<SeatId> Partners)
{
    /// <summary>The wording of the hold fire paragraph.</summary>
    /// <remarks>
    /// <para>Purpose: The paragraph names the Messages section only while that section is shown, and speaks of promises only while they are allowed.</para>
    /// <para>When to use: By the text of the hold fire paragraph.</para>
    /// <para>Expected outcome: The section is shown while the mode is not off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HoldFireWording HoldFire => new(Mode != SideMessageMode.Off, PromisesAllowed);

    /// <summary>Tells whether the seat can write to exactly one side.</summary>
    /// <remarks>
    /// <para>Purpose: The rule text says "the one side" when there is one partner.</para>
    /// <para>When to use: By the text of the messages rule.</para>
    /// <para>Expected outcome: True in the mode of humans only with one human to write to.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool OnePartner => Mode == SideMessageMode.HumanOnly && Partners.Length == 1;

    /// <summary>Builds the gates of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: The one place where the match, the seat and the talk setting are turned into the gates.</para>
    /// <para>When to use: Once for each prompt.</para>
    /// <para>Expected outcome: The gates, with a mode of off when the talk stage is off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The commander's seat.</param>
    /// <param name="talkEnabled">Whether the talk stage is on.</param>
    public static TalkGates For(MatchState state, SeatId seat, bool talkEnabled)
    {
        ArgumentNullException.ThrowIfNull(state);
        SideMessageMode mode = DiplomacyGates.Mode(state, talkEnabled);
        ImmutableArray<AgreementKind> kinds = [.. AgreementAvailability.Read(state).Kinds];
        return new TalkGates(
            talkEnabled,
            mode,
            DiplomacyGates.AgreementsEnabled(state, talkEnabled),
            kinds,
            [.. DiplomacyGates.OfferedPactKinds(state, talkEnabled)],
            DiplomacyGates.HoldFireWording(state, talkEnabled).PromisesAllowed,
            [.. state.Seats.Where(other => other.Id != seat && other.IsActive && DiplomacyGates.MayExchange(state, talkEnabled, seat, other.Id)).Select(other => other.Id)]);
    }
}
