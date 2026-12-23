using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Messages;

namespace AgentWars.Presentation.Tests.Messages;

/// <summary>Tests which words a replay step shows.</summary>
/// <remarks>
/// <para>Purpose: Proves that a turn step shows only its turn's own words, and a beat step only those of its battle and beat.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReplayDispatchesTests
{
    private static readonly SeatId Two = new(2);

    private static CommanderDispatch Words(int turn, string text) => new(Two, turn, text, null, []);

    private static CommanderDispatch Battle(int turn, string battle, int beat, string text) =>
        new(Two, turn, null, null, [new SpokenLine(new SeatId(1), text)]) { InBattle = true, BattleId = battle, Beat = beat };

    /// <summary>A turn step keeps its own turn's words and leaves out other turns, battles and silence.</summary>
    [Fact]
    public void ATurnStepShowsOnlyItsTurn()
    {
        CommanderDispatch own = Words(3, "now");
        ImmutableArray<CommanderDispatch> all = [Words(2, "before"), own, Battle(3, "tb-1", 1, "fight"), new CommanderDispatch(Two, 3, null, null, [])];

        Assert.Equal([own], ReplayDispatches.ForTurn(all, 3));
        Assert.Empty(ReplayDispatches.ForTurn(all, 4));
    }

    /// <summary>A beat step keeps the lines of its battle and beat only.</summary>
    [Fact]
    public void ABeatStepShowsOnlyItsBattleAndBeat()
    {
        CommanderDispatch own = Battle(3, "tb-1", 2, "second");
        ImmutableArray<CommanderDispatch> all = [Battle(3, "tb-1", 1, "first"), own, Battle(3, "tb-2", 2, "other"), Words(3, "turn")];

        Assert.Equal([own], ReplayDispatches.ForBeat(all, "tb-1", 2));
    }
}
