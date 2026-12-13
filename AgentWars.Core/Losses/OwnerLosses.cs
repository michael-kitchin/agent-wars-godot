using AgentWars.Core.State;

namespace AgentWars.Core.Losses;

/// <summary>What one owner lost in a turn.</summary>
/// <remarks>
/// <para>Purpose: One entry of the reference's byOwner record.</para>
/// <para>When to use: In a turn's loss summary.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Owner">The owner.</param>
/// <param name="Summary">Its losses by cause.</param>
public sealed record OwnerLosses(Owner Owner, PlayerLossSummary Summary);
