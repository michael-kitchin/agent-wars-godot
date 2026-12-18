using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Losses;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Battles.Planning;

/// <summary>Names the sub-units of a battle for the player.</summary>
/// <remarks>
/// <para>Purpose: The battle board names its sub-units through made-up unit IDs, and a name built from one would show a number that no unit has. This class decodes the stand-in and gives the reference's "III Infantry (01)" form.</para>
/// <para>When to use: Wherever a unit of the board is named.</para>
/// <para>Expected outcome: The label of the sub-unit for a stand-in, and the strategic unit's label for any other ID.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleNames
{
    /// <summary>Names a unit of the board.</summary>
    /// <remarks>
    /// <para>Purpose: The one place that decides which name a board unit shows.</para>
    /// <para>When to use: By the battle's board, which sets <see cref="Board.BoardUnit.Label"/>, and by the panels of a battle.</para>
    /// <para>Expected outcome: The sub-unit's label for a stand-in, or the strategic unit's label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="standIn">The unit's ID on the board.</param>
    public static string Of(UnitId standIn) => TacticalLossIds.Decode(standIn) is { } sub ? BattleLabels.Of(sub) : UnitLabels.Of(standIn);
}
