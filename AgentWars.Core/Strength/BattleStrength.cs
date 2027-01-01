using AgentWars.Core.Units;

namespace AgentWars.Core.Strength;

/// <summary>How the hits of a battle's sub-units turn back into a unit's hits left.</summary>
/// <remarks>
/// <para>Purpose: The one place that holds the table of the rule. A unit brings all its sub-units into a battle, each with the hits the unit has left, and leaves with the hits that all of them together still stand for.</para>
/// <para>When to use: When a battle ends.</para>
/// <para>Expected outcome: A unit that took no damage leaves as it entered, and no unit gains a hit.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleStrength
{
    /// <summary>The most hits in total that leave armor or a ship with one hit.</summary>
    /// <remarks>
    /// <para>Purpose: Half of the 12 hits of four whole sub-units.</para>
    /// <para>When to use: By <see cref="MostFor"/>.</para>
    /// <para>Expected outcome: A larger total leaves at least two hits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int MostForArmorWithOneHit = 6;

    /// <summary>The most hits in total that leave armor or a ship with two hits.</summary>
    /// <remarks>
    /// <para>Purpose: Three quarters of the 12 hits of four whole sub-units.</para>
    /// <para>When to use: By <see cref="MostFor"/>.</para>
    /// <para>Expected outcome: A larger total leaves all three hits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int MostForArmorWithTwoHits = 9;

    /// <summary>The most hits in total that leave infantry with one hit.</summary>
    /// <remarks>
    /// <para>Purpose: Half of the 16 hits of eight whole sub-units.</para>
    /// <para>When to use: By <see cref="MostFor"/>.</para>
    /// <para>Expected outcome: A larger total leaves both hits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int MostForInfantryWithOneHit = 8;

    /// <summary>The most hits in total that leave an air unit with one hit.</summary>
    /// <remarks>
    /// <para>Purpose: Two thirds of the 6 hits of three whole sub-units.</para>
    /// <para>When to use: By <see cref="MostFor"/>.</para>
    /// <para>Expected outcome: A larger total leaves both hits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int MostForAirWithOneHit = 4;

    /// <summary>The hits a unit has left after a battle it survived.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the table from the unit's entered hits downward: it loses a hit while the total is at most what leaves one hit fewer.</para>
    /// <para>When to use: When a battle ends, for each parent with a survivor.</para>
    /// <para>Expected outcome: Between 1 and the hits it entered with, and never more for a smaller total. A missile has one hit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    /// <param name="enteredHitsLeft">The hits left when the battle started.</param>
    /// <param name="totalHits">The hits left of its living sub-units, with the entered hits of each sub-unit that found no room.</param>
    public static int HitsLeftAfter(UnitType type, int enteredHitsLeft, int totalHits)
    {
        int left = enteredHitsLeft;
        while (left > 1 && totalHits <= MostFor(type, left - 1))
        {
            left--;
        }

        return left;
    }

    /// <summary>The largest total of hits that leaves a unit a number of hits.</summary>
    private static int MostFor(UnitType type, int hitsLeft) => (type, hitsLeft) switch
    {
        (UnitType.Armor or UnitType.Naval, 1) => MostForArmorWithOneHit,
        (UnitType.Armor or UnitType.Naval, 2) => MostForArmorWithTwoHits,
        (UnitType.Infantry, 1) => MostForInfantryWithOneHit,
        (UnitType.Air, 1) => MostForAirWithOneHit,
        _ => 0,
    };
}
