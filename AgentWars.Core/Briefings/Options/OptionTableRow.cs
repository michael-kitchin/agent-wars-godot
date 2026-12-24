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
    /// <summary>The best partition among the merged rows of the unit and hex.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps where the target lies in relation to the enemy homeland after the rows are merged.</para>
    /// <para>When to use: Set by <see cref="OptionRows.Merge"/> from the raw rows of one unit and hex; read by <see cref="BestOptionsTable"/> and tests.</para>
    /// <para>Expected outcome: The lowest bucket of the merged rows: homeland before nearest before other.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required OptionBucket Bucket { get; init; }

    /// <summary>The id text of the unit that can act on the hex.</summary>
    /// <remarks>
    /// <para>Purpose: Groups the rows by unit, so that each unit keeps its best few rows, and names the unit in the table.</para>
    /// <para>When to use: Set by <see cref="OptionRows.Merge"/> from the raw rows of one unit and hex; read by <see cref="BestOptionsTable"/>.</para>
    /// <para>Expected outcome: A stored unit id, or a sub-unit id in a battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string UnitId { get; init; }

    /// <summary>The names of every action the unit can take on the hex.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the action labels of the row, and its tempo and urban ranks.</para>
    /// <para>When to use: Set by <see cref="OptionRows.Merge"/> from the raw rows of one unit and hex; read by <see cref="BestOptionsTable"/>, which splits it into labels.</para>
    /// <para>Expected outcome: The distinct action names in a fixed order, joined with a comma and a space.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Actions { get; init; }

    /// <summary>The hex that the actions aim at.</summary>
    /// <remarks>
    /// <para>Purpose: Names the hex in the table and on the operational map, and breaks the last ties by location.</para>
    /// <para>When to use: Set by <see cref="OptionRows.Merge"/> from the raw rows of one unit and hex; read by <see cref="BestOptionsTable"/>.</para>
    /// <para>Expected outcome: The target hex of the first merged row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell Target { get; init; }

    /// <summary>The grid distance from the unit to the target hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ranks nearer targets first when the enemy count, tempo and urban ranks tie.</para>
    /// <para>When to use: Set by <see cref="OptionRows.Merge"/> from the raw rows of one unit and hex; read by <see cref="BestOptionsTable"/>.</para>
    /// <para>Expected outcome: Hexes, from the first merged row; 999 when the distance cannot be measured.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Distance { get; init; }

    /// <summary>The text of the Target Units column for the hex.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the commander which enemy units stand on the target.</para>
    /// <para>When to use: Set by <see cref="OptionRows.Merge"/> from the raw rows of one unit and hex; read by <see cref="BestOptionsTable"/>, which replaces any vertical bar with a space.</para>
    /// <para>Expected outcome: Counts by type such as <c>1 armor, 2 infantry</c>, the longest of the merged texts; a dash when no enemy is known.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string EnemySummary { get; init; }

    /// <summary>The text of the infrastructure column for the hex.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the commander what the target holds, and what a strike could hit.</para>
    /// <para>When to use: Set by <see cref="OptionRows.Merge"/> from the raw rows of one unit and hex; read by <see cref="BestOptionsTable"/>, which cuts the strike part off for actions that are not air strikes.</para>
    /// <para>Expected outcome: The longest of the merged texts; a dash when nothing is known.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Features { get; init; }

    /// <summary>The number of enemy units on the hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ranks the rows, the hexes with most enemy units first.</para>
    /// <para>When to use: Set by <see cref="OptionRows.Merge"/> from the raw rows of one unit and hex; read by <see cref="BestOptionsTable"/>.</para>
    /// <para>Expected outcome: The largest count of the merged rows; zero for an empty hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int EnemyUnitCount { get; init; }

    /// <summary>The number of urban cells on the hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ranks hexes with more urban cells first, except for approach and advance actions.</para>
    /// <para>When to use: Set by <see cref="OptionRows.Merge"/> from the raw rows of one unit and hex; read by <see cref="BestOptionsTable"/>.</para>
    /// <para>Expected outcome: The largest count of the merged rows; zero when the hex has no urban cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int UrbanCells { get; init; }
}
