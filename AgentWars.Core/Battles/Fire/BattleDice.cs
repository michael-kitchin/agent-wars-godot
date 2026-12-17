using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Fire;

/// <summary>The dice of one battle phase, with a record of every die rolled.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>createCombatDieRoller</c> and <c>rollCombatDieAgainst</c> over one random source. A die is the draw times 20, rounded down, plus 1, and it hits when it is at most the threshold.</para>
/// <para>When to use: One for each phase of a beat that rolls, so the draws stay in the reference's order.</para>
/// <para>Expected outcome: Every roll is kept in order for the dice chips of a playback. Recording never changes a draw.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="source">The beat's combat stream.</param>
public sealed class BattleDice(IRandomSource source)
{
    /// <summary>The dice over the beat's random source.</summary>
    /// <remarks>
    /// <para>Purpose: Rolls the die and the raw draw.</para>
    /// <para>When to use: By the members of this class.</para>
    /// <para>Expected outcome: Never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly CombatDice _dice = new(source);

    /// <summary>The rolls recorded so far.</summary>
    /// <remarks>
    /// <para>Purpose: Backs <see cref="Rolls"/>.</para>
    /// <para>When to use: By <see cref="Roll"/>.</para>
    /// <para>Expected outcome: One row for each roll.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<DieRoll> _rolls = [];

    /// <summary>Every die rolled so far, in order.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the dice chips of the playback.</para>
    /// <para>When to use: After the phase.</para>
    /// <para>Expected outcome: One row for each <see cref="Roll"/> call.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyList<DieRoll> Rolls => _rolls;

    /// <summary>Rolls one die against a threshold and records it.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>rollCombatDieAgainst</c>.</para>
    /// <para>When to use: For every attack, counter-fire and anti-air die.</para>
    /// <para>Expected outcome: True when the face is at most the threshold. Takes one draw.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">What the die is rolled for.</param>
    /// <param name="roller">The roller's owner, or none for an infrastructure counter-fire.</param>
    /// <param name="type">The roller's unit type, or none.</param>
    /// <param name="anchor">The cell the die is shown on.</param>
    /// <param name="threshold">The hit number.</param>
    /// <param name="defense">The kind of infrastructure that fires back, for a counter-fire.</param>
    public bool Roll(DieRollKind kind, Owner? roller, UnitType? type, HexCell anchor, int threshold, StrikeTarget? defense = null)
    {
        (int face, _) = _dice.Roll();
        _rolls.Add(new DieRoll { Kind = kind, Owner = roller, Unit = type, Defense = defense, Threshold = threshold, Face = face, Cell = anchor });
        return face <= threshold;
    }

    /// <summary>Takes one raw draw.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>next()</c>, which picks a random cell to destroy.</para>
    /// <para>When to use: Only where the reference reads a raw number.</para>
    /// <para>Expected outcome: A number from 0 up to but not including 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double Next() => _dice.Next();
}
