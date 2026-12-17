using System.Collections.Immutable;
using AgentWars.Core.Memories;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Battles;

/// <summary>The callbacks of the AI parties that wait while they fight a battle.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>TacticalCallbackStash</c>. A party's strategic callbacks are put away at the start of a battle and put back when it ends, so that a battle neither fires them nor loses them.</para>
/// <para>When to use: In <see cref="State.MatchState.CallbackStash"/>.</para>
/// <para>Expected outcome: Plain data. A battle with no AI party has an empty stash.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seats">The parties' callbacks, in the order the reference stashes them: the opposing party first and the lead party second.</param>
public sealed record CallbackStash(ImmutableArray<SeatCallbacks> Seats)
{
    /// <summary>A stash for a battle with no AI party.</summary>
    /// <remarks>
    /// <para>Purpose: The reference writes <c>noAiParty</c> for it.</para>
    /// <para>When to use: When no party is an AI seat.</para>
    /// <para>Expected outcome: A stash of no seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static CallbackStash None { get; } = new([]);
}

/// <summary>The callbacks that one seat had when a battle started.</summary>
/// <remarks>
/// <para>Purpose: One seat's part of a <see cref="CallbackStash"/>.</para>
/// <para>When to use: In <see cref="CallbackStash.Seats"/>.</para>
/// <para>Expected outcome: Plain data.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat.</param>
/// <param name="Callbacks">The callbacks, as the seat's memory held them.</param>
public sealed record SeatCallbacks(SeatId Seat, ImmutableArray<CallbackSubscription> Callbacks);
