using System.Text.Json;
using AgentWars.Core.Consultations;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.Storage.Records;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Recording;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Recording;

/// <summary>Plays model-led seats against a fake model and reads back the summaries the recorder kept.</summary>
/// <remarks>
/// <para>Purpose: Proves a run's summary has its counts and no free text, that a cancelled or failed run still has one, and that a provider's words are not kept.</para>
/// <para>When to use: Run it after a change to the consultation log or the model commander.</para>
/// <para>Expected outcome: Each test passes. Only made-up text and a made-up key are used.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The shared map.</param>
public sealed class ConsultationRecordingTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Stands in the model's reply, and must appear in no record.</summary>
    private const string Marker = "SECRET-MARKER-91";

    /// <summary>A valid reply with the marker as its strategy.</summary>
    private const string Reply = $$"""{"strategy":"{{Marker}}","propaganda":"","orders":[]}""";

    /// <summary>Writes every recorded payload as one text.</summary>
    private static string AllPayloads(RecordingMatchStore store) =>
        string.Concat(store.Steps.SelectMany(step => step.Records).Select(record => JsonSerializer.Serialize(record.Payload, record.Payload.GetType(), ViewJson.Options)));

    /// <summary>Lists the recorded summaries.</summary>
    private static ConsultSummary[] Summaries(RecordingMatchStore store) =>
        [.. store.Steps.SelectMany(step => step.Records).Where(record => record.Type == RecordTypes.Consultation).Select(record => (ConsultSummary)record.Payload)];

    /// <summary>Readies the first turn for each client.</summary>
    private static async Task ReadyBothAsync(params TestClient[] clients)
    {
        foreach (TestClient client in clients)
        {
            await client.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        }
    }

    /// <summary>Says whether a summary belongs to the orders run of turn 1. The next turn has a run of its own.</summary>
    private static bool IsFirstOrders(ConsultSummary summary) => summary.Kind == ConsultKind.Orders && summary.Place.Turn == 1;

    /// <summary>Waits for the summary of a run that was stopped.</summary>
    /// <remarks>
    /// <para>Purpose: The turn goes on without a stopped run, so its summary can come after the turn's step and then waits for the next write. The notes cause such writes.</para>
    /// <para>When to use: On turn 2, after the run of turn 1 was stopped.</para>
    /// <para>Expected outcome: The only summary of that run.</para>
    /// <para>Exceptions: Fails when the run left no summary or more than one.</para>
    /// </remarks>
    /// <param name="harness">The running session.</param>
    /// <param name="writer">The client of seat 1.</param>
    private static async Task<ConsultSummary> StoppedRunAsync(ModelSessionHarness harness, TestClient writer)
    {
        for (int note = 1; !Summaries(harness.Store).Any(IsFirstOrders); note++)
        {
            string text = $"Note {note}.";
            await writer.SendAsync(new StageMessageRequest(2, new SeatId(2), text));
            await harness.WaitUntilAsync(() => harness.Store.States[^1].Diplomacy.Drafts.Any(draft => draft.Text == text));
        }

        return Assert.Single(Summaries(harness.Store), IsFirstOrders);
    }

    /// <summary>A finished run has its counts, and the file holds no reply text and no prompt line.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the summary carries tokens, cost and calls, and nothing the model said or was told.</para>
    /// <para>When to use: Run it after a change to the summary.</para>
    /// <para>Expected outcome: One summary for the seat with its usage, and no marker in any payload.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFinishedRunHasItsCountsAndNoText()
    {
        var calls = new FakeModelCalls((_, _, _) => Task.FromResult(ChatResult.Success(new ChatCompletion { Content = Reply, HasMessage = true, Usage = new ChatUsage(0.002, 150, 20, 5, 0) })));
        await using var harness = new ModelSessionHarness(maps.Map, "HHA", calls);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await harness.WaitUntilAsync(() => harness.Match.State.Seats[2].Memory.LastConsultationTurn == 1);
        await ReadyBothAsync(first, second);
        await first.WaitForViewAsync(update => update.View.TurnNumber == 2);

        ConsultSummary summary = Assert.Single(Summaries(harness.Store), IsFirstOrders);

        Assert.Equal(new SeatId(3), summary.Seat);
        Assert.Equal("Finished", summary.End.Outcome);
        Assert.True(summary.Spend.Calls >= 1);
        Assert.True(summary.Spend.TokensIn >= 150);
        Assert.True(summary.Spend.Cost >= 0.002);
        Assert.Equal(1, summary.Place.Turn);
        string everything = AllPayloads(harness.Store);
        Assert.DoesNotContain(Marker, everything, StringComparison.Ordinal);
        Assert.DoesNotContain("You are the commander", everything, StringComparison.Ordinal);
    }

    /// <summary>A failed run keeps its status and not the provider's words.</summary>
    /// <remarks>
    /// <para>Purpose: Proves an error text that could name an account is not kept, while its HTTP status is.</para>
    /// <para>When to use: Run it after a change to the summary.</para>
    /// <para>Expected outcome: A summary with the status 401 and a failed outcome, and no account text in any payload.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFailedRunKeepsItsStatusAndNotTheProvidersWords()
    {
        var calls = new FakeModelCalls((_, _, _) => Task.FromResult(ChatResult.Failure("account ACCOUNT-NAME-77 was refused", 401)));
        await using var harness = new ModelSessionHarness(maps.Map, "HHA", calls);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await harness.WaitUntilAsync(() => calls.Calls >= 1);
        await ReadyBothAsync(first, second);
        await first.WaitForViewAsync(update => update.View.TurnNumber == 2);

        ConsultSummary summary = Assert.Single(Summaries(harness.Store), IsFirstOrders);

        Assert.Equal(401, summary.End.HttpStatus);
        Assert.NotEqual("Finished", summary.End.Outcome);
        Assert.DoesNotContain("ACCOUNT-NAME-77", AllPayloads(harness.Store), StringComparison.Ordinal);
    }

    /// <summary>A cancelled run leaves one summary.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a run that was stopped is still reported, in a <c>finally</c>.</para>
    /// <para>When to use: Run it after a change to the model commander.</para>
    /// <para>Expected outcome: One summary with the outcome <c>Cancelled</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ACancelledRunLeavesOneSummary()
    {
        var calls = new FakeModelCalls(async (_, _, token) =>
        {
            await Task.Delay(Timeout.Infinite, token);
            return ChatResult.Failure("unreachable", 500);
        });
        await using var harness = new ModelSessionHarness(maps.Map, "HHA", calls);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await harness.WaitUntilAsync(() => calls.Calls >= 1);

        await harness.Session.CancelCommanderAsync(new SeatId(3));
        await ReadyBothAsync(first, second);
        await first.WaitForViewAsync(update => update.View.TurnNumber == 2);

        ConsultSummary summary = await StoppedRunAsync(harness, first);
        Assert.Equal("Cancelled", summary.End.Outcome);
    }

    /// <summary>A run that passes its deadline leaves one summary.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a run that the pool stopped for taking too long is still reported once, with no text.</para>
    /// <para>When to use: Run it after a change to the pool's deadline or to the model commander.</para>
    /// <para>Expected outcome: One summary for the seat, ended without finishing, and no provider words in any payload. The clock is moved by hand, so no real time passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ARunThatPassesItsDeadlineLeavesOneSummary()
    {
        var clock = new AgentWars.Core.Tests.Support.ManualTimeProvider();
        var calls = new FakeModelCalls(async (_, _, token) =>
        {
            await Task.Delay(Timeout.Infinite, token);
            return ChatResult.Failure("unreachable", 500);
        });
        await using var harness = new ModelSessionHarness(maps.Map, "HHA", calls, new ModelSessionSetup { Time = clock });
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await harness.WaitUntilAsync(() => calls.Calls >= 1);
        await harness.WaitUntilAsync(() => clock.WaitingTimers > 0);

        clock.Advance(AgentWars.Core.Commanders.CommanderPool.ModelDeadline + TimeSpan.FromSeconds(1));
        await ReadyBothAsync(first, second);
        await first.WaitForViewAsync(update => update.View.TurnNumber == 2);

        ConsultSummary summary = await StoppedRunAsync(harness, first);
        Assert.Equal(new SeatId(3), summary.Seat);
        Assert.NotEqual("Finished", summary.End.Outcome);
        Assert.DoesNotContain("unreachable", AllPayloads(harness.Store), StringComparison.Ordinal);
    }
}
