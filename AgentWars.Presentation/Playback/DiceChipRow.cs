using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Playback;

/// <summary>One line of a dice chip: the rolls of one kind, roller, unit type and hit number.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's <c>CombatDiceChipRow</c>.</para>
/// <para>When to use: Read from <see cref="DiceChip.Rows"/>.</para>
/// <para>Expected outcome: An immutable value. A row of more than three rolls has no faces and shows a tally of hits and rolls.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record DiceChipRow
{
    /// <summary>The tag at the start of the line.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the tag at the start of the line.</para>
    /// <para>When to use: Set it when a <see cref="DiceChipRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required DiceTag Tag { get; init; }

    /// <summary>The kind of roll.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the kind of roll.</para>
    /// <para>When to use: Set it when a <see cref="DiceChipRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required DieRollKind Kind { get; init; }

    /// <summary>The roller, or null for counter-fire.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the roller, or null for counter-fire.</para>
    /// <para>When to use: Set it when a <see cref="DiceChipRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Owner? Owner { get; init; }

    /// <summary>The roller's type, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the roller's type, or null.</para>
    /// <para>When to use: Set it when a <see cref="DiceChipRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required UnitType? Unit { get; init; }

    /// <summary>What a counter-fire die defended, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies what a counter-fire die defended, or null.</para>
    /// <para>When to use: Set it when a <see cref="DiceChipRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required StrikeTarget? Defense { get; init; }

    /// <summary>The hit number: a face at or below it is a hit.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the hit number: a face at or below it is a hit.</para>
    /// <para>When to use: Set it when a <see cref="DiceChipRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Threshold { get; init; }

    /// <summary>How many dice the row holds.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies how many dice the row holds.</para>
    /// <para>When to use: Set it when a <see cref="DiceChipRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int RollCount { get; init; }

    /// <summary>How many of them hit.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies how many of them hit.</para>
    /// <para>When to use: Set it when a <see cref="DiceChipRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int HitCount { get; init; }

    /// <summary>The faces in ascending order, or none when the row has more than three dice.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the faces in ascending order, or none when the row has more than three dice.</para>
    /// <para>When to use: Set it when a <see cref="DiceChipRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<double> Faces { get; init; }
}
