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
    /// <summary>The partition of the target hex in relation to the enemy homeland.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps homeland, nearest and other targets apart before the rows are merged.</para>
    /// <para>When to use: Set by <see cref="OptionRows"/> when it lists the actions of a unit, and by <see cref="Battles.Briefing.BattleOptionRows"/> in a battle; read by <see cref="OptionRows.Merge"/>, which keeps the lowest bucket.</para>
    /// <para>Expected outcome: Homeland, nearest or other.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required OptionBucket Bucket { get; init; }

    /// <summary>The id text of the unit that can take the action.</summary>
    /// <remarks>
    /// <para>Purpose: Is half of the key that the rows are merged by.</para>
    /// <para>When to use: Set by <see cref="OptionRows"/> when it lists the actions of a unit, and by <see cref="Battles.Briefing.BattleOptionRows"/> in a battle; read by <see cref="OptionRows.Merge"/>.</para>
    /// <para>Expected outcome: A stored unit id, or a sub-unit id in a battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string UnitId { get; init; }

    /// <summary>The name of the one action that the unit can take on the hex.</summary>
    /// <remarks>
    /// <para>Purpose: Is the action that the merged row lists with the others of the same unit and hex.</para>
    /// <para>When to use: Set by <see cref="OptionRows"/> when it lists the actions of a unit, and by <see cref="Battles.Briefing.BattleOptionRows"/> in a battle; read by <see cref="OptionRows.Merge"/>, and by <see cref="OptionRows.OmitStrikingFerries"/>.</para>
    /// <para>Expected outcome: One of the action names of <see cref="OptionRows"/>, such as an air strike or a ferry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Action { get; init; }

    /// <summary>The hex that the action aims at.</summary>
    /// <remarks>
    /// <para>Purpose: Is the other half of the key that the rows are merged by.</para>
    /// <para>When to use: Set by <see cref="OptionRows"/> when it lists the actions of a unit, and by <see cref="Battles.Briefing.BattleOptionRows"/> in a battle; read by <see cref="OptionRows.Merge"/>.</para>
    /// <para>Expected outcome: A hex of the map, or a cell of the battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell Target { get; init; }

    /// <summary>The grid distance from the unit to the target hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ranks nearer targets first in the table.</para>
    /// <para>When to use: Set by <see cref="OptionRows"/> when it lists the actions of a unit, and by <see cref="Battles.Briefing.BattleOptionRows"/> in a battle; read by <see cref="OptionRows.Merge"/>, which keeps the distance of the first row.</para>
    /// <para>Expected outcome: Hexes; 999 when the distance cannot be measured.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Distance { get; init; }

    /// <summary>The text of the Target Units column for the hex.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the commander which enemy units stand on the target.</para>
    /// <para>When to use: Set by <see cref="OptionRows"/> when it lists the actions of a unit, and by <see cref="Battles.Briefing.BattleOptionRows"/> in a battle; read by <see cref="OptionRows.Merge"/>, which keeps the longest text.</para>
    /// <para>Expected outcome: Counts by type such as <c>1 armor, 2 infantry</c>; a dash when no enemy is known.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string EnemySummary { get; init; }

    /// <summary>The text of the infrastructure column for the hex.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the commander what the target holds, and for a strike what it could hit.</para>
    /// <para>When to use: Set by <see cref="OptionRows"/> when it lists the actions of a unit, and by <see cref="Battles.Briefing.BattleOptionRows"/> in a battle; read by <see cref="OptionRows.Merge"/>, which keeps the longest text.</para>
    /// <para>Expected outcome: The strike features for a strike action, else the hex's infrastructure; a dash when nothing is known.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Features { get; init; }

    /// <summary>The number of enemy units on the hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ranks the merged row by how many enemy units it could hit.</para>
    /// <para>When to use: Set by <see cref="OptionRows"/> when it lists the actions of a unit, and by <see cref="Battles.Briefing.BattleOptionRows"/> in a battle; read by <see cref="OptionRows.Merge"/>, which keeps the largest count.</para>
    /// <para>Expected outcome: Zero or more; zero for an empty hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int EnemyUnitCount { get; init; }

    /// <summary>The number of urban cells on the hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ranks the merged row by how many urban cells the target holds.</para>
    /// <para>When to use: Set by <see cref="OptionRows"/> when it lists the actions of a unit, and by <see cref="Battles.Briefing.BattleOptionRows"/> in a battle; read by <see cref="OptionRows.Merge"/>, which keeps the largest count.</para>
    /// <para>Expected outcome: Zero or more.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int UrbanCells { get; init; }
}
