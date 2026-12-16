using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;

namespace AgentWars.Core.Battles.Fire;

/// <summary>The hit numbers of the dice a battle rolls.</summary>
/// <remarks>
/// <para>Purpose: The reference's origin, tech and weather lookups for a battle, joined with <c>attackHitThreshold</c>. The origin bonus counts the birth country of the parent at the cell it stands on and, in a battle, its birth terrain too, and the larger one wins.</para>
/// <para>When to use: For every attack roll of an air strike, a drop, a ranged shot and a melee.</para>
/// <para>Expected outcome: A threshold the strategic code would also give, for the same bonuses.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleHitNumbers
{
    /// <summary>Gives the origin bonus of a sub-unit standing on a cell.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's tactical origin hit bonus lookup.</para>
    /// <para>When to use: In every attack roll.</para>
    /// <para>Expected outcome: 0, 2 or 4. Zero for a unit with no parent in the match.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="context">The battle.</param>
    /// <param name="unit">The sub-unit.</param>
    /// <param name="cell">The cell it rolls from.</param>
    public static int OriginBonus(BattleContext context, SubUnit unit, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(unit);
        GameLog.Trace("Origin bonus of {0} in a battle", unit.Id);
        MatchBonuses bonuses = context.State.Settings.Bonuses;
        if (context.State.Units.FirstOrDefault(candidate => candidate.Id == unit.Id.Parent) is not { } parent)
        {
            return 0;
        }

        int best = 0;
        if (bonuses.Origin != BonusLevel.Off && parent.Origin.AreaId is { } area)
        {
            var names = BattleCountries.NamesFor(context.Map, [cell]);
            if (names.Length > 0 && string.Equals(names[0].Name, area, StringComparison.Ordinal))
            {
                best = Amount(bonuses.Origin);
            }
        }

        if (bonuses.Terrain != BonusLevel.Off && parent.Origin.Terrain == context.Terrain.KindAt(cell))
        {
            best = Math.Max(best, Amount(bonuses.Terrain));
        }

        return best;
    }

    /// <summary>Gives the tech attack bonus of a sub-unit.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's tech hit bonus lookup, read from the parent's birth hex.</para>
    /// <para>When to use: In every attack roll.</para>
    /// <para>Expected outcome: 0 or 2.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="context">The battle.</param>
    /// <param name="unit">The sub-unit.</param>
    public static int TechAttack(BattleContext context, SubUnit unit)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(unit);
        if (context.State.Units.FirstOrDefault(candidate => candidate.Id == unit.Id.Parent) is not { } parent)
        {
            return 0;
        }

        return TechRules.AttackBonus(TechRules.IsAdvanced(context.Map, parent.Origin.StrategicCell), context.Battle.TechLevel);
    }

    /// <summary>Gives the hit number of a ranged shot or a counter-fire from a sub-unit.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>attackHitThreshold</c> with the weather penalty of a ranged roll and no cover.</para>
    /// <para>When to use: For return fire at an air strike or a drop, and for a shot at infrastructure.</para>
    /// <para>Expected outcome: A number from 2 to 17, or 0 for a missile.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="context">The battle.</param>
    /// <param name="unit">The shooter.</param>
    public static int Ranged(BattleContext context, SubUnit unit) => Ranged(context, unit, 0);

    /// <summary>Gives the hit number of a ranged shot at a target that gives cover.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>attackHitThreshold</c> of a unit that carries the cover of its target cell.</para>
    /// <para>When to use: For the shooters of a ranged engagement. Return fire passes no cover.</para>
    /// <para>Expected outcome: A number from 2 to 17, or 0 for a missile.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="context">The battle.</param>
    /// <param name="unit">The shooter.</param>
    /// <param name="cover">The cover the target cell gives against this shooter.</param>
    public static int Ranged(BattleContext context, SubUnit unit, int cover)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(unit);
        int penalty = context.Battle.Weather is { } weather ? WeatherRules.RangedPenalty(unit.Type, weather, context.FactsOf(unit).Tags, context.Battle.WeatherLevel) : 0;
        return HitNumbers.Attack(unit.Type, penalty, cover, OriginBonus(context, unit, unit.Cell), TechAttack(context, unit));
    }

    /// <summary>Gives the hit number of an air strike.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>attackHitThreshold</c> for an air unit, with the weather of the battle at both ends and the cover of the struck cell.</para>
    /// <para>When to use: For the attack roll of every air strike.</para>
    /// <para>Expected outcome: A number from 2 to 17.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="context">The battle.</param>
    /// <param name="attacker">The air sub-unit.</param>
    /// <param name="cover">The air cover of the struck cell, 0 for infrastructure.</param>
    public static int AirStrike(BattleContext context, SubUnit attacker, int cover)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(attacker);
        int penalty = context.Battle.Weather is { } weather ? WeatherRules.AirStrikePenalty(weather, weather, context.FactsOf(attacker).Tags, context.Battle.WeatherLevel) : 0;
        return HitNumbers.Attack(attacker.Type, penalty, cover, OriginBonus(context, attacker, attacker.Cell), TechAttack(context, attacker));
    }

    /// <summary>Gives the tech defense bonus of a sub-unit.</summary>
    /// <remarks>
    /// <para>Purpose: The defense half of the reference's tech hit bonus lookup, read from the parent's birth hex.</para>
    /// <para>When to use: In every melee defense roll.</para>
    /// <para>Expected outcome: 0 or 2.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="context">The battle.</param>
    /// <param name="unit">The sub-unit.</param>
    public static int TechDefense(BattleContext context, SubUnit unit)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(unit);
        if (context.State.Units.FirstOrDefault(candidate => candidate.Id == unit.Id.Parent) is not { } parent)
        {
            return 0;
        }

        return TechRules.DefenseBonus(TechRules.IsAdvanced(context.Map, parent.Origin.StrategicCell), context.Battle.TechLevel);
    }

    /// <summary>Gives the hit number of a melee attack.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>attackHitThreshold</c> of a melee unit, with no weather penalty and no cover.</para>
    /// <para>When to use: For the attacking side of a melee.</para>
    /// <para>Expected outcome: A number from 2 to 17.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="context">The battle.</param>
    /// <param name="unit">The attacker.</param>
    public static int MeleeAttack(BattleContext context, SubUnit unit)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(unit);
        return HitNumbers.Attack(unit.Type, 0, 0, OriginBonus(context, unit, unit.Cell), TechAttack(context, unit));
    }

    /// <summary>Gives the hit number of a melee defense.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>defenseHitThreshold</c> with the origin and tech bonuses.</para>
    /// <para>When to use: For every defending side of a melee.</para>
    /// <para>Expected outcome: The defense number.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="context">The battle.</param>
    /// <param name="unit">The defender.</param>
    public static int MeleeDefense(BattleContext context, SubUnit unit)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(unit);
        return HitNumbers.Defense(unit.Type, OriginBonus(context, unit, unit.Cell), TechDefense(context, unit));
    }

    /// <summary>Gives the bonus of a level.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's 2 for low and 4 for high.</para>
    /// <para>When to use: By <see cref="OriginBonus"/>.</para>
    /// <para>Expected outcome: 2 or 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static int Amount(BonusLevel level) => level == BonusLevel.High ? 4 : 2;
}
