using AgentWars.Core.Geometry;

namespace AgentWars.Core.Briefings.Options;

/// <summary>The actions of one unit on one hex, merged.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>PossibleActionTableRow</c>.</para>
/// <para>When to use: By the best options table.</para>
/// <para>Expected outcome: An immutable value. <c>Actions</c> is the action names joined with a comma and a space, in a fixed order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Bucket">The best partition of the merged rows.</param>
/// <param name="UnitId">The unit's ID text.</param>
/// <param name="Actions">The action names.</param>
/// <param name="Target">The hex.</param>
/// <param name="Distance">The grid distance.</param>
/// <param name="EnemySummary">The Target Units text.</param>
/// <param name="Features">The infrastructure text.</param>
/// <param name="EnemyUnitCount">The enemy units on the hex.</param>
/// <param name="UrbanCells">The urban cells of the hex.</param>
public sealed record OptionTableRow(OptionBucket Bucket, string UnitId, string Actions, HexCell Target, int Distance, string EnemySummary, string Features, int EnemyUnitCount, int UrbanCells);
