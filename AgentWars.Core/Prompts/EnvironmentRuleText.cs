using AgentWars.Core.Bonuses;
using AgentWars.Core.Logging;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Prompts;

/// <summary>Writes the weather and terrain cover rules of a prompt.</summary>
/// <remarks>
/// <para>Purpose: States the movement, attack and air-strike changes that weather brings and the cover that terrain gives.</para>
/// <para>When to use: Called by the rules sections and the rules tool.</para>
/// <para>Expected outcome: Static text that equals the reference's. The wording about battles is kept, but battles are not ported yet.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class EnvironmentRuleText
{
    /// <summary>Joins words with commas and a final or.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the lists of weather states and terrain names one spelling.</para>
    /// <para>When to use: Called by the builders below.</para>
    /// <para>Expected outcome: Two items joined by or, and more with commas and an Oxford or.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static string OrList(List<string> items) => items.Count <= 2
        ? string.Join(" or ", items)
        : string.Join(", ", items.Take(items.Count - 1)) + ", or " + items[^1];

    /// <summary>Gives the prompt's word for a weather state.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the lists in the reference's lower case words.</para>
    /// <para>When to use: Called when slowing states are listed.</para>
    /// <para>Expected outcome: The lower case name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static string Word(WeatherState state) => state switch
    {
        WeatherState.Snow => "snow",
        WeatherState.Rain => "rain",
        WeatherState.Heat => "heat",
        _ => "mild",
    };

    /// <summary>Finds the highest point budget that a slowed unit keeps in a battle.</summary>
    /// <remarks>
    /// <para>Purpose: The strategic weather rule also states the battle budget, which tactical battles will own once ported.</para>
    /// <para>When to use: Called by <see cref="Weather"/>.</para>
    /// <para>Expected outcome: 2 at low and 1 at high.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static int BattleBudgetCap(BonusLevel level) => level == BonusLevel.High ? 1 : 2;

    /// <summary>Writes the weather rule.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches what weather does to movement, ranged attacks and air strikes.</para>
    /// <para>When to use: Called when the rules are written.</para>
    /// <para>Expected outcome: Null when the weather bonus is off, and otherwise six paragraphs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="level">The weather bonus level.</param>
    /// <param name="includeAirSentence">Whether the air-strike penalty is named.</param>
    public static string? Weather(BonusLevel level, bool includeAirSentence)
    {
        GameLog.Trace("Writing the weather rule at level {0}", level);
        if (level == BonusLevel.Off)
        {
            return null;
        }

        string armor = OrList([.. WeatherRules.SlowingStates(UnitType.Armor, level).Select(Word)]);
        string naval = OrList([.. WeatherRules.SlowingStates(UnitType.Naval, level).Select(Word)]);
        int budget = BattleBudgetCap(level);
        int penalty = WeatherRules.PenaltyOf(level);
        string movement = $"Armor strategic movement is 1 in {armor}, and naval strategic movement is 1 in {naval}. " +
            $"In battle, armor's point budget is {budget} in {armor} and naval's is {budget} in {naval}; infantry pays 2 to enter open ground in snow or rain.";
        string airStrike = includeAirSentence ? $" An air strike is {penalty} lower once when its base or its target is snow, rain, or heat the unit lacks." : string.Empty;
        return string.Join(
            "\n\n",
            "Weather bonus is on: the date is on the turn line, weather changes when that date enters a new month, and every beat of a battle shares the enclosing hex's weather.",
            movement,
            "A strategic ferry into snow is 2 hexes.",
            $"Armor ranged attack is {penalty} lower in snow or heat, including return fire and air-strike counter-fire.{airStrike}",
            "None of these penalties applies to a unit tagged for that weather; a tag is earned by the birth hex. Weather does not change defense, melee, or casualty order.",
            "The Unit Status Weather column names the weather where that unit stands. Birth tags, when the unit has any, follow in parentheses.");
    }

    /// <summary>Lists the terrain names of the cover rule in the reference's order.</summary>
    /// <remarks>
    /// <para>Purpose: The cover clauses name terrains in this order.</para>
    /// <para>When to use: Called by <see cref="TerrainCover"/>.</para>
    /// <para>Expected outcome: Each terrain category with the word the prompt uses for it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static IEnumerable<(string Name, TerrainCoverPair Pair)> CoverEntries() =>
    [
        ("plains", TerrainCoverRules.ForCategory(TacticalMovementCategory.Plains)),
        ("forest", TerrainCoverRules.ForCategory(TacticalMovementCategory.Forests)),
        ("mountain", TerrainCoverRules.ForCategory(TacticalMovementCategory.Mountains)),
        ("wetlands", TerrainCoverRules.ForCategory(TacticalMovementCategory.Wetlands)),
        ("desert", TerrainCoverRules.ForCategory(TacticalMovementCategory.Desert)),
        ("arctic", TerrainCoverRules.ForCategory(TacticalMovementCategory.Arctic)),
        ("coastal", TerrainCoverRules.ForCategory(TacticalMovementCategory.Coastal)),
        ("water", TerrainCoverRules.ForCategory(TacticalMovementCategory.Water)),
    ];

    /// <summary>Writes one clause of the cover rule for one kind of shooter.</summary>
    /// <remarks>
    /// <para>Purpose: Groups the terrains by the cover they give and names the best first.</para>
    /// <para>When to use: Called by <see cref="TerrainCover"/>.</para>
    /// <para>Expected outcome: A clause, or null when no terrain gives that shooter cover.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shooter">Whether the clause is for surface fire or air strikes.</param>
    /// <param name="lead">The words that start the clause.</param>
    private static string? CoverClause(TerrainCoverShooter shooter, string lead)
    {
        List<(int Cover, List<string> Names)> groups = [];
        foreach ((string name, TerrainCoverPair pair) in CoverEntries())
        {
            int cover = shooter == TerrainCoverShooter.Air ? pair.Air : pair.Surface;
            if (cover <= 0)
            {
                continue;
            }

            int at = groups.FindIndex(group => group.Cover == cover);
            if (at < 0)
            {
                groups.Add((cover, [name]));
            }
            else
            {
                groups[at].Names.Add(name);
            }
        }

        if (groups.Count == 0)
        {
            return null;
        }

        List<(int Cover, List<string> Names)> ordered = [.. groups.OrderByDescending(group => group.Cover)];
        string tail = string.Concat(ordered.Skip(1).Select(group => $", or {group.Cover} lower for {OrList(group.Names)}"));
        return $"{lead} a hex whose main terrain is {OrList(ordered[0].Names)} needs a roll {ordered[0].Cover} lower{tail}.";
    }

    /// <summary>Writes the terrain cover rule.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches which terrain lowers the hit chance of ranged fire and air strikes.</para>
    /// <para>When to use: Called when the rules are written.</para>
    /// <para>Expected outcome: One paragraph that starts with <c>Terrain cover:</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static string TerrainCover()
    {
        GameLog.Trace("Writing the terrain cover rule");
        List<string> clauses = [];
        if (CoverClause(TerrainCoverShooter.Surface, "ranged fire at") is { } surface)
        {
            clauses.Add(surface);
        }

        if (CoverClause(TerrainCoverShooter.Air, "An air strike on units in") is { } air)
        {
            clauses.Add(air);
        }

        clauses.Add("Melee, return fire, anti-air fire, and strikes on infrastructure ignore cover. A city hex uses the higher of its terrain cover and city cover in each column. A rugged hex uses the higher of its terrain cover and rugged ground cover.");
        return "Terrain cover: " + string.Join(' ', clauses);
    }
}
