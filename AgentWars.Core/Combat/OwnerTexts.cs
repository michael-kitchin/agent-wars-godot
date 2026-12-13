using AgentWars.Core.Mercenaries;
using AgentWars.Core.State;

namespace AgentWars.Core.Combat;

/// <summary>Gives each owner the text the reference sorts by.</summary>
/// <remarks>
/// <para>Purpose: The reference orders ranged groups by the owner's text, which sorts as human, human2, neutral, opponent, opponent2.</para>
/// <para>When to use: Only as a key for a fixed order, as it already is in seed texts.</para>
/// <para>Expected outcome: A plain ASCII word.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class OwnerTexts
{
    /// <summary>Finds the reference's text for an owner.</summary>
    /// <remarks>
    /// <para>Purpose: <c>neutral</c> for Neutral, and the seat's reference text for a seat.</para>
    /// <para>When to use: When sorting owners the way the reference does.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="owner">The owner.</param>
    public static string Of(MatchState state, Owner owner) =>
        owner.Seat is { } seat ? ReferenceSeatText.Of(state.Seats, seat) : "neutral";
}
