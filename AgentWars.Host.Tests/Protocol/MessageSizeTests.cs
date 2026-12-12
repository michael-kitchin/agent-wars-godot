using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Protocol;

/// <summary>Tests that the biggest view fits the socket's line limit with room to spare.</summary>
/// <remarks>
/// <para>Purpose: A view of a global match is larger than the old 64 KB limit, so this proves the 1 MB limit is generous for the largest match the host can start.</para>
/// <para>When to use: Runs with the host tests. It loads the global map, the only host test that does.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MessageSizeTests
{
    /// <summary>A six-seat global match with fog off and the largest unit caps gives views below half the limit.</summary>
    /// <remarks>
    /// <para>Purpose: With fog off every seat is told every unit and the controller of every hex, which is the biggest view the host sends.</para>
    /// <para>When to use: Run it after a change to the view or to the line limit.</para>
    /// <para>Expected outcome: The largest encoded update, with every seat's status, is smaller than half of <see cref="SocketLimits.MaxLineBytes"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LargestViewIsBelowHalfTheLineLimit()
    {
        GameMap map = GameMapLoader.Load(PackFolder.Root(), MapCatalog.GlobalId);
        var settings = new MatchSettings(GameSize.Large, new VictorySettings(VictoryRule.LastSideStanding, null), false);
        SeatList seats = SeatList.Create(SeatKind.Human, SeatKind.Ai, SeatKind.Human, SeatKind.Ai, SeatKind.Human, SeatKind.Ai);
        var request = new NewMatchRequest(settings, [.. seats.Seats.Select(seat => new SeatRequest(seat.Kind))], 1);
        MatchState state = MatchSetup.Create(map, request, new SeededRandomSources());
        ImmutableArray<SeatStatus> statuses = [.. seats.Seats.Select(seat => new SeatStatus(seat.Id, seat.Kind, seat.Nickname, SeatPhase.Planning))];

        int largest = seats.Seats.Max(seat => MessageCodec.Encode<HostMessage>(new SeatViewUpdate(MatchViewProjection.For(map, state, seat.Id), statuses)).Length);

        Assert.True(largest < SocketLimits.MaxLineBytes / 2, $"The largest view takes {largest} bytes.");
    }
}
