using AgentWars.Core.Orders;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.Storage;
using AgentWars.Host.Protocol;
using AgentWars.Host.Replay;
using AgentWars.Host.Runner;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Replay;

/// <summary>Tests the handle that lets the host player save a copy and read steps of a running match.</summary>
/// <remarks>
/// <para>Purpose: Proves that a copy can be saved and a step read while the match runs, and that both calls fail after the match is disposed.</para>
/// <para>When to use: Run it after a change to the local match or the file access.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MatchFileAccessTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Starts a match of one human and one scripted seat and plays its first turn.</summary>
    private async Task<LocalMatch> StartAndPlayAsync(string folder, CancellationToken token)
    {
        var request = new LocalMatchRequest([new SeatRequest(SeatKind.Human), new SeatRequest(SeatKind.Ai)], 1, folder);
        LocalMatch match = await LocalMatch.StartAsync(request, maps.Map, token);
        await match.Client.SendAsync(new ClaimSeatRequest(new SeatId(1)), token);
        await match.Client.SendAsync(new ReadyRequest(1, OrderSet.Empty), token);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
        limit.CancelAfter(TimeSpan.FromMinutes(5));
        while (await match.Client.ReceiveAsync(limit.Token) is { } message)
        {
            if (message is SeatViewUpdate { View.TurnNumber: 2 })
            {
                break;
            }
        }

        return match;
    }

    /// <summary>A copy is saved and a step is read while the match runs, and both fail after disposal.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the handle works over the open file and stops with the match.</para>
    /// <para>When to use: Run it after a change to the file access.</para>
    /// <para>Expected outcome: The copy opens with the inspector, the step is turn 1, and a call after disposal throws a storage exception.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ACopyIsSavedAndAStepIsReadWhileTheMatchRunsAndBothFailAfterDisposal()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        using var folder = new TemporaryFolder();
        string copy = Path.Combine(folder.Path, "copy.agentwars");
        MatchFileAccess files;
        await using (LocalMatch match = await StartAndPlayAsync(folder.Path, token))
        {
            files = match.Files;

            await files.SaveCopyAsync(copy, token);
            var steps = await files.TimelineAsync(token);
            ReplayStep step = await files.StepAsync(steps[0], token);

            Assert.True(MatchFileInspector.Inspect(copy).TurnNumber >= 2);
            Assert.Contains(steps, named => named.Turn == 1);
            Assert.Equal(1, step.Turn);
        }

        await Assert.ThrowsAsync<MatchStorageException>(() => files.TimelineAsync(token));
        await Assert.ThrowsAsync<MatchStorageException>(() => files.SaveCopyAsync(copy + "2", token));
    }
}
