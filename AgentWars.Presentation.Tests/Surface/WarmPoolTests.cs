using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the size of the unit layer's warm-up pool.</summary>
/// <remarks>
/// <para>Purpose: The pool holds the first board's piles plus 16, or 64 when the board is not known.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class WarmPoolTests
{
    /// <summary>The rule gives the sizes that the plan names.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the numbers, and a bad count does not give a negative pool.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: 64 for no board, the piles plus 16 otherwise, and 16 for a negative count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThePoolHoldsTheFirstBoardPlusSpare()
    {
        Assert.Equal(64, WarmPool.Stacks(null));
        Assert.Equal(16, WarmPool.Stacks(0));
        Assert.Equal(58, WarmPool.Stacks(42));
        Assert.Equal(16, WarmPool.Stacks(-5));
    }

    /// <summary>The warm-up's colors are Neutral's and then each seat's.</summary>
    [Fact]
    public void TheColorsAreNeutralsAndThenEachSeats()
    {
        IReadOnlyList<RgbColor> colors = WarmPool.Colors(3);
        Assert.Equal(
            [SeatPalettes.Of(Owner.Neutral).Map, SeatPalettes.Of(new SeatId(1)).Map, SeatPalettes.Of(new SeatId(2)).Map, SeatPalettes.Of(new SeatId(3)).Map],
            colors);
    }
}
