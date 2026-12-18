using AgentWars.Core.Battles;
using AgentWars.Core.State;

namespace AgentWars.Presentation.Battles.Reports;

/// <summary>Gives the sentence of a human's battle result.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>tacticalAnnihilationDialog</c>: "You win!", "You lose." or "All units destroyed.". A wipe-out of a battle with a human gives the host no end reason or winner, so the client works the result out from the units left.</para>
/// <para>When to use: When the last beat of a human's battle has played.</para>
/// <para>Expected outcome: A sentence, or null when the battle was left or is still on.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HumanBattleResult
{
    /// <summary>Gives the sentence.</summary>
    /// <remarks>
    /// <para>Purpose: One place for the three sentences.</para>
    /// <para>When to use: After the last beat.</para>
    /// <para>Expected outcome: The sentence, or null.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null list.</para>
    /// </remarks>
    /// <param name="ownersLeft">The owner of each unit that is left.</param>
    /// <param name="human">The player's owner.</param>
    public static string? Of(IEnumerable<Owner> ownersLeft, Owner human)
    {
        ArgumentNullException.ThrowIfNull(ownersLeft);
        return TacticalAnnihilation.OfHumanBattle(ownersLeft, human) switch
        {
            TacticalAnnihilation.HumanOutcome.HumanWin => "You win!",
            TacticalAnnihilation.HumanOutcome.HumanLoss => "You lose.",
            TacticalAnnihilation.HumanOutcome.Mutual => "All units destroyed.",
            _ => null,
        };
    }
}
