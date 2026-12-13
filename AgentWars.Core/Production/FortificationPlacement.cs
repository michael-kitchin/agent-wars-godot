using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Randomness;

namespace AgentWars.Core.Production;

/// <summary>Chooses which cells a hex fortifies.</summary>
/// <remarks>
/// <para>Purpose: Draws the cells the way the reference does, so that a seeded match fortifies the same cells.</para>
/// <para>When to use: By the production pass.</para>
/// <para>Expected outcome: The same cells for the same seed, turn and hex.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class FortificationPlacement
{
    /// <summary>Picks the cells to fortify.</summary>
    /// <remarks>
    /// <para>Purpose: Opens a random source for the hash of seed, turn and hex, and shuffles the sorted list from its start for as many steps as cells are wanted, never more than exist.</para>
    /// <para>When to use: When a hex builds fortifications.</para>
    /// <para>Expected outcome: The first picked cells in draw order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="random">The random sources.</param>
    /// <param name="seed">The match seed.</param>
    /// <param name="turn">The turn number.</param>
    /// <param name="hex">The strategic hex.</param>
    /// <param name="fortifiable">The cells that can be fortified, in cell order.</param>
    /// <param name="count">How many cells to fortify.</param>
    public static ImmutableArray<HexCell> Pick(IRandomSources random, uint seed, int turn, HexCell hex, ImmutableArray<HexCell> fortifiable, int count)
    {
        ArgumentNullException.ThrowIfNull(random);
        GameLog.Debug("Picking {0} cells to fortify in {1}", count, hex);
        HexCell[] cells = [.. fortifiable];
        int steps = Math.Min(Math.Max(0, count), cells.Length);
        uint hash = StableHash.Of(string.Create(CultureInfo.InvariantCulture, $"{seed}|{turn}|{hex}"));
        IRandomSource source = random.Open(new RandomSequence(RandomPurpose.FortificationPlacement, hash));
        for (int index = 0; index < steps; index++)
        {
            int swap = index + (int)Math.Floor(source.NextDouble() * (cells.Length - index));
            (cells[index], cells[swap]) = (cells[swap], cells[index]);
        }

        return [.. cells.Take(steps)];
    }
}
