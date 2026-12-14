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
/// <param name="Tag">The tag at the start of the line.</param>
/// <param name="Kind">The kind of roll.</param>
/// <param name="Owner">The roller, or null for counter-fire.</param>
/// <param name="Unit">The roller's type, or null.</param>
/// <param name="Defense">What a counter-fire die defended, or null.</param>
/// <param name="Threshold">The hit number: a face at or below it is a hit.</param>
/// <param name="RollCount">How many dice the row holds.</param>
/// <param name="HitCount">How many of them hit.</param>
/// <param name="Faces">The faces in ascending order, or none when the row has more than three dice.</param>
public sealed record DiceChipRow(
    DiceTag Tag,
    DieRollKind Kind,
    Owner? Owner,
    UnitType? Unit,
    StrikeTarget? Defense,
    int Threshold,
    int RollCount,
    int HitCount,
    ImmutableArray<double> Faces);
