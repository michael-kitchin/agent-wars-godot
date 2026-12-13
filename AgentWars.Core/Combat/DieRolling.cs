using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Combat;

/// <summary>Who rolls a die, and where.</summary>
/// <remarks>
/// <para>Purpose: Names the facts of a roll that do not depend on the dice, so a roll takes few arguments.</para>
/// <para>When to use: With <see cref="DieRolling.Roll"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">What the die is for.</param>
/// <param name="Owner">Who rolls, or null for counter-fire.</param>
/// <param name="Unit">The roller's type, or null.</param>
/// <param name="Cell">The hex recorded with the die.</param>
/// <param name="Defense">What counter-fire defends, or null.</param>
internal sealed record RollSource(DieRollKind Kind, Owner? Owner, UnitType? Unit, HexCell Cell, StrikeTarget? Defense = null);

/// <summary>Rolls dice and records them.</summary>
/// <remarks>
/// <para>Purpose: One place that draws a die from the turn's stream, compares it with a threshold and keeps the roll in a list.</para>
/// <para>When to use: By every step that rolls an attack.</para>
/// <para>Expected outcome: One draw for each roll.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class DieRolling
{
    /// <summary>Rolls one die against a threshold.</summary>
    /// <remarks>
    /// <para>Purpose: A hit is a face at or below the threshold.</para>
    /// <para>When to use: For every attack roll of the combat.</para>
    /// <para>Expected outcome: True for a hit. The roll is added to the list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="list">The list that keeps the roll.</param>
    /// <param name="source">Who rolls.</param>
    /// <param name="threshold">The number to roll at or below.</param>
    public static bool Roll(CombatLedger ledger, List<DieRoll> list, RollSource source, int threshold)
    {
        (int face, _) = ledger.Dice.Roll();
        list.Add(new DieRoll { Kind = source.Kind, Owner = source.Owner, Unit = source.Unit, Defense = source.Defense, Threshold = threshold, Face = face, Cell = source.Cell });
        return face <= threshold;
    }
}
