using System.Globalization;
using AgentWars.Core.Logging;
using AgentWars.Core.Randomness;
using AgentWars.Core.State;

namespace AgentWars.Core.Battles.Beats;

/// <summary>Gives the seeds of a battle's beat.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>tacticalCombatSeed</c> and <c>tacticalSubUnitLayoutSeed32</c>. One combat stream serves every phase of a beat, in phase order.</para>
/// <para>When to use: When the host or a test opens the combat stream of a beat.</para>
/// <para>Expected outcome: The same seed for the same match seed, turn, beat and layout.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BeatSeeds
{
    /// <summary>Hashes where the sub-units stand.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the dice of a beat depend on the layout, so two layouts do not share their draws.</para>
    /// <para>When to use: By <see cref="Combat"/>.</para>
    /// <para>Expected outcome: The FNV-1a hash of the sorted <c>id:cell</c> texts joined with a bar.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null list.</para>
    /// </remarks>
    /// <param name="units">The sub-units on the field.</param>
    public static uint Layout(IEnumerable<SubUnit> units)
    {
        ArgumentNullException.ThrowIfNull(units);
        return StableHash.Of(string.Join('|', units.Select(unit => string.Create(CultureInfo.InvariantCulture, $"{unit.Id}:{unit.Cell}")).Order(StringComparer.Ordinal)));
    }

    /// <summary>Gives the seed of the combat stream of one beat.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalCombatSeed</c> with a layout.</para>
    /// <para>When to use: At the start of a beat that fires, strikes or fights in melee.</para>
    /// <para>Expected outcome: The match seed plus 7919 for each strategic turn, 104729 for each beat and the layout hash, modulo 2 to the 32.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="state">The match, for its seed.</param>
    /// <param name="battle">The battle.</param>
    public static uint Combat(MatchState state, Battle battle) => Combat(state, battle, true);

    /// <summary>Gives the seed of the combat stream of one beat, with or without the layout.</summary>
    /// <remarks>
    /// <para>Purpose: The reference seeds a move projection without the layout and a beat with it.</para>
    /// <para>When to use: Pass false only where the reference calls <c>tacticalCombatSeed</c> with no layout.</para>
    /// <para>Expected outcome: As <see cref="Combat(MatchState, Battle)"/>, with the layout hash left out when false.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="state">The match, for its seed.</param>
    /// <param name="battle">The battle.</param>
    /// <param name="withLayout">Whether the sub-unit layout is part of the seed.</param>
    public static uint Combat(MatchState state, Battle battle, bool withLayout)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(battle);
        GameLog.Trace("Seeding the combat of battle {0}, beat {1}", battle.Id, battle.Beat);
        return unchecked(state.Seed + ((uint)battle.StrategicTurn * 7919u) + ((uint)battle.Beat * 104729u) + (withLayout ? Layout(battle.SubUnits) : 0u));
    }
}
