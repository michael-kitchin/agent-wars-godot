using System.Collections.Immutable;
using AgentWars.Core.Geometry;

namespace AgentWars.Core.Production;

/// <summary>A hex whose queue paused.</summary>
/// <remarks>
/// <para>Purpose: Pairs a hex with the reasons that its queue paused.</para>
/// <para>When to use: In the production report.</para>
/// <para>Expected outcome: An immutable value with at least one reason.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The strategic hex.</param>
/// <param name="Reasons">The reasons, in the reference's order.</param>
public sealed record QueuePause(HexCell Cell, ImmutableArray<QueuePauseReason> Reasons);
