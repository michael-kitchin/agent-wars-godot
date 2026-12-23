using AgentWars.Core.Geometry;

namespace AgentWars.Core.Briefings.Options;

/// <summary>The actions of one unit on one hex, merged.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>PossibleActionTableRow</c>.</para>
/// <para>When to use: By the best options table.</para>
/// <para>Expected outcome: An immutable value. <c>Actions</c> is the action names joined with a comma and a space, in a fixed order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record OptionTableRow
{
    /// <summary>The best partition of the merged rows.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the best partition of the merged rows.</para>
    /// <para>When to use: Set it when a <see cref="OptionTableRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required OptionBucket Bucket { get; init; }

    /// <summary>The unit's ID text.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the unit's ID text.</para>
    /// <para>When to use: Set it when a <see cref="OptionTableRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string UnitId { get; init; }

    /// <summary>The action names.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the action names.</para>
    /// <para>When to use: Set it when a <see cref="OptionTableRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Actions { get; init; }

    /// <summary>The hex.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the hex.</para>
    /// <para>When to use: Set it when a <see cref="OptionTableRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell Target { get; init; }

    /// <summary>The grid distance.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the grid distance.</para>
    /// <para>When to use: Set it when a <see cref="OptionTableRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Distance { get; init; }

    /// <summary>The Target Units text.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the Target Units text.</para>
    /// <para>When to use: Set it when a <see cref="OptionTableRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string EnemySummary { get; init; }

    /// <summary>The infrastructure text.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the infrastructure text.</para>
    /// <para>When to use: Set it when a <see cref="OptionTableRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Features { get; init; }

    /// <summary>The enemy units on the hex.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the enemy units on the hex.</para>
    /// <para>When to use: Set it when a <see cref="OptionTableRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int EnemyUnitCount { get; init; }

    /// <summary>The urban cells of the hex.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the urban cells of the hex.</para>
    /// <para>When to use: Set it when a <see cref="OptionTableRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int UrbanCells { get; init; }
}
