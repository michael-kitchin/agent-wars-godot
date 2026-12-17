using System.Collections.Immutable;

namespace AgentWars.Core.Battles.Movement;

/// <summary>The road and railway sides of one battle cell, indexed by the cell's neighbor slots.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>TacticalTransportMasks</c>. Slot i is the i-th neighbor of <c>gridDisk(cell, 1)</c> without the cell itself.</para>
/// <para>When to use: In the road and railway links, the march cost and the march planner.</para>
/// <para>Expected outcome: Two flag arrays of the same length. A mask whose length differs from the cell's neighbor count is ignored by every check.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Road">The sides that carry a road.</param>
/// <param name="Rail">The sides that carry a railway.</param>
public sealed record TransportMasks(ImmutableArray<bool> Road, ImmutableArray<bool> Rail);
