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
    /// <summary>The short tag at the start of the dice chip line.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the reader at a glance whether the line is an attack, a defense, return fire or anti-air.</para>
    /// <para>When to use: <see cref="DiceChips.Build"/> sets it with <see cref="DiceChips.TagOf"/>; <c>DiceChipLayer</c> draws it in capitals at the start of the line.</para>
    /// <para>Expected outcome: <see cref="DiceTag.Def"/> for melee defense, <see cref="DiceTag.Ret"/> for return fire, <see cref="DiceTag.Aa"/> for anti-air and counter-fire, and <see cref="DiceTag.Atk"/> for every other kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required DiceTag Tag { get; init; }

    /// <summary>The kind of roll that every die of the line shares.</summary>
    /// <remarks>
    /// <para>Purpose: Groups the rolls into lines and orders the lines in the chip.</para>
    /// <para>When to use: <see cref="DiceChips.Build"/> sets it from the rolls of the group; <see cref="DiceChips.Build"/> orders the lines by it, air strikes first.</para>
    /// <para>Expected outcome: The shared <see cref="DieRollKind"/> of the dice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required DieRollKind Kind { get; init; }

    /// <summary>The side whose unit rolled the dice of the line, or null for counter-fire.</summary>
    /// <remarks>
    /// <para>Purpose: Picks the coin drawn after the tag, and orders the lines of one kind.</para>
    /// <para>When to use: <see cref="DiceChips.Build"/> sets it from the rolls of the group; <c>DiceChipLayer</c> draws a coin of this side, or a word for the defended target when it is null.</para>
    /// <para>Expected outcome: The rolling side; null when the dice are counter-fire from a city, airport, port or gun.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Owner? Owner { get; init; }

    /// <summary>The unit type that rolled the dice of the line, or null when the kind has none.</summary>
    /// <remarks>
    /// <para>Purpose: Picks the symbol on the coin and orders the lines of one side.</para>
    /// <para>When to use: <see cref="DiceChips.Build"/> sets it from the rolls of the group; <c>DiceChipLayer</c> draws a coin with this symbol, infantry when it is null.</para>
    /// <para>Expected outcome: The rolling unit type; null when the roll has no unit, as for counter-fire.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required UnitType? Unit { get; init; }

    /// <summary>The target that a counter-fire die defended, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Names what fired back when no side rolled.</para>
    /// <para>When to use: <see cref="DiceChips.Build"/> sets it from the rolls of the group; <c>DiceChipLayer</c> reads it only when <see cref="Owner"/> is null.</para>
    /// <para>Expected outcome: <see cref="StrikeTarget.Urban"/> is drawn as City, <see cref="StrikeTarget.Airport"/> as Airport, <see cref="StrikeTarget.Seaport"/> as Port, and null or any other value as gun.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required StrikeTarget? Defense { get; init; }

    /// <summary>The hit number of the dice of the line: a face at or below it is a hit.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the line show each face as a hit or a miss and the number it had to reach.</para>
    /// <para>When to use: <see cref="DiceChips.Build"/> sets it from the rolls of the group; <c>DiceChipLayer</c> draws it as ≤N at the end of the line and colors each face against it.</para>
    /// <para>Expected outcome: The highest face that hits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Threshold { get; init; }

    /// <summary>The number of dice in the line.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the total shown as hits out of dice when the faces are left out.</para>
    /// <para>When to use: <see cref="DiceChips.Build"/> sets it from the rolls of the group; <c>DiceChipLayer</c> draws it after the hit count when <see cref="Faces"/> is empty.</para>
    /// <para>Expected outcome: At least 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int RollCount { get; init; }

    /// <summary>The number of dice in the line that hit.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the hits shown when the faces are left out.</para>
    /// <para>When to use: <see cref="DiceChips.Build"/> sets it from the rolls of the group with <see cref="DiceChips.IsHit"/>; <c>DiceChipLayer</c> draws it when <see cref="Faces"/> is empty.</para>
    /// <para>Expected outcome: From 0 to <see cref="RollCount"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int HitCount { get; init; }

    /// <summary>The faces that came up, in ascending order, or none when the line has more than three dice.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a short line show each die, while a long one shows only hits out of dice.</para>
    /// <para>When to use: <see cref="DiceChips.Build"/> sets it from the rolls of the group; <c>DiceChipLayer</c> draws each face, colored as a hit or a miss, when it is not empty.</para>
    /// <para>Expected outcome: Every face in ascending order when the line has at most <see cref="DiceChips.MaxFaces"/> dice; empty otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<double> Faces { get; init; }
}
