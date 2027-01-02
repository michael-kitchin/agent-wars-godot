using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.Replies;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Memories;

/// <summary>Tests that a dummy word in place of a broadcast is treated as no broadcast.</summary>
/// <remarks>
/// <para>Purpose: A model wrote "placeholder" as its broadcast on many battle beats, and the game showed and stored it.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Filler is dropped from a reply and from a match file, and real broadcasts stay, short ones included.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BroadcastFillerTests
{
    /// <summary>A reply whose whole broadcast is filler has no broadcast.</summary>
    /// <param name="text">The text of the field.</param>
    [Theory]
    [InlineData("placeholder")]
    [InlineData(" Placeholder. ")]
    [InlineData("<broadcast>")]
    [InlineData("[placeholder]")]
    [InlineData("x")]
    [InlineData("...")]
    [InlineData("…")]
    [InlineData("N/A")]
    [InlineData("")]
    public void FillerIsNoBroadcast(string text) => Assert.Equal(string.Empty, ReplyReader.CleanPropaganda(text));

    /// <summary>A real broadcast stays as it was written, also when it is short or holds a dummy word.</summary>
    /// <param name="text">The text of the field.</param>
    [Theory]
    [InlineData("Hold.")]
    [InlineData("No!")]
    [InlineData("勝")]
    [InlineData("None shall pass.")]
    [InlineData("Their promises are a placeholder for peace.")]
    public void ARealBroadcastStays(string text) => Assert.Equal(text, ReplyReader.CleanPropaganda(text));

    /// <summary>Filler that an earlier version stored is left out when the file is read, and a beat keeps its strategy.</summary>
    [Fact]
    public void StoredFillerIsLeftOutWhenAMatchIsRead()
    {
        GameMap map = StoredStates.Map("caribbean");
        MatchState state = StoredLoadStates.BattleFacts();
        SeatId seat = state.Seats[1].Id;
        var battle = new BattleId("tb-filler");
        state = state.WithSeat(seat, own => own with
        {
            Memory = own.Memory with
            {
                Broadcasts = [new Broadcast(1, "placeholder"), new Broadcast(2, "We stand.")],
                BattleBeats = [new BattleBeatEntry(battle, 1, "Hold the left.", "placeholder") { StrategicTurn = 2 }, new BattleBeatEntry(battle, 2, null, "Onward.") { StrategicTurn = 2 }],
            },
        });

        CommanderMemory read = StoredStates.RoundTrip(map, state).Seats[1].Memory;

        Assert.Equal([new Broadcast(2, "We stand.")], read.Broadcasts);
        Assert.Equal(["", "Onward."], read.BattleBeats.Select(entry => entry.Propaganda));
        Assert.Equal("Hold the left.", read.BattleBeats[0].Strategy);
    }
}
