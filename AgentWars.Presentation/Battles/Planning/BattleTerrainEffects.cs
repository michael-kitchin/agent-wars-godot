using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Battles.Planning;

/// <summary>The ground of one battle cell, as the movement and range effects read it.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>TerrainEffectsInput</c>, so the effects can be tested without a battle.</para>
/// <para>When to use: Pass to <see cref="BattleTerrainEffects.Clauses"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">The cell's terrain kind.</param>
/// <param name="IsUrban">Whether the cell is intact urban ground.</param>
/// <param name="IsRubble">Whether the cell is rubble.</param>
/// <param name="HasLine">Whether a road or a railway touches the cell.</param>
public sealed record BattleGround(TerrainKind Kind, bool IsUrban = false, bool IsRubble = false, bool HasLine = false);

/// <summary>Says how a battle cell's ground changes the movement and the range of land units.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>src/shared/terrainEffectsForTooltip.ts</c>. The reference also asks about ships, but a ship never gets a clause there: a block on land is left out, and water and coast cost it nothing extra. So this port asks about infantry and armor only.</para>
/// <para>When to use: For the Effects line of a battle cell's tip, before the cover clauses.</para>
/// <para>Expected outcome: At most three clauses, in the reference's order: slowdowns, then bonuses, then blocks, each by name.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleTerrainEffects
{
    /// <summary>Lists the clauses of a cell.</summary>
    /// <remarks>
    /// <para>Purpose: A clause says All when both unit types have the same effect. Where only one of them has an effect, or they differ, each has a clause of its own.</para>
    /// <para>When to use: When the tip of a battle cell is built.</para>
    /// <para>Expected outcome: One run for each clause, or none for open ground and for water with no road.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null ground.</para>
    /// </remarks>
    /// <param name="ground">The cell's ground.</param>
    public static IReadOnlyList<TipRun> Clauses(BattleGround ground)
    {
        ArgumentNullException.ThrowIfNull(ground);
        List<TipRun> clauses = [];
        TipIcon infantry = Movement(UnitType.Infantry, ground);
        TipIcon armor = Movement(UnitType.Armor, ground);
        if (infantry == armor)
        {
            Add(clauses, infantry, "All Movement");
        }
        else
        {
            Add(clauses, infantry, "Infantry Movement");
            Add(clauses, armor, "Armored Movement");
        }

        if (ground.Kind == TerrainKind.Forest || ground.IsUrban || ground.IsRubble)
        {
            Add(clauses, TipIcon.Down, "All Range");
        }

        return [.. clauses.OrderBy(clause => Rank(clause.Icon)).ThenBy(clause => clause.Text, StringComparer.Ordinal)];
    }

    /// <summary>Gives the movement effect of a cell on one land unit type.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>movementSymbolForUnit</c>. An intact road or railway is a bonus. Rubble slows, takes the bonus of a line away, and leaves a block in place. Urban ground slows. Any other ground follows the enter cost, and the block of water is not shown.</para>
    /// <para>When to use: By <see cref="Clauses"/>.</para>
    /// <para>Expected outcome: Up, down, blocked, or no icon when nothing changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">Infantry or armor.</param>
    /// <param name="ground">The cell's ground.</param>
    private static TipIcon Movement(UnitType type, BattleGround ground)
    {
        if (ground.HasLine && !ground.IsRubble)
        {
            return TipIcon.Up;
        }

        double cost = EnterCosts.Of(type, TacticalTerrain.CategoryOf(ground.Kind));
        bool isBlocked = double.IsPositiveInfinity(cost);
        if (isBlocked && (ground.IsRubble || !ground.IsUrban))
        {
            return ground.Kind == TerrainKind.Water ? TipIcon.None : TipIcon.Blocked;
        }

        if (ground.IsRubble)
        {
            return ground.HasLine ? TipIcon.None : TipIcon.Down;
        }

        return ground.IsUrban || cost > 1 ? TipIcon.Down : TipIcon.None;
    }

    /// <summary>Adds a clause when its effect has an icon.</summary>
    /// <param name="clauses">The clauses.</param>
    /// <param name="icon">The effect's icon, or none.</param>
    /// <param name="text">The clause's words.</param>
    private static void Add(List<TipRun> clauses, TipIcon icon, string text)
    {
        if (icon != TipIcon.None)
        {
            clauses.Add(new TipRun(text, Icon: icon));
        }
    }

    /// <summary>Gives the place of an effect in the line.</summary>
    /// <remarks>
    /// <para>Purpose: The reference sorts its clauses as text, where <c>(-)</c> comes before <c>(+)</c> and <c>(x)</c> comes last.</para>
    /// <para>When to use: By <see cref="Clauses"/>.</para>
    /// <para>Expected outcome: A rank, lowest first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="icon">The effect's icon.</param>
    private static int Rank(TipIcon icon) => icon switch
    {
        TipIcon.Down => 0,
        TipIcon.Up => 1,
        _ => 2,
    };
}
