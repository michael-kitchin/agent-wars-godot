using System.Text.Json.Nodes;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;

namespace AgentWars.Core.CommanderTools;

/// <summary>The bonus fields that a battle answer adds to a sub-unit.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>tacticalOriginBonusUnitFields</c> and <c>techLevelAssessmentField</c>: where the sub-unit's birth earns it a hit bonus in its cell, how much, and where it was born.</para>
/// <para>When to use: By the battle forms of assess_unit and estimate_combat.</para>
/// <para>Expected outcome: Fields written in the reference's order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class BattleBonusFields
{
    /// <summary>Adds the origin, terrain and tech fields of a sub-unit.</summary>
    /// <remarks>
    /// <para>Purpose: With either flag on, the answer names the bonus sources that apply in the cell, their amount, the birth place when the origin bonus is on, and the birth terrain when the terrain bonus is on. With the tech bonus on it names the sub-unit's tech tier.</para>
    /// <para>When to use: In the unit block of an assessment.</para>
    /// <para>Expected outcome: Nothing added when no flag is on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="target">The object to add to</param>
    /// <param name="context">The battle with its match</param>
    /// <param name="unit">The sub-unit</param>
    /// <param name="cell">The cell it fights in</param>
    public static void Add(JsonObject target, BattleContext context, SubUnit unit, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(unit);
        GameLog.Trace("Adding the battle bonus fields of {0}", unit.Id);
        MatchBonuses bonuses = context.State.Settings.Bonuses;
        UnitOrigin? origin = context.OriginOf(unit);
        if (bonuses.Origin != BonusLevel.Off || bonuses.Terrain != BonusLevel.Off)
        {
            JsonArray sources = [];
            int amount = 0;
            if (origin is not null && bonuses.Origin != BonusLevel.Off && origin.AreaId is { } area
                && BattleCountries.NamesFor(context.Map, [cell]) is { Length: > 0 } names && string.Equals(names[0].Name, area, StringComparison.Ordinal))
            {
                sources.Add("origin");
                amount = Math.Max(amount, Amount(bonuses.Origin));
            }

            if (origin is not null && bonuses.Terrain != BonusLevel.Off && origin.Terrain == context.Terrain.KindAt(cell))
            {
                sources.Add("terrain");
                amount = Math.Max(amount, Amount(bonuses.Terrain));
            }

            target["originBonusHere"] = sources;
            target["originBonusAmount"] = amount;
            if (bonuses.Origin != BonusLevel.Off)
            {
                target["birthOrigin"] = origin is null ? null : UnitBonusFields.BirthPlace(origin);
            }

            if (bonuses.Terrain != BonusLevel.Off)
            {
                target["birthTerrain"] = origin is null ? null : TerrainKindNames.Of(origin.Terrain);
            }
        }

        if (bonuses.Tech != BonusLevel.Off && origin is not null)
        {
            target["techLevel"] = TechRules.IsAdvanced(context.Map, origin.StrategicCell) ? "advanced" : "basic";
        }
    }

    /// <summary>Gives the hit bonus of a bonus level.</summary>
    /// <remarks>
    /// <para>Purpose: Low gives 2 and high gives 4.</para>
    /// <para>When to use: For an active level.</para>
    /// <para>Expected outcome: The amount.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="level">The level</param>
    private static int Amount(BonusLevel level) => level == BonusLevel.High ? 4 : 2;
}
