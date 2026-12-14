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
public sealed record TalkGates
{
    /// <summary>Whether the talk stage is on.</summary>
    /// <remarks>
    /// <para>Purpose: Is the consultation's messages setting.</para>
    /// <para>When to use: By the texts that name the talk step.</para>
    /// <para>Expected outcome: False when the runner turned messages off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool TalkEnabled { get; init; }

    /// <summary>Who may write to whom.</summary>
    /// <remarks>
    /// <para>Purpose: Picks the variant of the messages rule.</para>
    /// <para>When to use: By the texts about messages.</para>
    /// <para>Expected outcome: Off when the talk stage is off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required SideMessageMode Mode { get; init; }

    /// <summary>Whether agreements are in play.</summary>
    /// <remarks>
    /// <para>Purpose: Shows or hides the agreement rules.</para>
    /// <para>When to use: By the texts about agreements.</para>
    /// <para>Expected outcome: True when AI messages are on and a kind is offered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool AgreementsEnabled { get; init; }

    /// <summary>The kinds of agreement that the match offers.</summary>
    /// <remarks>
    /// <para>Purpose: Lists them in the rules.</para>
    /// <para>When to use: By the texts about agreements.</para>
    /// <para>Expected outcome: In the reference's order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<AgreementKind> Kinds { get; init; }

    /// <summary>The offered kinds that stop fighting.</summary>
    /// <remarks>
    /// <para>Purpose: Names the pacts that the engine keeps to.</para>
    /// <para>When to use: By the texts about targets and pacts.</para>
    /// <para>Expected outcome: Empty while agreements are not in play.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<AgreementKind> PactKinds { get; init; }

    /// <summary>Whether a promise to hold fire is allowed.</summary>
    /// <remarks>
    /// <para>Purpose: Picks the wording of the hold fire paragraph.</para>
    /// <para>When to use: By <see cref="HoldFire"/>.</para>
    /// <para>Expected outcome: False when no pact kind is offered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool PromisesAllowed { get; init; }

    /// <summary>The other active seats that the seat may exchange messages with.</summary>
    /// <remarks>
    /// <para>Purpose: Names them, and tells one from several.</para>
    /// <para>When to use: By the messages rule.</para>
    /// <para>Expected outcome: In seat order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<SeatId> Partners { get; init; }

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
        return new TalkGates
        {
            TalkEnabled = talkEnabled,
            Mode = mode,
            AgreementsEnabled = DiplomacyGates.AgreementsEnabled(state, talkEnabled),
            Kinds = kinds,
            PactKinds = [.. DiplomacyGates.OfferedPactKinds(state, talkEnabled)],
            PromisesAllowed = DiplomacyGates.HoldFireWording(state, talkEnabled).PromisesAllowed,
            Partners = [.. state.Seats.Where(other => other.Id != seat && other.IsActive && DiplomacyGates.MayExchange(state, talkEnabled, seat, other.Id)).Select(other => other.Id)],
        };
    }
}
