using AgentWars.Core.Geometry;
using AgentWars.Presentation.Playback;

namespace AgentWars.Presentation.Tests.Playback;

/// <summary>Tests which coin of the pool each pile gets.</summary>
/// <remarks>
/// <para>Purpose: A wrong order costs frame time, and a wrong index would leave a coin on the map that stands for nothing.</para>
/// <para>When to use: Run after a change to <see cref="CoinOrder"/>.</para>
/// <para>Expected outcome: All pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CoinOrderTests
{
    /// <summary>The hexes that the tests name by number.</summary>
    private static readonly HexCell[] Cells = [.. Enumerable.Range(0, 30).Select(step => HexGrid.CellAt(new LatLng(0, step * 10), 1))];

    /// <summary>A coin that the tests can follow.</summary>
    /// <remarks>
    /// <para>Purpose: Stands in for the client's coin.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: Its name never changes, and its hex does.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class Coin
    {
        /// <summary>The hex that the coin shows.</summary>
        public HexCell Cell { get; set; }

        /// <summary>Whether the coin is on the map.</summary>
        public bool IsVisible { get; set; }
    }

    /// <summary>A pile added in front leaves every other pile on its coin.</summary>
    /// <remarks>
    /// <para>Purpose: This is the case that made a stage start with a stutter.</para>
    /// <para>When to use: On every test run.</para>
    /// <para>Expected outcome: Hexes 2, 3 and 4 keep their coins when hex 1 joins, and hex 1 gets the fourth coin.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANewPileInFrontMovesNoOtherPile()
    {
        Coin[] coins = [new Coin { Cell = Cells[2] }, new Coin { Cell = Cells[3] }, new Coin { Cell = Cells[4] }, new Coin { Cell = Cells[9] }];
        List<Coin> pool = [.. coins];
        int touched = CoinOrder.Keep(pool, coin => coin.Cell, 3, [Cells[1], Cells[2], Cells[3], Cells[4]]);
        Assert.Equal([coins[3], coins[0], coins[1], coins[2]], pool);
        Assert.Equal(4, touched);
    }

    /// <summary>Whatever changes, kept piles keep their coins and no unused coin stays visible.</summary>
    /// <remarks>
    /// <para>Purpose: Plays 500 changes of piles and movers with a fixed seed, as the unit layer does.</para>
    /// <para>When to use: On every test run.</para>
    /// <para>Expected outcome: After each change, the visible coins are the first ones of the pool, each pile is on a coin with its hex, and a hex that had a pile before still has the same coin, unless the pool was too small for the piles.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void KeptPilesKeepTheirCoinsAndNoUnusedCoinStaysVisible()
    {
        var random = new Random(7);
        List<Coin> pool = [];
        Dictionary<HexCell, Coin> before = [];
        int shown = 0;
        int used = 0;
        for (int change = 0; change < 500; change++)
        {
            HexCell[] piles = [.. Cells.Where(_ => random.Next(3) > 0).Order()];
            bool isFull = pool.Count >= piles.Length;
            used = Math.Max(used, CoinOrder.Keep(pool, coin => coin.Cell, shown, piles));
            int next = 0;
            foreach (HexCell cell in piles.Concat(Enumerable.Range(0, random.Next(6)).Select(_ => Cells[random.Next(30)])))
            {
                if (next == pool.Count)
                {
                    pool.Add(new Coin());
                }

                pool[next].Cell = cell;
                pool[next++].IsVisible = true;
            }

            for (int index = next; index < used; index++)
            {
                pool[index].IsVisible = false;
            }

            Assert.Equal(next, pool.TakeWhile(coin => coin.IsVisible).Count());
            Assert.Equal(next, pool.Count(coin => coin.IsVisible));
            Dictionary<HexCell, Coin> now = [];
            for (int index = 0; index < piles.Length; index++)
            {
                now[piles[index]] = pool[index];
                Assert.True(!isFull || !before.TryGetValue(piles[index], out Coin? kept) || ReferenceEquals(kept, pool[index]), $"change {change}: pile {index} lost its coin");
            }

            before = now;
            shown = piles.Length;
            used = next;
        }
    }
}
