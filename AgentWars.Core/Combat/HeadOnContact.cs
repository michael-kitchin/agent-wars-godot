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
/// <param name="Low">The hex that comes first in text order.</param>
/// <param name="High">The other hex.</param>
/// <param name="Held">The hex whose units stay.</param>
/// <param name="Seed">The seed of the contact's stream.</param>
/// <param name="Roll">The one number drawn.</param>
/// <param name="Holding">The units in the held hex that lost their move, in text order.</param>
/// <param name="Entering">The units that go on and enter the held hex, in text order.</param>
internal sealed record HeadOnRecord(HexCell Low, HexCell High, HexCell Held, uint Seed, double Roll, ImmutableArray<UnitId> Holding, ImmutableArray<UnitId> Entering);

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
        GameLog.Debug("Checking {0} moves for head-on contact", movers.Count);
        Dictionary<(HexCell, HexCell), List<HeadOnMover>> groups = [];
        List<(HexCell, HexCell)> order = [];
        foreach (HeadOnMover mover in movers.Where(row => row.From != row.To))
        {
            (HexCell, HexCell) key = mover.From < mover.To ? (mover.From, mover.To) : (mover.To, mover.From);
            if (!groups.TryGetValue(key, out List<HeadOnMover>? group))
            {
                group = [];
                groups[key] = group;
                order.Add(key);
            }

            group.Add(mover);
        }

        List<HeadOnRecord> contacts = [];
        foreach ((HexCell low, HexCell high) in order)
        {
            List<HeadOnMover> group = groups[(low, high)];
            List<HeadOnMover> forward = [.. group.Where(mover => mover.From == low)];
            List<HeadOnMover> backward = [.. group.Where(mover => mover.From == high)];
            if (!forward.Any(leaving => backward.Any(arriving => arriving.Owner != leaving.Owner)))
            {
                continue;
            }

            string text = string.Create(CultureInfo.InvariantCulture, $"{state.Seed}|strategic|{state.TurnNumber}|headOn|{low}|{high}");
            uint seed = StableHash.Of(text);
            double roll = random.Open(new RandomSequence(RandomPurpose.HeadOnContact, seed)).NextDouble();
            HexCell held = roll < 0.5 ? low : high;
            contacts.Add(new HeadOnRecord(
                low,
                high,
                held,
                seed,
                roll,
                [.. group.Where(mover => mover.From == held).Select(mover => mover.Unit).OrderBy(unit => unit.ToString(), StringComparer.Ordinal)],
                [.. group.Where(mover => mover.From != held).Select(mover => mover.Unit).OrderBy(unit => unit.ToString(), StringComparer.Ordinal)]));
        }

        ImmutableArray<HeadOnRecord> sorted = [.. contacts.OrderBy(contact => contact.Low).ThenBy(contact => contact.High)];
        return (sorted, [.. sorted.SelectMany(contact => contact.Holding)]);
    }
}
