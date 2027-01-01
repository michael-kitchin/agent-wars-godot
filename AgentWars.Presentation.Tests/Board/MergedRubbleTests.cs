using AgentWars.Presentation.Board;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>Tests which merged groups are heaps, on groups made by hand.</summary>
/// <remarks>
/// <para>Purpose: Proves that no loss shows no heap, that a full loss shows only heaps, that heaps only grow and that one loss turns few groups.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MergedRubbleTests
{
    /// <summary>Four groups of four squares, whose cells of three squares are lost one after another and straddle the groups.</summary>
    private static readonly (int Place, int Group)[] Squares = [.. Enumerable.Range(0, 16).Select(square => (square / 3, square % 4 < 2 ? square / 4 : (square / 4 + 1) % 4))];

    /// <summary>A number for each group that breaks a tie.</summary>
    private static readonly double[] Ties = [0.4, 0.1, 0.3, 0.2];

    /// <summary>Heaps only appear as losses grow, from none with no loss to all with a full one, at most three for one city, and a wholly lost group is one.</summary>
    [Fact]
    public void HeapsGrowWithTheLosses()
    {
        bool[] before = MergedRubble.Heaps(Squares, Ties, 0);
        Assert.DoesNotContain(true, before);
        for (int lost = 1; lost <= 6; lost++)
        {
            bool[] now = MergedRubble.Heaps(Squares, Ties, lost);
            Assert.All(Enumerable.Range(0, 4), group => Assert.True(now[group] || !before[group]));
            Assert.InRange(now.Count(heap => heap) - before.Count(heap => heap), 0, 3);
            for (int group = 0; group < 4; group++)
            {
                int gone = Squares.Count(square => square.Group == group && square.Place < lost);
                Assert.True(gone > 0 || !now[group]);
                Assert.True(gone < 4 || now[group]);
            }

            before = now;
        }

        Assert.DoesNotContain(false, before);
    }

    /// <summary>A single lost block turns at most one group, and only once the lost share reaches one group's.</summary>
    [Fact]
    public void OneLostBlockTurnsAtMostOneGroup()
    {
        (int, int)[] one = [(0, 0), (1, 0), (1, 1), (1, 1)];
        Assert.DoesNotContain(true, MergedRubble.Heaps(one, [0.5, 0.6], 1));
        Assert.Equal([true, false], MergedRubble.Heaps([(0, 0), (1, 1)], [0.5, 0.6], 1));
    }

    /// <summary>Of two groups with the same lost share, the one with the lower tie number falls first.</summary>
    [Fact]
    public void ATieFallsByItsNumber()
    {
        (int, int)[] squares = [(0, 0), (0, 1), (1, 0), (1, 1)];

        Assert.Equal([false, true], MergedRubble.Heaps(squares, [0.9, 0.2], 1));
    }
}
