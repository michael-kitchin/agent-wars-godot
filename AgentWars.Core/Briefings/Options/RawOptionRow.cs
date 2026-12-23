using AgentWars.Core.Geometry;

namespace AgentWars.Core.Briefings.Options;

/// <summary>One possible action of one unit on one hex.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>RawPossibleActionRow</c>, a row before rows of one unit and hex are merged.</para>
/// <para>When to use: By <see cref="OptionRows"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record RawOptionRow
{
    /// <summary>The partition of the hex.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the partition of the hex.</para>
    /// <para>When to use: Set it when a <see cref="RawOptionRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required OptionBucket Bucket { get; init; }

    /// <summary>The unit's ID text.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the unit's ID text.</para>
    /// <para>When to use: Set it when a <see cref="RawOptionRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string UnitId { get; init; }

    /// <summary>The action name.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the action name.</para>
    /// <para>When to use: Set it when a <see cref="RawOptionRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Action { get; init; }

    /// <summary>The hex.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the hex.</para>
    /// <para>When to use: Set it when a <see cref="RawOptionRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell Target { get; init; }

    /// <summary>The grid distance, or 999 when none can be measured.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the grid distance, or 999 when none can be measured.</para>
    /// <para>When to use: Set it when a <see cref="RawOptionRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Distance { get; init; }

    /// <summary>The Target Units text.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the Target Units text.</para>
    /// <para>When to use: Set it when a <see cref="RawOptionRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string EnemySummary { get; init; }

    /// <summary>The infrastructure text.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the infrastructure text.</para>
    /// <para>When to use: Set it when a <see cref="RawOptionRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Features { get; init; }

    /// <summary>The enemy units on the hex.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the enemy units on the hex.</para>
    /// <para>When to use: Set it when a <see cref="RawOptionRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int EnemyUnitCount { get; init; }

    /// <summary>The urban cells of the hex.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the urban cells of the hex.</para>
    /// <para>When to use: Set it when a <see cref="RawOptionRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int UrbanCells { get; init; }
}
