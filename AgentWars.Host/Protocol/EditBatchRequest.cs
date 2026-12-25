using System.Collections.Immutable;
using AgentWars.Core.Edits;

namespace AgentWars.Host.Protocol;

/// <summary>Changes the build queues and Keep building of many hexes at once.</summary>
/// <remarks>
/// <para>Purpose: A change to the multi-hex build pop-up is one request, so the host answers it with one view and not one for each hex.</para>
/// <para>When to use: While the seat is not Ready, for edits that <see cref="Holds"/> accepts. A single edit is still an <see cref="EditRequest"/>.</para>
/// <para>Expected outcome: The request is checked once and refused whole when it fails that check. Otherwise the edits apply one by one in order, each as a single edit would, and the seat gets one view. When some edits could not apply in full it gets one rejection with the first refusal's text before that view.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TurnNumber">The turn the edits are for.</param>
/// <param name="Edits">The edits, in the order to apply.</param>
public sealed record EditBatchRequest(int TurnNumber, ImmutableArray<SeatEdit> Edits) : ClientMessage
{
    /// <summary>The most edits of one batch.</summary>
    /// <remarks>
    /// <para>Purpose: A seat cannot usefully change more hexes than a map has, and this is at least the global map's hex count. A regional map can have more hexes, so a client splits a longer run into several batches.</para>
    /// <para>When to use: By the host's check and by the client's grouping.</para>
    /// <para>Expected outcome: 4096.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxEdits = 4096;

    /// <summary>Tells whether a batch may hold an edit.</summary>
    /// <remarks>
    /// <para>Purpose: A batch holds only the edits of the multi-hex build pop-up. Each changes only what its own seat sees, so the batch answers that seat alone.</para>
    /// <para>When to use: By the host's check and by the client's grouping.</para>
    /// <para>Expected outcome: True for a build queue or Keep building edit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="edit">The edit, or null.</param>
    public static bool Holds(SeatEdit? edit) => edit is SetQueueEdit or KeepBuildingEdit;
}
