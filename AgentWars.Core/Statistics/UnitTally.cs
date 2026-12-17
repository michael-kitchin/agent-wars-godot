using System.Text.Json.Serialization;

namespace AgentWars.Core.Statistics;

/// <summary>A count of a side's units, by type.</summary>
/// <remarks>
/// <para>Purpose: The charts draw built units and mercenaries by type. A tally of mercenaries leaves <see cref="Missile"/> at 0, because no missile is hired.</para>
/// <para>When to use: In <see cref="SideStatistics"/>.</para>
/// <para>Expected outcome: An immutable value with five counts.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Infantry">The infantry units.</param>
/// <param name="Armor">The armor units.</param>
/// <param name="Naval">The naval units.</param>
/// <param name="Air">The air units.</param>
/// <param name="Missile">The missiles.</param>
public sealed record UnitTally(int Infantry, int Armor, int Naval, int Air, int Missile)
{
    /// <summary>The count of every type together.</summary>
    /// <remarks>
    /// <para>Purpose: The "Total" filter of a chart.</para>
    /// <para>When to use: Read by the charts.</para>
    /// <para>Expected outcome: The sum of the five counts. It is worked out, never stored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [JsonIgnore]
    public int Total => Infantry + Armor + Naval + Air + Missile;
}
