using System.Collections.Immutable;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Diplomacy;

/// <summary>The changes to stances.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>upsertSideStance</c> and the listings of <c>sideMessageStore.ts</c> as pure functions.</para>
/// <para>When to use: By the talk stage when a reply's stances are stored.</para>
/// <para>Expected outcome: A new <see cref="MatchDiplomacy"/>. The stances stay sorted by side and then by the side they are toward, as the reference lists them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StanceRules
{
    /// <summary>Inserts or replaces a stance.</summary>
    /// <remarks>
    /// <para>Purpose: A stance is written only when it changes, so a repeated reply leaves the turn of the last update where it was.</para>
    /// <para>When to use: When a reply's stance is stored.</para>
    /// <para>Expected outcome: The new state, whether anything changed, and the stance that was there before, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="diplomacy">The state before the change.</param>
    /// <param name="stance">The stance to store.</param>
    /// <exception cref="ArgumentException">A side holds a stance toward itself.</exception>
    public static (MatchDiplomacy Diplomacy, bool Changed, Stance? Previous) Upsert(MatchDiplomacy diplomacy, SideStance stance)
    {
        ArgumentNullException.ThrowIfNull(diplomacy);
        ArgumentNullException.ThrowIfNull(stance);
        if (stance.Seat == stance.Toward)
        {
            throw new ArgumentException("A side cannot hold a stance toward itself.", nameof(stance));
        }

        SideStance? existing = diplomacy.Stances.FirstOrDefault(candidate => candidate.Seat == stance.Seat && candidate.Toward == stance.Toward);
        if (existing is not null && existing.Stance == stance.Stance && existing.Reason == stance.Reason && existing.Trust == stance.Trust && existing.Threat == stance.Threat)
        {
            return (diplomacy, false, existing.Stance);
        }

        ImmutableArray<SideStance> stances = [.. diplomacy.Stances.Where(candidate => candidate != existing).Append(stance).OrderBy(candidate => candidate.Seat.Number).ThenBy(candidate => candidate.Toward.Number)];
        return (diplomacy with { Stances = stances }, true, existing?.Stance);
    }

    /// <summary>Lists the stances of one seat.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>listSideStances</c>.</para>
    /// <para>When to use: When a prompt shows what a commander recorded.</para>
    /// <para>Expected outcome: The stances of the seat, sorted by the side they are toward.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="diplomacy">The state before the change.</param>
    /// <param name="seat">The side that holds the stances.</param>
    public static ImmutableArray<SideStance> Of(MatchDiplomacy diplomacy, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(diplomacy);
        return [.. diplomacy.Stances.Where(stance => stance.Seat == seat)];
    }
}
