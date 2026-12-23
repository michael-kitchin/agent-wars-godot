using System.Collections.Immutable;
using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Messages;

/// <summary>The battle and beat that a client knows to be open.</summary>
/// <remarks>
/// <para>Purpose: A message that commanders write in a battle is filed under the beat, and the host does not say which one it is.</para>
/// <para>When to use: Made from each battle view that arrives, and read by <see cref="SpokenMessage.PlacedIn"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Battle">The battle's ID.</param>
/// <param name="Beat">The beat that is planned.</param>
/// <param name="Turn">The turn that the battle is fought in.</param>
public sealed record BattlePlace(string Battle, int Beat, int Turn)
{
    /// <summary>The seats that fight the battle.</summary>
    /// <remarks>
    /// <para>Purpose: A commander's tab that is not one of them says "Not in this battle."</para>
    /// <para>When to use: Set from the battle's lead and opposing parties.</para>
    /// <para>Expected outcome: Empty when the battle's parties are not seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<SeatId> Parties { get; init; } = [];

    /// <summary>Tells whether a seat is outside the battle.</summary>
    /// <remarks>
    /// <para>Purpose: The client's form of the reference's rule that every seat but the opposing party was not asked for a battle plan.</para>
    /// <para>When to use: When a tab's absence reason is worked out.</para>
    /// <para>Expected outcome: True for a seat that is not a party, and false when the parties are not known.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public bool Excludes(SeatId seat) => !Parties.IsDefaultOrEmpty && !Parties.Contains(seat);
}
