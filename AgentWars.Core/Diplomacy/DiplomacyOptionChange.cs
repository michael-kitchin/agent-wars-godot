using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Diplomacy;

/// <summary>Changes the options for messages and agreements during a match.</summary>
/// <remarks>
/// <para>Purpose: Ports the message and agreement part of <c>writeMatchOptions</c> and the enforcement that its caller adds.</para>
/// <para>When to use: When the host accepts a change of these options.</para>
/// <para>Expected outcome: A new state in which the options are stored, the side effects are applied and the limits are enforced.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class DiplomacyOptionChange
{
    /// <summary>Applies a choice.</summary>
    /// <remarks>
    /// <para>Purpose: Turning AI messages on marks every unread message between two non-human seats as seen. A changed allowance clears every limit note. The limits are then enforced on the current turn, as the reference's handler does after every write.</para>
    /// <para>When to use: When a seat with the right to change options sends new choices.</para>
    /// <para>Expected outcome: The state with the choice stored, and the agreements it no longer allows closed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="choice">The new choice.</param>
    public static MatchState Apply(MatchState state, DiplomacyChoice choice)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(choice);
        GameLog.Debug("Changing the options for messages and agreements on turn {0}", state.TurnNumber);
        DiplomacySettings before = state.Settings.Diplomacy;
        MatchDiplomacy diplomacy = state.Diplomacy;
        if (!before.AiMessages && choice.AiMessages)
        {
            HashSet<SeatId> humans = [.. state.Seats.Where(seat => seat.Kind == SeatKind.Human).Select(seat => seat.Id)];
            diplomacy = MessageRules.MarkAiToAiSeen(diplomacy, humans.Contains);
        }

        if (!string.Equals(AgreementOptionsText.ToStored(before.Agreements), AgreementOptionsText.ToStored(choice.Agreements), StringComparison.Ordinal))
        {
            diplomacy = AgreementLimitNotes.Clear(diplomacy);
        }

        MatchState changed = state with { Diplomacy = diplomacy, Settings = state.Settings with { Diplomacy = before with { AiMessages = choice.AiMessages, Agreements = choice.Agreements } } };
        return AgreementEnforcement.Enforce(changed, AgreementEnforcementCause.OptionsChanged, changed.TurnNumber).State;
    }
}
