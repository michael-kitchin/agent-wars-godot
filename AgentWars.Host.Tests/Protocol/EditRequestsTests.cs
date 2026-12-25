using System.Collections.Immutable;
using AgentWars.Core.Edits;
using AgentWars.Core.Geometry;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.Units;
using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Protocol;

/// <summary>Tests how edits are grouped into requests.</summary>
/// <remarks>
/// <para>Purpose: The order must stay, and no batch may be too long for the transport.</para>
/// <para>When to use: After a change to the grouping or to the batch bounds.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class EditRequestsTests
{
    private static readonly HexCell Cell = HexCell.Parse("83391afffffffff");

    private static readonly SeatEdit Keep = new KeepBuildingEdit(Cell, true);

    private static readonly SeatEdit Cancel = new CancelOrderEdit(new UnitId(new SideCode(SeatKind.Human, 1), UnitType.Infantry, 1));

    /// <summary>A mixed list keeps its order, with the other kinds alone between the batches.</summary>
    [Fact]
    public void AMixedListKeepsItsOrder()
    {
        ImmutableArray<ClientMessage> requests = EditRequests.Group(2, [Keep, Keep, Cancel, Queue(1)]);

        Assert.Equal([typeof(EditBatchRequest), typeof(EditRequest), typeof(EditBatchRequest)], requests.Select(request => request.GetType()));
        Assert.Equal([Keep, Keep], ((EditBatchRequest)requests[0]).Edits);
        Assert.Equal(new EditRequest(2, Cancel), requests[1]);
    }

    /// <summary>One queue edit is a batch of one.</summary>
    [Fact]
    public void ARunOfOneIsABatch()
    {
        var batch = Assert.IsType<EditBatchRequest>(Assert.Single(EditRequests.Group(2, [Queue(1)])));

        Assert.Single(batch.Edits);
    }

    /// <summary>More edits than a batch holds make two.</summary>
    [Fact]
    public void ALongRunSplitsAtTheCount()
    {
        ImmutableArray<ClientMessage> requests = EditRequests.Group(2, Enumerable.Repeat(Keep, EditBatchRequest.MaxEdits + 1));

        Assert.Equal([EditBatchRequest.MaxEdits, 1], requests.Select(request => ((EditBatchRequest)request).Edits.Length));
    }

    /// <summary>Queues whose entries pass the weight split there.</summary>
    [Fact]
    public void HeavyQueuesSplitAtTheWeight()
    {
        int fit = EditRequests.MaxBatchWeight / 101;

        ImmutableArray<ClientMessage> requests = EditRequests.Group(2, Enumerable.Repeat(Queue(100), fit + 1));

        Assert.Equal([fit, 1], requests.Select(request => ((EditBatchRequest)request).Edits.Length));
    }

    /// <summary>The heaviest batches encode under the transport's line limit.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(100)]
    public void TheHeaviestBatchFitsOneLine(int entries)
    {
        ImmutableArray<ClientMessage> requests = EditRequests.Group(2, Enumerable.Repeat(Queue(entries), EditBatchRequest.MaxEdits));

        Assert.All(requests, request => Assert.True(MessageCodec.Encode(request).Length < SocketLimits.MaxLineBytes));
    }

    /// <summary>No edits give no requests.</summary>
    [Fact]
    public void NoEditsGiveNothing() => Assert.Empty(EditRequests.Group(2, []));

    // A queue of the item with the longest name on a 15-character hex.
    private static SetQueueEdit Queue(int entries) => new SetQueueEdit(Cell, [.. Enumerable.Repeat(new QueueEntry(QueueItem.Fortification, 99), entries)]);
}
