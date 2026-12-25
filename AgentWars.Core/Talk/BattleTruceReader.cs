using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Briefings;
using AgentWars.Core.Briefings.Orders;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Talk;

/// <summary>Reads the truce text of one commander in a battle.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>readBattleTruceText</c>: the commander's agreements with the opponent and the last beat's fire, the same in its talk prompt and its orders prompt.</para>
/// <para>When to use: By the battle form of the talk prompt and of the orders Messages section.</para>
/// <para>Expected outcome: The text of <see cref="BattleTalk.TruceText"/>, or null.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleTruceReader
{
    /// <summary>Reads the text.</summary>
    /// <remarks>
    /// <para>Purpose: Shows only the agreements with the opponent, and none while the match shows no agreements in a battle.</para>
    /// <para>When to use: Once for each prompt of a battle between two commanders.</para>
    /// <para>Expected outcome: The text, or null when there is no opponent or the battle is against a human.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="view">The commander's view of the match.</param>
    /// <param name="battle">The battle.</param>
    /// <param name="opponent">The opponent's seat, or null.</param>
    /// <param name="opponentLabel">The opponent's name as the Sides table shows it.</param>
    public static string? Read(CommanderView view, Battle battle, SeatId? opponent, string opponentLabel)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(battle);
        ArgumentNullException.ThrowIfNull(opponentLabel);
        GameLog.Trace("Reading the truce text of {0} in battle {1}", view.Seat, battle.Id);
        // Only two commanders can agree to end a battle, so a battle against a human has no truce section.
        if (opponent is not { } other || battle.Parties.Shape != BattleShape.TwoParty)
        {
            return null;
        }

        ImmutableArray<AgreementView>? agreements = DiplomacyGates.AgreementsEnabled(view.State, true)
            ? [.. OrdersSideSections.Agreements(view).Where(agreement => agreement.Counterpart == other)]
            : null;
        return BattleTalk.TruceText(new BattleTruceFacts
        {
            OpponentLabel = opponentLabel,
            OpponentCode = view.State.Seats.First(seat => seat.Id == other).Code.ToString(),
            Agreements = agreements,
            Activity = battle.LastBeatActivity,
            OwnIsLead = battle.Parties.Lead.Seat == view.Seat,
        });
    }
}
