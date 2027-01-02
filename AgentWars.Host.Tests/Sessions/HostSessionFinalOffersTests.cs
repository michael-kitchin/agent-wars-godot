using AgentWars.Core.Battles;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Host.Protocol;
using AgentWars.Host.Saving;
using AgentWars.Host.Tests.Sessions.Battles;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests the end of a match whose last turn waits for battle offers to be answered.</summary>
/// <remarks>
/// <para>Purpose: Answering the last offer resolves the turn and ends the match inside one request, which once left the turn and its result out of the match file.</para>
/// <para>When to use: Run it after a change to the turn cycle or the session loop.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The loaded maps.</param>
public sealed class HostSessionFinalOffersTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>The settings that offer a person every battle.</summary>
    /// <remarks>
    /// <para>Purpose: The last turn must end in an offer.</para>
    /// <para>When to use: By the test.</para>
    /// <para>Expected outcome: Battles for people on, and none between AI sides.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly BattleSettings Every = new(AiOnlyBattles.None, null, HumanBattles.Every);

    /// <summary>The last turn and the result are written to the match file and reach the player.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that a finished match loads and replays as finished.</para>
    /// <para>When to use: Run it after a change to the turn cycle.</para>
    /// <para>Expected outcome: The player is sent the turn's playback, and the file is marked finished on the turn after it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ALastTurnThatWaitedForOfferAnswersIsRecorded()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        using var folder = new TemporaryFolder();
        await using MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, maps.Map, token);
        MatchState Prepare(MatchState opening)
        {
            MatchState state = BattleScenes.Contested(maps.Map, opening, Every, 1, 2);
            return state with { Settings = state.Settings with { Victory = new VictorySettings(VictoryRule.MostCityHexesAtTurnLimit, state.TurnNumber) } };
        }

        await using (var harness = new SessionTestHarness(maps.Map, "HA", store: database, prepare: Prepare))
        {
            await using TestClient client = await harness.ConnectSeatedClientAsync(1);
            SeatViewUpdate first = await client.WaitForViewAsync(_ => true);
            await client.SendAsync(new ReadyRequest(first.View.TurnNumber, OrderSet.Empty));
            BattleOfferUpdate offer = await client.WaitForAsync<BattleOfferUpdate>(_ => true);

            await client.SendAsync(new BattleChoiceRequest(offer.TurnNumber, null));
            await harness.Running;

            await client.WaitForAsync<MatchEnded>(_ => true);
            Assert.Contains(client.Received, message => message is TurnPlayed);
        }

        await database.DisposeAsync();
        MatchFileHeader header = MatchFileInspector.Inspect(database.FilePath);
        Assert.True(header.IsFinished);
        Assert.Equal(2, header.TurnNumber);
    }
}
