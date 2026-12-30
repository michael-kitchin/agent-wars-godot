using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Maps;
using AgentWars.Core.Production;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Presentation.Build;

namespace AgentWars.Presentation.Lobby;

/// <summary>What the Forces section of the new-game screen shows.</summary>
/// <remarks>
/// <para>Purpose: The title line with the Advanced threshold, and for each unit type its cap at the chosen size and its price on the chosen map. The prices and the threshold come from the map's own rules in the core, not from a copied table.</para>
/// <para>When to use: When the map or the size changes.</para>
/// <para>Expected outcome: Five rows in the order Infantry, Armor, Naval, Air, Missile. A map whose rules were not read has no prices and an empty line.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record ForcesSection(string AdvancedLine, ImmutableArray<ForcesRow> Rows)
{
    /// <summary>The unit types in the order of the rows.</summary>
    private static readonly UnitType[] Order = [UnitType.Infantry, UnitType.Armor, UnitType.Naval, UnitType.Air, UnitType.Missile];

    /// <summary>Makes the section.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the prices and the threshold from the chosen map's rules, and the caps from the size.</para>
    /// <para>When to use: When the screen draws the section.</para>
    /// <para>Expected outcome: For example "Advanced tech: ⚒21+ hexes" and the caps 24, 16, 16, 12 and 4 at the Default size.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The chosen map, or null.</param>
    /// <param name="settings">The draft options of the match, which set the caps and prices.</param>
    /// <returns>The section.</returns>
    public static ForcesSection Of(MapSummary? map, MatchSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        UnitCaps caps = UnitCaps.ForSize(settings.Size);
        MapRules? rules = map?.Rules;
        ImmutableArray<ForcesRow> rows = [.. Order.Select(type => new ForcesRow(type, caps.For(type), rules is null ? null : BuildRules.UnitCost(rules, settings, type)))];
        string line = rules is null ? string.Empty : "Advanced tech: " + BuildPopupTexts.ProductionSign + rules.AdvancedMinUrbanCells.ToString(CultureInfo.InvariantCulture) + "+ hexes";
        return new ForcesSection(line, rows);
    }
}
