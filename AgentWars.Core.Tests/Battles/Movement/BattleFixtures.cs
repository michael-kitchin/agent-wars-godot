using AgentWars.Core.Battles;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Tests.Battles.Movement;

/// <summary>Builds small battles for the tests of the battle rules.</summary>
/// <remarks>
/// <para>Purpose: Many cases need a battle only for its flags and a few sub-units, and not the whole start of a battle.</para>
/// <para>When to use: By the tests of the movement and the order checks that need no map.</para>
/// <para>Expected outcome: A valid battle record that holds no sub-unit unless one is passed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleFixtures
{
    /// <summary>Makes a battle between seat 1 and seat 2.</summary>
    /// <remarks>
    /// <para>Purpose: A base record to change with <c>with</c>.</para>
    /// <para>When to use: By the cases that set only some members.</para>
    /// <para>Expected outcome: A battle on a fixed cell at turn 1, with the given sub-units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="subUnits">The sub-units.</param>
    public static Battle Bare(params SubUnit[] subUnits)
    {
        HexCell hex = BattleHexFixtures.Cell(20, 20);
        return new Battle(BattleId.For(hex, 1, 1), hex, 1, new BattleParties(Owner.Of(new SeatId(1)), Owner.Of(new SeatId(2)), BattleShape.WithHuman), [.. subUnits]);
    }
}
