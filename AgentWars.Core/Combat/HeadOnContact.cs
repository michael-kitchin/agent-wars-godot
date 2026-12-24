using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Randomness;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Combat;

/// <summary>One unit whose order leads to another hex.</summary>
/// <remarks>
/// <para>Purpose: The input of the head-on check.</para>
/// <para>When to use: By <see cref="HeadOnContact.Resolve"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The unit.</param>
/// <param name="Owner">Its owner.</param>
/// <param name="From">The hex it stands in.</param>
/// <param name="To">The hex it was told to enter.</param>
internal readonly record struct HeadOnMover(UnitId Unit, Owner Owner, HexCell From, HexCell To);

/// <summary>Two opposed groups that cross the same border in opposite directions.</summary>
/// <remarks>
/// <para>Purpose: One row of the contact list: the pair of hexes, the hex that was held, the draw that decided it and the units on each side.</para>
/// <para>When to use: In the combat ledger, filled by <see cref="HeadOnContact"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record HeadOnRecord
{
    /// <summary>The hex of the crossed border that comes first in text order.</summary>
    /// <remarks>
    /// <para>Purpose: Names one end of the border, so that a contact is the same whichever way its movers were listed.</para>
    /// <para>When to use: Set by <see cref="HeadOnContact.Resolve(MatchState, IReadOnlyList{HeadOnMover}, IRandomSources)"/> from the pick; read by tests and the combat ledger's contact list.</para>
    /// <para>Expected outcome: A hex that sorts before <see cref="High"/>; the contact list is sorted by it first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell Low { get; init; }

    /// <summary>The hex of the crossed border that comes after the low hex in text order.</summary>
    /// <remarks>
    /// <para>Purpose: Names the other end of the border, so that the pair of hexes identifies the contact.</para>
    /// <para>When to use: Set by <see cref="HeadOnContact.Resolve(MatchState, IReadOnlyList{HeadOnMover}, IRandomSources)"/> from the pick; read by tests and the combat ledger's contact list.</para>
    /// <para>Expected outcome: A hex that sorts after <see cref="Low"/>; ties in the low hex are sorted by it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell High { get; init; }

    /// <summary>The hex whose units keep their place in this contact.</summary>
    /// <remarks>
    /// <para>Purpose: Records which side won the draw: its movers lose their move and the other side's movers go on.</para>
    /// <para>When to use: Set by <see cref="HeadOnContact.Resolve(MatchState, IReadOnlyList{HeadOnMover}, IRandomSources)"/> from the pick; read by tests.</para>
    /// <para>Expected outcome: Either <see cref="Low"/>, when the roll was below 0.5, or <see cref="High"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell Held { get; init; }

    /// <summary>The seed of the random stream that this contact opened.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a parity test and the reference compare the stream, which is the stable hash of the match seed, turn and hex pair.</para>
    /// <para>When to use: Set by <see cref="HeadOnContact.Resolve(MatchState, IReadOnlyList{HeadOnMover}, IRandomSources)"/> from the pick; read by tests.</para>
    /// <para>Expected outcome: A 32-bit hash; the same match, turn and pair always give the same seed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required uint Seed { get; init; }

    /// <summary>The one number drawn from the contact's stream.</summary>
    /// <remarks>
    /// <para>Purpose: Decides the held hex and is kept so that a test can check the draw.</para>
    /// <para>When to use: Set by <see cref="HeadOnContact.Resolve(MatchState, IReadOnlyList{HeadOnMover}, IRandomSources)"/> from the pick; read by tests.</para>
    /// <para>Expected outcome: A number from 0 up to 1; below 0.5 holds the low hex, otherwise the high hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double Roll { get; init; }

    /// <summary>The units in the held hex that lose their move, in text order.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the set of cancelled moves and tells each side's combat report which of its units held.</para>
    /// <para>When to use: Set by <see cref="HeadOnContact.Resolve(MatchState, IReadOnlyList{HeadOnMover}, IRandomSources)"/> from the pick; read by <see cref="AgentWars.Core.Turns.CombatReports"/> and by tests.</para>
    /// <para>Expected outcome: Unit ids sorted by their text with ordinal comparison; never empty for a real contact.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<UnitId> Holding { get; init; }

    /// <summary>The units in the other hex that go on and enter the held hex, in text order.</summary>
    /// <remarks>
    /// <para>Purpose: Records the side that won the crossing, whose moves stand.</para>
    /// <para>When to use: Set by <see cref="HeadOnContact.Resolve(MatchState, IReadOnlyList{HeadOnMover}, IRandomSources)"/> from the pick; read by tests.</para>
    /// <para>Expected outcome: Unit ids sorted by their text with ordinal comparison.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<UnitId> Entering { get; init; }
}

/// <summary>One head-on contact of any kind of mover.</summary>
/// <remarks>
/// <para>Purpose: The shared result of <see cref="HeadOnContact"/>: the strategic record and the battle's contact are both made from it.</para>
/// <para>When to use: By the callers of the generic resolve.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <typeparam name="TId">The id of a mover.</typeparam>
internal sealed record HeadOnPick<TId>
{
    /// <summary>The hex of the crossed border that comes first in text order.</summary>
    /// <remarks>
    /// <para>Purpose: Names one end of the border, so that a contact is the same whichever way its movers were listed.</para>
    /// <para>When to use: Set by the generic resolve of <see cref="HeadOnContact"/>; copied into a <see cref="HeadOnRecord"/> for the strategic turn and read by the battle's head-on check.</para>
    /// <para>Expected outcome: A hex that sorts before <see cref="High"/>; the picks are sorted by it first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell Low { get; init; }

    /// <summary>The hex of the crossed border that comes after the low hex in text order.</summary>
    /// <remarks>
    /// <para>Purpose: Names the other end of the border, so that the pair of hexes identifies the contact.</para>
    /// <para>When to use: Set by the generic resolve of <see cref="HeadOnContact"/>; copied into a <see cref="HeadOnRecord"/> for the strategic turn.</para>
    /// <para>Expected outcome: A hex that sorts after <see cref="Low"/>; ties in the low hex are sorted by it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell High { get; init; }

    /// <summary>The hex whose movers keep their place in this contact.</summary>
    /// <remarks>
    /// <para>Purpose: Records which side won the draw: its movers lose their move and the other side's movers go on.</para>
    /// <para>When to use: Set by the generic resolve of <see cref="HeadOnContact"/>; copied into a <see cref="HeadOnRecord"/> and read by tests.</para>
    /// <para>Expected outcome: Either <see cref="Low"/>, when the roll was below 0.5, or <see cref="High"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell Held { get; init; }

    /// <summary>The seed of the random stream that this contact opened.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a parity test compare the stream, which is the stable hash of the scope text and the hex pair.</para>
    /// <para>When to use: Set by the generic resolve of <see cref="HeadOnContact"/>; copied into a <see cref="HeadOnRecord"/> and read by tests.</para>
    /// <para>Expected outcome: A 32-bit hash; the same scope and pair always give the same seed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required uint Seed { get; init; }

    /// <summary>The one number drawn from the contact's stream.</summary>
    /// <remarks>
    /// <para>Purpose: Decides the held hex and is kept so that a test can check the draw.</para>
    /// <para>When to use: Set by the generic resolve of <see cref="HeadOnContact"/>; copied into a <see cref="HeadOnRecord"/> and read by tests.</para>
    /// <para>Expected outcome: A number from 0 up to 1; below 0.5 holds the low hex, otherwise the high hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double Roll { get; init; }

    /// <summary>The movers in the held hex that lose their move, in text order.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the set of cancelled moves that the generic resolve returns beside the picks.</para>
    /// <para>When to use: Set by the generic resolve of <see cref="HeadOnContact"/>; read by the strategic and battle callers through the cancelled set, and copied into a <see cref="HeadOnRecord"/>.</para>
    /// <para>Expected outcome: Mover ids sorted by their text with ordinal comparison; never empty for a real contact.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<TId> Holding { get; init; }

    /// <summary>The movers in the other hex that go on and enter the held hex, in text order.</summary>
    /// <remarks>
    /// <para>Purpose: Records the side that won the crossing, whose moves stand.</para>
    /// <para>When to use: Set by the generic resolve of <see cref="HeadOnContact"/>; copied into a <see cref="HeadOnRecord"/> and read by tests.</para>
    /// <para>Expected outcome: Mover ids sorted by their text with ordinal comparison.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<TId> Entering { get; init; }
}

/// <summary>Decides which side holds its hex when two groups cross in opposite directions.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>resolveHeadOnContacts</c> with the strategic initiative picker. Groups of movers are made by the unordered pair of hexes. A pair is a contact when opposed owners cross it both ways. Each contact opens a stream of its own and draws once.</para>
/// <para>When to use: By the movement step, with the orders that are left after ranged fire.</para>
/// <para>Expected outcome: The contacts, and the units whose moves are cancelled because they hold their hex.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class HeadOnContact
{
    /// <summary>Finds the contacts and draws for each.</summary>
    /// <remarks>
    /// <para>Purpose: Streams are opened in the order of the groups, which follows the first appearance of a pair in the movers, as the reference draws. The result is sorted by the pair.</para>
    /// <para>When to use: Once a turn.</para>
    /// <para>Expected outcome: The contacts in the order of their hexes, and the set of units that hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match, whose seed and turn number name the streams.</param>
    /// <param name="movers">The movers, in the order of their orders.</param>
    /// <param name="random">The random sources.</param>
    public static (ImmutableArray<HeadOnRecord> Contacts, HashSet<UnitId> Cancelled) Resolve(MatchState state, IReadOnlyList<HeadOnMover> movers, IRandomSources random)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(movers);
        string scope = string.Create(CultureInfo.InvariantCulture, $"{state.Seed}|strategic|{state.TurnNumber}");
        (ImmutableArray<HeadOnPick<UnitId>> picks, HashSet<UnitId> cancelled) = Resolve(
            [.. movers.Select(mover => (mover.Unit, mover.Owner, mover.From, mover.To))],
            scope,
            random);
        return ([.. picks.Select(pick => new HeadOnRecord { Low = pick.Low, High = pick.High, Held = pick.Held, Seed = pick.Seed, Roll = pick.Roll, Holding = pick.Holding, Entering = pick.Entering })], cancelled);
    }

    /// <summary>Finds the contacts of any kind of mover, under a scope that names the streams.</summary>
    /// <remarks>
    /// <para>Purpose: The one place that groups movers by the pair of hexes and draws once for each opposed pair. The strategic turn and a battle's beat differ only in the text that begins the seed, so both call this.</para>
    /// <para>When to use: By <see cref="Resolve(MatchState, IReadOnlyList{HeadOnMover}, IRandomSources)"/> and by the battle's head-on check.</para>
    /// <para>Expected outcome: The picks in the order of their hexes, and the set of ids that hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <typeparam name="TId">The id of a mover, whose text orders the holding and entering lists.</typeparam>
    /// <param name="movers">The movers, in the order of their orders.</param>
    /// <param name="scope">The text before <c>|headOn|</c> in each pair's seed, such as <c>7|strategic|3</c>.</param>
    /// <param name="random">The random sources.</param>
    public static (ImmutableArray<HeadOnPick<TId>> Contacts, HashSet<TId> Cancelled) Resolve<TId>(IReadOnlyList<(TId Unit, Owner Owner, HexCell From, HexCell To)> movers, string scope, IRandomSources random)
        where TId : notnull
    {
        ArgumentNullException.ThrowIfNull(movers);
        ArgumentNullException.ThrowIfNull(scope);
        GameLog.Debug("Checking {0} moves for head-on contact", movers.Count);
        Dictionary<(HexCell, HexCell), List<(TId Unit, Owner Owner, HexCell From, HexCell To)>> groups = [];
        List<(HexCell, HexCell)> order = [];
        foreach ((TId Unit, Owner Owner, HexCell From, HexCell To) mover in movers.Where(row => row.From != row.To))
        {
            (HexCell, HexCell) key = mover.From < mover.To ? (mover.From, mover.To) : (mover.To, mover.From);
            if (!groups.TryGetValue(key, out List<(TId Unit, Owner Owner, HexCell From, HexCell To)>? group))
            {
                group = [];
                groups[key] = group;
                order.Add(key);
            }

            group.Add(mover);
        }

        List<HeadOnPick<TId>> contacts = [];
        foreach ((HexCell low, HexCell high) in order)
        {
            List<(TId Unit, Owner Owner, HexCell From, HexCell To)> group = groups[(low, high)];
            List<(TId Unit, Owner Owner, HexCell From, HexCell To)> forward = [.. group.Where(mover => mover.From == low)];
            List<(TId Unit, Owner Owner, HexCell From, HexCell To)> backward = [.. group.Where(mover => mover.From == high)];
            if (!forward.Any(leaving => backward.Any(arriving => arriving.Owner != leaving.Owner)))
            {
                continue;
            }

            string text = string.Create(CultureInfo.InvariantCulture, $"{scope}|headOn|{low}|{high}");
            uint seed = StableHash.Of(text);
            double roll = random.Open(new RandomSequence(RandomPurpose.HeadOnContact, seed)).NextDouble();
            HexCell held = roll < 0.5 ? low : high;
            contacts.Add(new HeadOnPick<TId>
            {
                Low = low,
                High = high,
                Held = held,
                Seed = seed,
                Roll = roll,
                Holding = [.. group.Where(mover => mover.From == held).Select(mover => mover.Unit).OrderBy(unit => unit.ToString(), StringComparer.Ordinal)],
                Entering = [.. group.Where(mover => mover.From != held).Select(mover => mover.Unit).OrderBy(unit => unit.ToString(), StringComparer.Ordinal)],
            });
        }

        ImmutableArray<HeadOnPick<TId>> sorted = [.. contacts.OrderBy(contact => contact.Low).ThenBy(contact => contact.High)];
        return (sorted, [.. sorted.SelectMany(contact => contact.Holding)]);
    }
}
