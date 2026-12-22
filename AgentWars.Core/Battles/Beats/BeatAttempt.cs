using System.Collections.Immutable;
using AgentWars.Core.State;

namespace AgentWars.Core.Battles.Beats;

/// <summary>What the seat-list entry of a beat returns.</summary>
/// <remarks>
/// <para>Purpose: Carries a refusal or the resolved beat, with the orders that were applied and the marches that were clipped, which the playback and the human's draft need.</para>
/// <para>When to use: By <see cref="BattleBeat"/> and its callers.</para>
/// <para>Expected outcome: Either <see cref="Failure"/> is set and the rest is empty, or <see cref="Result"/> is set. A refusal carries no state, because a refused beat changes nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Failure">The refusal, or null when the beat was resolved.</param>
/// <param name="Result">The resolved beat, or null on a refusal.</param>
/// <param name="Lead">The lead's orders as applied, with its marches clipped to the first stop.</param>
/// <param name="Opposing">The opposing party's orders as applied, after the sweep and the check.</param>
/// <param name="Legs">The legs the lead's marches took, with the cells they crossed.</param>
/// <param name="Continuations">The lead's marches that go on after this beat, for sub-units still alive.</param>
public sealed record BeatAttempt(
    string? Failure,
    BeatResult? Result,
    BeatOrders Lead,
    BeatOrders Opposing,
    ImmutableArray<MarchLeg> Legs,
    ImmutableArray<BeatMove> Continuations)
{
    /// <summary>Builds a refusal.</summary>
    /// <remarks>
    /// <para>Purpose: Names the reason and leaves everything else empty.</para>
    /// <para>When to use: When the orders were refused.</para>
    /// <para>Expected outcome: An attempt with no result.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reason">The refusal.</param>
    public static BeatAttempt Refused(string reason) => new(reason, null, BeatOrders.None, BeatOrders.None, [], []);
}
