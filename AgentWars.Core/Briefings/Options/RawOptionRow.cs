using AgentWars.Core.Geometry;

namespace AgentWars.Core.Briefings.Options;

/// <summary>One possible action of one unit on one hex.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>RawPossibleActionRow</c>, a row before rows of one unit and hex are merged.</para>
/// <para>When to use: By <see cref="OptionRows"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Bucket">The partition of the hex.</param>
/// <param name="UnitId">The unit's ID text.</param>
/// <param name="Action">The action name.</param>
/// <param name="Target">The hex.</param>
/// <param name="Distance">The grid distance, or 999 when none can be measured.</param>
/// <param name="EnemySummary">The Target Units text.</param>
/// <param name="Features">The infrastructure text.</param>
/// <param name="EnemyUnitCount">The enemy units on the hex.</param>
/// <param name="UrbanCells">The urban cells of the hex.</param>
public sealed record RawOptionRow(OptionBucket Bucket, string UnitId, string Action, HexCell Target, int Distance, string EnemySummary, string Features, int EnemyUnitCount, int UrbanCells);
