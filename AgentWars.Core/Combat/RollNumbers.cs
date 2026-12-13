using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Combat;

/// <summary>Finds the attack numbers of units in the match being resolved.</summary>
/// <remarks>
/// <para>Purpose: Joins the printed number with the weather of the turn, the target's cover, the origin bonus where the unit stands and the tech bonus of the unit's birth hex.</para>
/// <para>When to use: By every step that rolls an attack.</para>
/// <para>Expected outcome: A number from 2 to 17.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class RollNumbers
{
    /// <summary>Finds the number an air strike must roll at or below.</summary>
    /// <remarks>
    /// <para>Purpose: Weather at the base and at the target, cover against units only, and the bonuses.</para>
    /// <para>When to use: When an air unit strikes.</para>
    /// <para>Expected outcome: A number from 2 to 17.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="striker">The air unit.</param>
    /// <param name="target">The target hex.</param>
    /// <param name="cover">The cover the target gives.</param>
    public static int AirStrike(CombatLedger ledger, MatchUnit striker, HexCell target, int cover)
    {
        MatchBonuses bonuses = ledger.State.Settings.Bonuses;
        int penalty = WeatherRules.AirStrikePenalty(WeatherAt(ledger, striker.Cell), WeatherAt(ledger, target), WeatherRules.TagsFor(ledger.Map, striker.Origin.StrategicCell), bonuses.Weather);
        return Attack(ledger, striker, penalty, cover);
    }

    /// <summary>Finds the number a unit of the surface or an anti-air shooter must roll at or below.</summary>
    /// <remarks>
    /// <para>Purpose: Only armor suffers weather at its own hex, and the target's cover is given.</para>
    /// <para>When to use: For anti-air fire, ranged attacks and return fire.</para>
    /// <para>Expected outcome: A number from 2 to 17.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="shooter">The shooter.</param>
    /// <param name="cover">The cover the target gives.</param>
    /// <param name="withoutTags">Whether the shooter has no acclimation tags, as the reference gives a unit that was just removed.</param>
    public static int Ranged(CombatLedger ledger, MatchUnit shooter, int cover, bool withoutTags = false)
    {
        MatchBonuses bonuses = ledger.State.Settings.Bonuses;
        int penalty = WeatherRules.RangedPenalty(shooter.Type, WeatherAt(ledger, shooter.Cell), withoutTags ? [] : WeatherRules.TagsFor(ledger.Map, shooter.Origin.StrategicCell), bonuses.Weather);
        return Attack(ledger, shooter, penalty, cover);
    }

    /// <summary>Gives the attack number of a melee or siege roll.</summary>
    /// <remarks>
    /// <para>Purpose: The printed number with the origin bonus at the hex after the move and the tech bonus. Melee has no weather and no cover.</para>
    /// <para>When to use: For a melee attack and a siege roll.</para>
    /// <para>Expected outcome: A number from 2 to 17, or 0 for a missile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="unit">The unit.</param>
    public static int MeleeAttack(CombatLedger ledger, MatchUnit unit) => Attack(ledger, unit, 0, 0);

    /// <summary>Gives the defense number of a melee roll.</summary>
    /// <remarks>
    /// <para>Purpose: The printed defense with the origin bonus at the hex and the tech bonus.</para>
    /// <para>When to use: For a melee defense.</para>
    /// <para>Expected outcome: The defense number, or 0 for a missile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="unit">The unit.</param>
    public static int MeleeDefense(CombatLedger ledger, MatchUnit unit)
    {
        MatchBonuses bonuses = ledger.State.Settings.Bonuses;
        return HitNumbers.Defense(unit.Type, HitNumbers.OriginBonus(ledger.Map, bonuses, unit, unit.Cell), TechRules.DefenseBonus(TechRules.IsAdvanced(ledger.Map, unit.Origin.StrategicCell), bonuses.Tech));
    }

    /// <summary>Finds the weather at a hex in the turn being resolved.</summary>
    /// <remarks>
    /// <para>Purpose: The calendar of the match gives each turn its month.</para>
    /// <para>When to use: By the numbers above.</para>
    /// <para>Expected outcome: A weather state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="cell">The hex.</param>
    private static WeatherState WeatherAt(CombatLedger ledger, HexCell cell) =>
        WeatherRules.StateAt(ledger.Map, cell, ledger.State.TurnNumber, ledger.State.Settings.Bonuses.StartMonth);

    /// <summary>Adds the origin and tech bonuses to a printed number.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by the two numbers above.</para>
    /// <para>When to use: By the numbers above.</para>
    /// <para>Expected outcome: A number from 2 to 17.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="penalty">The weather penalty.</param>
    /// <param name="cover">The cover.</param>
    private static int Attack(CombatLedger ledger, MatchUnit unit, int penalty, int cover)
    {
        MatchBonuses bonuses = ledger.State.Settings.Bonuses;
        int origin = HitNumbers.OriginBonus(ledger.Map, bonuses, unit, unit.Cell);
        int tech = TechRules.AttackBonus(TechRules.IsAdvanced(ledger.Map, unit.Origin.StrategicCell), bonuses.Tech);
        return HitNumbers.Attack(unit.Type, penalty, cover, origin, tech);
    }
}
