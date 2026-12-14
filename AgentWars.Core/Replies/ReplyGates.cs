using System.Collections.Immutable;

namespace AgentWars.Core.Replies;

/// <summary>Which parts of a reply the consultation may apply.</summary>
/// <remarks>
/// <para>Purpose: A consultation with the orders group off applies no operation, posture or campaign target, one with the memory group off applies no memory update, and a battle applies neither.</para>
/// <para>When to use: Built once for each consultation, from its tool groups.</para>
/// <para>Expected outcome: A value that never changes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="OrdersEnabled">True when the orders tool group is on.</param>
/// <param name="MemoryEnabled">True when the memory tool group is on.</param>
/// <param name="Tactical">True in a battle.</param>
public sealed record ReplyGates(bool OrdersEnabled, bool MemoryEnabled, bool Tactical)
{
    /// <summary>Gets a value that says the strategic choices (operations, posture, campaign target) apply.</summary>
    /// <remarks>The reference applies them only outside a battle, and only with the orders group on.</remarks>
    public bool StrategicChoices => OrdersEnabled && !Tactical;

    /// <summary>The numbers of the messages that the situation showed as new.</summary>
    /// <remarks>
    /// <para>Purpose: A reply that is applied marks exactly these messages as seen.</para>
    /// <para>When to use: Read when the consultation is marked as done.</para>
    /// <para>Expected outcome: Empty when the Messages section was not shown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<int> SeenMessageIds { get; init; } = [];
}
