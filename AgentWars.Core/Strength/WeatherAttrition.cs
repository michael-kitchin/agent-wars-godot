using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Strength;

/// <summary>One step that a unit lost to the weather.</summary>
/// <remarks>
/// <para>Purpose: Lets the turn report name worn units, with the die that did it.</para>
/// <para>When to use: Written by <see cref="WeatherAttrition"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The unit.</param>
/// <param name="Owner">Its owner.</param>
/// <param name="Cell">Its hex.</param>
/// <param name="Weather">The weather there.</param>
/// <param name="Face">The die's face.</param>
/// <param name="Threshold">The highest face that costs a step.</param>
public sealed record WeatherStepLoss(UnitId Unit, Owner Owner, HexCell Cell, WeatherState Weather, int Face, int Threshold);

/// <summary>What the weather did at the end of a turn.</summary>
/// <remarks>
/// <para>Purpose: Carries the new state and the units that lost a step.</para>
/// <para>When to use: Returned by <see cref="WeatherAttrition.Run"/>.</para>
/// <para>Expected outcome: The state unchanged when nothing was lost.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="State">The state after the losses.</param>
/// <param name="Losses">One row for each unit that lost a step.</param>
public sealed record AttritionResult(MatchState State, ImmutableArray<WeatherStepLoss> Losses);

/// <summary>Rolls the weather against the units it can wear down.</summary>
/// <remarks>
/// <para>Purpose: Each exposed unit rolls one d20 from a sequence of its own, so attrition never moves a combat die.</para>
/// <para>When to use: After control changes and before repair.</para>
/// <para>Expected outcome: Weather never destroys a unit, because a unit with one hit left does not roll.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class WeatherAttrition
{
    /// <summary>Rolls every exposed unit, in the order of unit ID as ordinal text.</summary>
    /// <remarks>
    /// <para>Purpose: The seed comes from the match seed and the turn, so a replay rolls the same.</para>
    /// <para>When to use: Once a turn.</para>
    /// <para>Expected outcome: No random sequence is opened when no unit is exposed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state after control changes.</param>
    /// <param name="turn">The turn being resolved.</param>
    /// <param name="random">The random sources.</param>
    public static AttritionResult Run(GameMap map, MatchState state, int turn, IRandomSources random)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(random);
        MatchUnit[] exposed = [.. state.Units.Where(unit => AttritionRules.IsExposed(map, state, unit, turn)).OrderBy(unit => unit.Id.ToString(), StringComparer.Ordinal)];
        if (exposed.Length == 0)
        {
            return new AttritionResult(state, []);
        }

        GameLog.Debug("Rolling weather attrition for {0} units on turn {1}", exposed.Length, turn);
        int threshold = AttritionRules.Threshold(map.Profile.Id, state.Settings.Bonuses.Weather);
        uint seed = StableHash.Of(string.Create(CultureInfo.InvariantCulture, $"{state.Seed}|{turn}|weatherAttrition"));
        IRandomSource source = random.Open(new RandomSequence(RandomPurpose.WeatherAttrition, seed));
        ImmutableArray<WeatherStepLoss>.Builder losses = ImmutableArray.CreateBuilder<WeatherStepLoss>();
        foreach (MatchUnit unit in exposed)
        {
            int face = (int)Math.Floor(source.NextDouble() * CombatValues.DieSides) + 1;
            if (face <= threshold)
            {
                WeatherState weather = WeatherRules.StateAt(map, unit.Cell, turn, state.Settings.Bonuses.StartMonth);
                losses.Add(new WeatherStepLoss(unit.Id, unit.Owner, unit.Cell, weather, face, threshold));
            }
        }

        if (losses.Count == 0)
        {
            return new AttritionResult(state, []);
        }

        HashSet<UnitId> worn = [.. losses.Select(loss => loss.Unit)];
        MatchState after = state with { Units = [.. state.Units.Select(unit => worn.Contains(unit.Id) ? unit with { StepsLost = unit.StepsLost + 1 } : unit)] };
        return new AttritionResult(after, losses.ToImmutable());
    }
}
