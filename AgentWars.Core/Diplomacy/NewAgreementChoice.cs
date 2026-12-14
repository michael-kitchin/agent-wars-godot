using System.Collections.Immutable;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Diplomacy;

/// <summary>Chooses which new agreements of a reply the limits allow.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>chooseNewAgreementIndexes</c>: every way to admit new partners within the free slots is scored by how many agreements it records, and one of the best ways is picked by one draw.</para>
/// <para>When to use: When a reply with new entries is recorded under limits.</para>
/// <para>Expected outcome: The positions of the entries that are allowed. It always draws exactly once.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class NewAgreementChoice
{
    /// <summary>Chooses the allowed entries.</summary>
    /// <remarks>
    /// <para>Purpose: Scores the ways to admit new partners, and draws once among the best.</para>
    /// <para>When to use: When a reply is recorded under limits.</para>
    /// <para>Expected outcome: The positions allowed, ascending.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="requests">The new entries that could start.</param>
    /// <param name="held">The partners that already hold each kind.</param>
    /// <param name="openCounts">How many agreements each partner holds open.</param>
    /// <param name="limits">The limits in force.</param>
    /// <param name="random">The source of the one draw.</param>
    public static IReadOnlySet<int> Choose(
        IReadOnlyList<NewAgreementRequest> requests,
        IReadOnlyDictionary<AgreementKind, IReadOnlySet<SeatId>> held,
        IReadOnlyDictionary<SeatId, int> openCounts,
        AgreementLimitSet limits,
        Func<double> random)
    {
        ArgumentNullException.ThrowIfNull(requests);
        ArgumentNullException.ThrowIfNull(held);
        ArgumentNullException.ThrowIfNull(openCounts);
        ArgumentNullException.ThrowIfNull(limits);
        ArgumentNullException.ThrowIfNull(random);
        NewAgreementRequest[] usable = [.. requests.Where(request => limits.Caps.For(request.Kind) > 0)];
        IReadOnlyList<RoomDemand> demands = Demands(usable, held, limits);
        (Dictionary<AgreementKind, HashSet<SeatId>> Choice, int Score)[] scored =
        [.. Choices(requests, held, limits).Select(choice => (choice, Score(choice, demands, held, openCounts)))];
        int highest = scored.Max(entry => entry.Score);
        (Dictionary<AgreementKind, HashSet<SeatId>> Choice, int Score)[] best = [.. scored.Where(entry => entry.Score == highest)];
        Dictionary<AgreementKind, HashSet<SeatId>> chosen = best[(int)Math.Floor(random() * best.Length)].Choice;
        return usable.Where(request => Admits(chosen, held, request.Kind, request.Counterpart)).Select(request => request.Index).ToHashSet();
    }

    /// <summary>Says whether a choice admits a partner for a kind.</summary>
    /// <remarks>
    /// <para>Purpose: A partner that already holds the kind is always admitted.</para>
    /// <para>When to use: By the score and the final pick.</para>
    /// <para>Expected outcome: True when held or chosen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="choice">The partners admitted for each kind.</param>
    /// <param name="held">The partners that hold each kind.</param>
    /// <param name="kind">The kind.</param>
    /// <param name="partner">The partner.</param>
    private static bool Admits(Dictionary<AgreementKind, HashSet<SeatId>> choice, IReadOnlyDictionary<AgreementKind, IReadOnlySet<SeatId>> held, AgreementKind kind, SeatId partner) =>
        (held.TryGetValue(kind, out IReadOnlySet<SeatId>? holders) && holders.Contains(partner)) || (choice.TryGetValue(kind, out HashSet<SeatId>? chosen) && chosen.Contains(partner));

    /// <summary>Scores a choice.</summary>
    /// <remarks>
    /// <para>Purpose: Adds, for each partner, the room it has left or the agreements wanted, whichever is less.</para>
    /// <para>When to use: By <see cref="Choose"/>.</para>
    /// <para>Expected outcome: The number of agreements the choice records.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="choice">The choice.</param>
    /// <param name="demands">The room each kind and partner needs.</param>
    /// <param name="held">The partners that hold each kind.</param>
    /// <param name="openCounts">The open agreements of each partner.</param>
    private static int Score(Dictionary<AgreementKind, HashSet<SeatId>> choice, IReadOnlyList<RoomDemand> demands, IReadOnlyDictionary<AgreementKind, IReadOnlySet<SeatId>> held, IReadOnlyDictionary<SeatId, int> openCounts)
    {
        Dictionary<SeatId, int> wanted = [];
        foreach (RoomDemand demand in demands.Where(demand => Admits(choice, held, demand.Kind, demand.Partner)))
        {
            wanted[demand.Partner] = wanted.GetValueOrDefault(demand.Partner) + demand.Units;
        }

        return wanted.Sum(pair => Math.Min(Math.Max(0, AgreementLimits.MaxOpenPerSide - openCounts.GetValueOrDefault(pair.Key)), pair.Value));
    }

    /// <summary>Lists the room each kind and partner needs.</summary>
    /// <remarks>
    /// <para>Purpose: Groups the usable entries by kind and partner. Under one-per-side a new partner needs one place. Otherwise each distinct new entry needs one.</para>
    /// <para>When to use: By <see cref="Choose"/>.</para>
    /// <para>Expected outcome: One demand for each group, in the order of first appearance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="usable">The entries whose kind has a cap.</param>
    /// <param name="held">The partners that hold each kind.</param>
    /// <param name="limits">The limits in force.</param>
    private static List<RoomDemand> Demands(NewAgreementRequest[] usable, IReadOnlyDictionary<AgreementKind, IReadOnlySet<SeatId>> held, AgreementLimitSet limits) =>
    [
        .. usable.GroupBy(request => (request.Kind, request.Counterpart)).Select(group =>
        {
            bool alreadyHeld = held.TryGetValue(group.Key.Kind, out IReadOnlySet<SeatId>? holders) && holders.Contains(group.Key.Counterpart);
            int distinct = group.Where(request => !request.RepeatsOpen).Select(request => request.Identity).Distinct(StringComparer.Ordinal).Count();
            return new RoomDemand(group.Key.Kind, group.Key.Counterpart, limits.OnePerSideKinds.Contains(group.Key.Kind) ? (alreadyHeld ? 0 : 1) : distinct);
        }),
    ];

    /// <summary>Lists every way to admit new partners.</summary>
    /// <remarks>
    /// <para>Purpose: For each kind with a cap, the subsets of its new partners that fit in its free slots, combined across kinds with the earlier kinds as the outer loop.</para>
    /// <para>When to use: By <see cref="Choose"/>.</para>
    /// <para>Expected outcome: The choices in the order of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="requests">All entries.</param>
    /// <param name="held">The partners that hold each kind.</param>
    /// <param name="limits">The limits in force.</param>
    private static List<Dictionary<AgreementKind, HashSet<SeatId>>> Choices(IReadOnlyList<NewAgreementRequest> requests, IReadOnlyDictionary<AgreementKind, IReadOnlySet<SeatId>> held, AgreementLimitSet limits)
    {
        List<Dictionary<AgreementKind, HashSet<SeatId>>> choices = [[]];
        foreach (AgreementKind kind in AgreementNames.Kinds)
        {
            int cap = limits.Caps.For(kind);
            if (cap <= 0)
            {
                continue;
            }

            IReadOnlySet<SeatId> holders = held.TryGetValue(kind, out IReadOnlySet<SeatId>? found) ? found : new HashSet<SeatId>();
            SeatId[] newPartners = [.. requests.Where(request => request.Kind == kind && !holders.Contains(request.Counterpart)).Select(request => request.Counterpart).Distinct()];
            int free = Math.Max(0, cap - holders.Count);
            List<SeatId[]> subsets = Subsets(newPartners, Math.Min(free, newPartners.Length));
            choices =
            [
                .. choices.SelectMany(choice => subsets.Select(subset =>
                {
                    var next = choice.ToDictionary(pair => pair.Key, pair => pair.Value);
                    next[kind] = [.. subset];
                    return next;
                })),
            ];
        }

        return choices;
    }

    /// <summary>Lists the subsets of a given size.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>subsetsOfSize</c>, with the subsets that contain the first item before those that do not.</para>
    /// <para>When to use: By <see cref="Choices"/>.</para>
    /// <para>Expected outcome: The subsets in the reference's order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="items">The items.</param>
    /// <param name="size">The size of each subset.</param>
    private static List<SeatId[]> Subsets(ReadOnlySpan<SeatId> items, int size)
    {
        if (size == 0)
        {
            return [[]];
        }

        if (items.IsEmpty)
        {
            return [];
        }

        SeatId first = items[0];
        List<SeatId[]> result = [.. Subsets(items[1..], size - 1).Select(subset => (SeatId[])[first, .. subset])];
        result.AddRange(Subsets(items[1..], size));
        return result;
    }

    /// <summary>The room that one kind and partner need.</summary>
    /// <remarks>
    /// <para>Purpose: Carries one entry of the demand list.</para>
    /// <para>When to use: By the score.</para>
    /// <para>Expected outcome: An immutable value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Kind">The kind.</param>
    /// <param name="Partner">The partner.</param>
    /// <param name="Units">The places needed.</param>
    private sealed record RoomDemand(AgreementKind Kind, SeatId Partner, int Units);
}
