using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;

namespace AgentWars.Core.Battles.Beats;

/// <summary>Tells whether a beat of a battle was quiet.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>tacticalQuietBeat.ts</c>. A quiet beat has no attack shot, no anti-air fire, no melee and nobody who moved closer to the other party. Three quiet beats in a row end an all-AI battle.</para>
/// <para>When to use: After a beat, to update the quiet streak.</para>
/// <para>Expected outcome: The same answers as the reference for the same dice, positions and activity.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class QuietBeats
{
    /// <summary>The number of quiet beats in a row that ends a battle.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>QUIET_BEATS_TO_END</c>.</para>
    /// <para>When to use: When the quiet streak is compared.</para>
    /// <para>Expected outcome: 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int ToEnd = 3;

    /// <summary>Counts the attack shots of one owner.</summary>
    /// <remarks>
    /// <para>Purpose: Ranged and air strike dice count, and return fire, anti-air, melee and infrastructure counter-fire do not.</para>
    /// <para>When to use: For each party after the air and ranged phase.</para>
    /// <para>Expected outcome: The number of matching dice.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null list.</para>
    /// </remarks>
    /// <param name="rolls">The dice of the beat.</param>
    /// <param name="owner">The shooter.</param>
    public static int CountAttackShots(IEnumerable<DieRoll> rolls, Owner owner)
    {
        ArgumentNullException.ThrowIfNull(rolls);
        return rolls.Count(roll => roll.Owner == owner && roll.Kind is DieRollKind.Ranged or DieRollKind.AirStrike);
    }

    /// <summary>Tells whether a sub-unit of either party moved closer to the other party's nearest unit.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>anySubUnitMovedCloser</c>. Only a sub-unit that stood in the list before and changed cell is tested, and its nearest enemy is measured before and after.</para>
    /// <para>When to use: After the marches of a beat.</para>
    /// <para>Expected outcome: True when some unit's nearest distance shrank. A party with no unit gives no distance.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null list.</para>
    /// </remarks>
    /// <param name="before">The sub-units before the beat.</param>
    /// <param name="after">The sub-units after the beat.</param>
    /// <param name="lead">The first party.</param>
    /// <param name="opposing">The other party.</param>
    public static bool AnyMovedCloser(IReadOnlyList<SubUnit> before, IReadOnlyList<SubUnit> after, Owner lead, Owner opposing)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        Dictionary<SubUnitId, SubUnit> beforeById = [];
        foreach (SubUnit unit in before)
        {
            beforeById[unit.Id] = unit;
        }

        return after.Any(unit =>
        {
            if ((unit.Owner != lead && unit.Owner != opposing) || !beforeById.TryGetValue(unit.Id, out SubUnit? start) || start.Cell == unit.Cell)
            {
                return false;
            }

            Owner enemy = unit.Owner == lead ? opposing : lead;
            return Nearest(start.Cell, before.Where(other => other.Owner == enemy)) is { } distanceBefore
                && Nearest(unit.Cell, after.Where(other => other.Owner == enemy)) is { } distanceAfter
                && distanceAfter < distanceBefore;
        });
    }

    /// <summary>Tells whether a beat was quiet.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>isQuietBeat</c>.</para>
    /// <para>When to use: After a beat of an all-AI battle.</para>
    /// <para>Expected outcome: True only with no shot of either party, no anti-air fire, no melee and nobody moving closer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="activity">What the beat did.</param>
    /// <param name="movedCloser">Whether a unit moved closer.</param>
    /// <param name="antiAirFired">Whether anti-air fire was rolled.</param>
    public static bool IsQuiet(BeatActivity activity, bool movedCloser, bool antiAirFired) =>
        activity.LeadShots == 0 && activity.OpposingShots == 0 && !antiAirFired && !activity.MeleeFought && !movedCloser;

    /// <summary>Measures the distance from a cell to the nearest of some units.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's nearest distance, which skips pairs it cannot measure.</para>
    /// <para>When to use: By <see cref="AnyMovedCloser"/>.</para>
    /// <para>Expected outcome: The smallest distance, or null with no measurable unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">The cell.</param>
    /// <param name="enemies">The units to measure to.</param>
    private static int? Nearest(HexCell from, IEnumerable<SubUnit> enemies)
    {
        int? best = null;
        foreach (SubUnit enemy in enemies)
        {
            if (HexRange.Distance(from, enemy.Cell) is { } distance && (best is null || distance < best))
            {
                best = distance;
            }
        }

        return best;
    }
}
