using System.Collections.Immutable;
using AgentWars.Core.Edits;

namespace AgentWars.Host.Protocol;

/// <summary>Turns the edits of one change into the requests that carry them.</summary>
/// <remarks>
/// <para>Purpose: The client's multi-hex sends and the scripted players group their edits by one rule, so both send what the host expects.</para>
/// <para>When to use: For edits that are sent together. A single edit of one panel goes as an <see cref="EditRequest"/> without this.</para>
/// <para>Expected outcome: Requests that carry the edits in their order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class EditRequests
{
    /// <summary>The most weight of one batch, where an edit weighs one plus the entries of its queue.</summary>
    /// <remarks>
    /// <para>Purpose: The socket transport refuses a line over its limit (<see cref="Transports.SocketLimits.MaxLineBytes"/>), and a long template on many hexes would pass it.</para>
    /// <para>When to use: By <see cref="Group"/>.</para>
    /// <para>Expected outcome: 8192, which keeps the heaviest batch well under the line limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxBatchWeight = 8192;

    /// <summary>Groups edits into requests.</summary>
    /// <remarks>
    /// <para>Purpose: Each run of consecutive edits that a batch may hold (<see cref="EditBatchRequest.Holds"/>) becomes batches, a run of one included. A run is split before it passes <see cref="EditBatchRequest.MaxEdits"/> edits or <see cref="MaxBatchWeight"/> in weight, and an edit heavier than the weight on its own goes alone. Every other edit becomes an <see cref="EditRequest"/>.</para>
    /// <para>When to use: See the class.</para>
    /// <para>Expected outcome: The requests in the edits' order, and none for no edits.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the edits are null.</para>
    /// </remarks>
    /// <param name="turnNumber">The turn the edits are for.</param>
    /// <param name="edits">The edits, in order.</param>
    public static ImmutableArray<ClientMessage> Group(int turnNumber, IEnumerable<SeatEdit> edits)
    {
        ArgumentNullException.ThrowIfNull(edits);
        ImmutableArray<ClientMessage>.Builder requests = ImmutableArray.CreateBuilder<ClientMessage>();
        ImmutableArray<SeatEdit>.Builder run = ImmutableArray.CreateBuilder<SeatEdit>();
        int weight = 0;

        void Close()
        {
            if (run.Count > 0)
            {
                requests.Add(new EditBatchRequest(turnNumber, run.ToImmutable()));
                run.Clear();
                weight = 0;
            }
        }

        foreach (SeatEdit edit in edits)
        {
            if (!EditBatchRequest.Holds(edit))
            {
                Close();
                requests.Add(new EditRequest(turnNumber, edit));
                continue;
            }

            int added = 1 + (edit is SetQueueEdit { Entries.IsDefault: false } queue ? queue.Entries.Length : 0);
            if (run.Count == EditBatchRequest.MaxEdits || weight + added > MaxBatchWeight)
            {
                Close();
            }

            run.Add(edit);
            weight += added;
        }

        Close();
        return requests.ToImmutable();
    }
}
