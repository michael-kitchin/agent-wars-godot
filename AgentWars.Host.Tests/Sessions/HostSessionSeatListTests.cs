using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Views;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests that one loop plays every seat list, with only the list changing.</summary>
/// <remarks>
/// <para>Purpose: Proves that adding a seat, human or AI, needs no change outside the seat list.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HostSessionSeatListTests
{
    /// <summary>Seat lists of two, three and four seats, written as H for human and A for AI.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the theory below its cases.</para>
    /// <para>When to use: Read by the theory.</para>
    /// <para>Expected outcome: Human with AI, AI with AI, three humans, human with two AIs, and two humans with two AIs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static TheoryData<string> SeatCodes => ["HA", "AA", "HHH", "HAA", "HHAA"];

    /// <summary>Ten turns play to the end for each seat list.</summary>
    /// <remarks>
    /// <para>Purpose: Proves every player and the session end after ten turns.</para>
    /// <para>When to use: Run it after a change to the session loop.</para>
    /// <para>Expected outcome: Each human's final view is turn 11, and so is the session's state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seatCode">The seat list.</param>
    [Theory]
    [MemberData(nameof(SeatCodes))]
    public Task PlaysTenTurnsForEverySeatList(string seatCode) => CheckTenTurnsAsync(seatCode, null);

    /// <summary>Plays ten turns for a seat list and checks every player and the session.</summary>
    /// <remarks>
    /// <para>Purpose: Shares the check between the in-process and socket tests.</para>
    /// <para>When to use: Called by the tests of each transport.</para>
    /// <para>Expected outcome: Each human's final view is turn 11, and so is the session's state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seatCode">The seat list.</param>
    /// <param name="topology">How clients reach the session, or null for in process.</param>
    internal static async Task CheckTenTurnsAsync(string seatCode, ITestTopology? topology)
    {
        await using var harness = new SessionTestHarness(seatCode, topology: topology);
        Task<SeatView>[] players = [.. Enumerable.Range(1, seatCode.Length).Where(number => seatCode[number - 1] == 'H').Select(harness.PlayAsync)];

        GameState final = await harness.Running;
        SeatView[] views = await Task.WhenAll(players);

        Assert.Equal(11, final.TurnNumber);
        Assert.All(views, view => Assert.Equal(11, view.TurnNumber));
        Assert.Equal(seatCode.Count(letter => letter == 'H'), views.Length);
    }

    /// <summary>Two runs of the same seat list and seed end in the same state.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a seed replays a match, whatever order messages arrive in.</para>
    /// <para>When to use: Run it after a change to the session loop.</para>
    /// <para>Expected outcome: Equal unit cells and the same last roll.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task SameSeedGivesSameResult()
    {
        GameState first = await PlayHumanWithAiAsync();
        GameState second = await PlayHumanWithAiAsync();

        Assert.Equal(first.Units.Select(unit => (unit.Id, unit.Cell)), second.Units.Select(unit => (unit.Id, unit.Cell)));
        Assert.Equal(first.LastRoll, second.LastRoll);
    }

    /// <summary>Plays a human seat and an AI seat with seed 7.</summary>
    /// <remarks>
    /// <para>Purpose: Shares the setup of the same-seed test.</para>
    /// <para>When to use: Called twice by the test above.</para>
    /// <para>Expected outcome: The final state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static async Task<GameState> PlayHumanWithAiAsync()
    {
        await using var harness = new SessionTestHarness("HA", seed: 7);
        Task<SeatView> player = harness.PlayAsync(1);
        GameState final = await harness.Running;
        await player;
        return final;
    }
}
