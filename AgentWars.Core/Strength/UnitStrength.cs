using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Strength;

/// <summary>How many hits a unit takes.</summary>
/// <remarks>
/// <para>Purpose: The only place the hit counts of the step losses option appear, so that combat, battles, prompts and the client agree.</para>
/// <para>When to use: Whenever a rule or a text needs a unit's hits, its hits left or whether it is damaged.</para>
/// <para>Expected outcome: With the option off every unit takes one hit, which is the game without the option.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class UnitStrength
{
    /// <summary>The hits that destroy a whole unit of a type.</summary>
    /// <remarks>
    /// <para>Purpose: Gives infantry and air two hits, armor and naval three, and a missile one.</para>
    /// <para>When to use: For the strength of a type, such as in a rules text or an assumed enemy.</para>
    /// <para>Expected outcome: 1 for every type when step losses are off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settings">The options of the match.</param>
    /// <param name="type">The unit type.</param>
    public static int MaxHits(MatchSettings settings, UnitType type)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return settings.StepLosses ? MaxHitsWithStepLosses(type) : 1;
    }

    /// <summary>The hits that destroy a whole unit of a type when step losses are on.</summary>
    /// <remarks>
    /// <para>Purpose: One table of the strengths, for a caller that has no match, such as a reader that checks stored values.</para>
    /// <para>When to use: Through <see cref="MaxHits"/> wherever the match's options are known.</para>
    /// <para>Expected outcome: 3 for armor and naval, 2 for infantry and air, 1 for a missile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    public static int MaxHitsWithStepLosses(UnitType type) => type switch
        {
            UnitType.Armor or UnitType.Naval => 3,
            UnitType.Infantry or UnitType.Air => 2,
            _ => 1,
        };

    /// <summary>The hits that a unit can still take, the last of which destroys it.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="MaxHits"/> less the steps lost.</para>
    /// <para>When to use: To choose who takes a hit and whether a hit destroys.</para>
    /// <para>Expected outcome: At least 1, because a unit that exists has not been destroyed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settings">The options of the match.</param>
    /// <param name="unit">The unit.</param>
    public static int HitsLeft(MatchSettings settings, MatchUnit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        return HitsLeft(settings, unit.Type, unit.StepsLost);
    }

    /// <summary>The hits left of a unit of a type that has lost some steps.</summary>
    /// <remarks>
    /// <para>Purpose: For a caller that holds a view row and no match unit.</para>
    /// <para>When to use: To show strength.</para>
    /// <para>Expected outcome: At least 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settings">The options of the match.</param>
    /// <param name="type">The unit type.</param>
    /// <param name="stepsLost">The steps lost.</param>
    public static int HitsLeft(MatchSettings settings, UnitType type, int stepsLost) => Math.Max(1, MaxHits(settings, type) - stepsLost);

    /// <summary>How many units each number of hits destroys, by the rule of who takes a hit.</summary>
    /// <remarks>
    /// <para>Purpose: Odds and estimates count hits left by the same rule as combat: a hit goes to the group with the most units alive, a tie to the lowest group, then to the lowest casualty order and the most hits left.</para>
    /// <para>When to use: When an estimate turns a number of hits into units destroyed.</para>
    /// <para>Expected outcome: Entry k holds the units destroyed by k hits, from 0 to the total hits left. With one hit for each unit, entry k is k.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="units">Each unit's group, such as the rank of its hex, its type and its hits left.</param>
    public static ImmutableArray<int> DestroyedByHits(IReadOnlyList<(int Group, UnitType Type, int HitsLeft)> units)
    {
        ArgumentNullException.ThrowIfNull(units);
        List<(int Group, UnitType Type, int HitsLeft)> alive = [.. units];
        ImmutableArray<int>.Builder destroyed = ImmutableArray.CreateBuilder<int>();
        destroyed.Add(0);
        int gone = 0;
        while (alive.Count > 0)
        {
            int group = alive.GroupBy(unit => unit.Group).OrderByDescending(held => held.Count()).ThenBy(held => held.Key).First().Key;
            int victim = -1;
            for (int index = 0; index < alive.Count; index++)
            {
                if (alive[index].Group != group)
                {
                    continue;
                }

                int order = victim < 0 ? -1 : CombatValues.CompareCasualtyOrder(alive[index].Type, alive[victim].Type);
                if (order < 0 || (order == 0 && alive[index].HitsLeft > alive[victim].HitsLeft))
                {
                    victim = index;
                }
            }

            (int Group, UnitType Type, int HitsLeft) hit = alive[victim];
            if (hit.HitsLeft > 1)
            {
                alive[victim] = hit with { HitsLeft = hit.HitsLeft - 1 };
            }
            else
            {
                alive.RemoveAt(victim);
                gone++;
            }

            destroyed.Add(gone);
        }

        return destroyed.ToImmutable();
    }

    /// <summary>Whether a unit has lost a step.</summary>
    /// <remarks>
    /// <para>Purpose: Names the test for repair, marks and reports.</para>
    /// <para>When to use: Before repairing a unit or showing its strength.</para>
    /// <para>Expected outcome: True when the unit has a step to regain.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    public static bool IsDamaged(MatchUnit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        return unit.StepsLost > 0;
    }
}
