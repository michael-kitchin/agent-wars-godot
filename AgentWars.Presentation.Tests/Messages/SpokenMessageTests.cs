using AgentWars.Core.Seats;
using AgentWars.Presentation.Messages;

namespace AgentWars.Presentation.Tests.Messages;

/// <summary>Tests which battle messages get the battle and beat that are open.</summary>
/// <remarks>
/// <para>Purpose: After a load the host sends the whole history again, and an old battle's line must not be filed under the battle that is open now.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SpokenMessageTests
{
    private static readonly BattlePlace Open = new("tb-2", 5, 7);

    /// <summary>Only a live battle line of the open battle's turn is placed in it.</summary>
    /// <param name="inBattle">Whether the line came from a battle.</param>
    /// <param name="turn">The line's turn.</param>
    /// <param name="isHistory">Whether the line is history.</param>
    /// <param name="placed">Whether it gets the battle and beat.</param>
    [Theory]
    [InlineData(true, 7, false, true)]
    [InlineData(true, 7, true, false)]
    [InlineData(true, 6, false, false)]
    [InlineData(false, 7, false, false)]
    public void OnlyALiveLineOfTheOpenBattleIsPlaced(bool inBattle, int turn, bool isHistory, bool placed)
    {
        var line = new SpokenMessage(new SeatId(2), new SeatId(1), turn, "A word.") { InBattle = inBattle };

        SpokenMessage result = line.PlacedIn(Open, isHistory);

        Assert.Equal(placed ? "tb-2" : null, result.BattleId);
        Assert.Equal(placed ? 5 : null, result.Beat);
        Assert.Equal(inBattle, result.InBattle);
    }

    /// <summary>With no battle known, a battle line names none.</summary>
    [Fact]
    public void WithNoBattleKnownALineNamesNone()
    {
        var line = new SpokenMessage(new SeatId(2), new SeatId(1), 7, "A word.") { InBattle = true };

        Assert.Null(line.PlacedIn(null, false).BattleId);
    }
}
