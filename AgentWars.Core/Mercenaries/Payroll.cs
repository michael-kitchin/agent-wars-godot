using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Mercenaries;

/// <summary>A mercenary and what it costs each turn.</summary>
/// <remarks>
/// <para>Purpose: The input of the desertion choice.</para>
/// <para>When to use: In <see cref="Payroll.Settle"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The unit.</param>
/// <param name="Upkeep">Its upkeep for one turn.</param>
public readonly record struct PayrollUnit(UnitId Id, int Upkeep)
{
    /// <summary>The ship or air unit that carries this mercenary, or null.</summary>
    /// <remarks>
    /// <para>Purpose: A mercenary aboard a carrier never deserts alone.</para>
    /// <para>When to use: Set by <see cref="Payroll.Run"/>.</para>
    /// <para>Expected outcome: Null for a unit that is not aboard.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public UnitId? Carrier { get; init; }

    /// <summary>The units aboard this mercenary, whether or not they are mercenaries.</summary>
    /// <remarks>
    /// <para>Purpose: A loaded carrier deserts with all its cargo.</para>
    /// <para>When to use: Set by <see cref="Payroll.Run"/>. Read it with <c>IsDefaultOrEmpty</c>.</para>
    /// <para>Expected outcome: The default value or an empty array when nothing is aboard.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<UnitId> Cargo { get; init; }
}

/// <summary>What the desertion choice left.</summary>
/// <remarks>
/// <para>Purpose: Holds who deserted and the credits that remain.</para>
/// <para>When to use: As the result of <see cref="Payroll.Settle"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Deserters">The units that left.</param>
/// <param name="CreditsAfter">The credits left after upkeep.</param>
public sealed record PayrollResult(ImmutableArray<UnitId> Deserters, int CreditsAfter);

/// <summary>The units that one seat lost to desertion.</summary>
/// <remarks>
/// <para>Purpose: Tells the seat what its payroll did.</para>
/// <para>When to use: In the result of <see cref="Payroll.Run"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat.</param>
/// <param name="Units">The units that deserted, in text order.</param>
public sealed record Desertion(SeatId Seat, ImmutableArray<UnitId> Units);

/// <summary>Pays the upkeep of mercenaries.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's payroll. A seat that cannot pay loses random mercenaries, drawn from a list in text order that a seeded shuffle mixes.</para>
/// <para>When to use: Once a turn, after production and before hires.</para>
/// <para>Expected outcome: The same deserters for the same seed, seat text and turn.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class Payroll
{
    /// <summary>Runs the payroll of every seat that is still in.</summary>
    /// <remarks>
    /// <para>Purpose: Settles each seat that has mercenaries, in seat order, and turns its deserters Neutral.</para>
    /// <para>When to use: Once a turn.</para>
    /// <para>Expected outcome: The new state and one entry for each seat that lost units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map, which gives each unit's birth hex its printed urban count.</param>
    /// <param name="state">The match.</param>
    /// <param name="random">The random sources.</param>
    /// <param name="upkeepOf">Gives the upkeep of a unit, or null for the plain price.</param>
    public static (MatchState State, ImmutableArray<Desertion> Desertions) Run(GameMap map, MatchState state, IRandomSources random, Func<MatchUnit, int>? upkeepOf = null)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(random);
        GameLog.Debug("Paying mercenaries for turn {0}", state.TurnNumber);
        Func<MatchUnit, int> price = upkeepOf ?? (unit => MercenaryPrices.Upkeep(state.Settings, unit.Type, state.Settings.Bonuses.Tech != BonusLevel.Off && TechRules.IsAdvanced(map, unit.Origin.StrategicCell)));
        MatchState current = state;
        ImmutableArray<Desertion>.Builder lost = ImmutableArray.CreateBuilder<Desertion>();
        foreach (MatchSeat seat in state.Seats.Where(candidate => candidate.IsActive))
        {
            ImmutableArray<PayrollUnit> units = [.. current.Units.Where(unit => unit.IsMercenary && unit.Owner == Owner.Of(seat.Id)).Select(unit => new PayrollUnit(unit.Id, price(unit)) { Carrier = unit.Carrier, Cargo = [.. Cargo.Passengers(current, unit.Id).Select(passenger => passenger.Id)] })];
            if (units.IsEmpty)
            {
                continue;
            }

            uint seed = StableHash.Of($"{state.Seed}|{state.TurnNumber}|desert|{ReferenceSeatText.Of(state.Seats, seat.Id)}");
            PayrollResult result = Settle(units, current.Seats.First(candidate => candidate.Id == seat.Id).Credits, seed, random);
            current = UnitTransfer.ToNeutral(current, result.Deserters);
            current = current.WithSeat(seat.Id, own => own with { Credits = result.CreditsAfter });
            if (!result.Deserters.IsEmpty)
            {
                lost.Add(new Desertion(seat.Id, [.. result.Deserters.OrderBy(unit => unit.ToString(), StringComparer.Ordinal)]));
            }
        }

        return (current, lost.ToImmutable());
    }

    /// <summary>Chooses who deserts when a seat cannot pay.</summary>
    /// <remarks>
    /// <para>Purpose: Sorts the units by ID text, shuffles them from the end with the seed, takes units from the front until the rest is affordable, and gives back every unit it can still afford, last drawn first. Mercenary carriers are grouped with their cargo and shuffled in a second pool with the seed plus 1, and a mercenary aboard a carrier that is not a mercenary stays on the payroll without being drawn.</para>
    /// <para>When to use: Once for each seat that has mercenaries.</para>
    /// <para>Expected outcome: The deserters and the credits left. A seat that can pay loses nobody.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="units">The seat's mercenaries with their upkeep.</param>
    /// <param name="credits">The seat's credits.</param>
    /// <param name="seed">The hash of the desertion seed text.</param>
    /// <param name="random">The random sources.</param>
    public static PayrollResult Settle(IReadOnlyList<PayrollUnit> units, int credits, uint seed, IRandomSources random)
    {
        ArgumentNullException.ThrowIfNull(units);
        ArgumentNullException.ThrowIfNull(random);
        GameLog.Debug("Settling the payroll of {0} mercenaries against {1} credits", units.Count, credits);
        int total = units.Sum(unit => unit.Upkeep);
        if (total <= credits)
        {
            return new PayrollResult([], credits - total);
        }

        HashSet<UnitId> listed = [.. units.Select(unit => unit.Id)];
        Dictionary<UnitId, int> upkeepById = units.ToDictionary(unit => unit.Id, unit => unit.Upkeep);
        List<PayGroup> walkers = [];
        List<PayGroup> carriers = [];
        int riderUpkeep = 0;
        foreach (PayrollUnit unit in units)
        {
            if (unit.Carrier is { } carrier && !listed.Contains(carrier))
            {
                riderUpkeep += unit.Upkeep;
                continue;
            }

            if (unit.Carrier is not null)
            {
                continue;
            }

            if (unit.Cargo.IsDefaultOrEmpty)
            {
                AddPayable(walkers, unit.Upkeep, [unit.Id]);
                continue;
            }

            int groupUpkeep = unit.Upkeep + unit.Cargo.Sum(id => upkeepById.GetValueOrDefault(id));
            AddPayable(carriers, groupUpkeep, [unit.Id, .. unit.Cargo]);
        }

        PayGroup[] pool =
        [
            .. Shuffle(ByFirstUnit(walkers), seed, random),
            .. Shuffle(ByFirstUnit(carriers), unchecked(seed + 1), random),
        ];
        int remaining = pool.Sum(group => group.Upkeep);
        List<PayGroup> drawn = [];
        foreach (PayGroup group in pool)
        {
            if (remaining <= credits)
            {
                break;
            }

            drawn.Add(group);
            remaining -= group.Upkeep;
        }

        List<UnitId> deserters = [];
        foreach (PayGroup group in Enumerable.Reverse(drawn))
        {
            if (group.Upkeep <= credits - remaining)
            {
                remaining += group.Upkeep;
                continue;
            }

            deserters.AddRange(group.Units);
        }

        return new PayrollResult([.. deserters], Math.Max(0, credits - remaining - riderUpkeep));
    }

    /// <summary>A group of units that desert together.</summary>
    /// <remarks>
    /// <para>Purpose: A walker is a group of one, and a loaded carrier is a group with its cargo.</para>
    /// <para>When to use: By <see cref="Settle"/>.</para>
    /// <para>Expected outcome: An immutable value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Upkeep">The upkeep that the group costs.</param>
    /// <param name="Units">The units that desert with it, the carrier first.</param>
    private sealed record PayGroup(int Upkeep, ImmutableArray<UnitId> Units);

    /// <summary>Adds a group when it has upkeep to pay.</summary>
    /// <remarks>
    /// <para>Purpose: Groups with no upkeep are left out of the draw.</para>
    /// <para>When to use: By <see cref="Settle"/>.</para>
    /// <para>Expected outcome: The group is in the list when its upkeep is above zero.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="groups">The list to add to.</param>
    /// <param name="upkeep">The group's upkeep.</param>
    /// <param name="units">The units of the group.</param>
    private static void AddPayable(List<PayGroup> groups, int upkeep, ImmutableArray<UnitId> units)
    {
        if (upkeep > 0)
        {
            groups.Add(new PayGroup(upkeep, units));
        }
    }

    /// <summary>Sorts groups by the text of their first unit.</summary>
    /// <remarks>
    /// <para>Purpose: The shuffle starts from the reference's text order.</para>
    /// <para>When to use: By <see cref="Settle"/>.</para>
    /// <para>Expected outcome: The groups in ordinal text order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="groups">The groups.</param>
    private static PayGroup[] ByFirstUnit(List<PayGroup> groups) => [.. groups.OrderBy(group => group.Units[0].ToString(), StringComparer.Ordinal)];

    /// <summary>Shuffles a list with a seeded source, from the end.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's shuffle: for each position from the last down to the second, swap it with a random position at or before it. Fortification placement shuffles from the front, so the two are not the same.</para>
    /// <para>When to use: For the desertion pool and for the order in which hires are filled.</para>
    /// <para>Expected outcome: A new array. A list of fewer than two items draws no number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="items">The items.</param>
    /// <param name="seed">The hash of the seed text.</param>
    /// <param name="random">The random sources.</param>
    internal static T[] Shuffle<T>(IReadOnlyList<T> items, uint seed, IRandomSources random)
    {
        T[] copy = [.. items];
        if (copy.Length < 2)
        {
            return copy;
        }

        IRandomSource source = random.Open(new RandomSequence(RandomPurpose.MercenaryOrder, seed));
        for (int index = copy.Length - 1; index >= 1; index--)
        {
            int swap = (int)Math.Floor(source.NextDouble() * (index + 1));
            (copy[index], copy[swap]) = (copy[swap], copy[index]);
        }

        return copy;
    }
}
