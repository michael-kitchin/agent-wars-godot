using System.Collections.Immutable;

namespace AgentWars.Core.Losses;

/// <summary>Lists the loss groups and their stored names.</summary>
/// <remarks>
/// <para>Purpose: The reference loops over the groups in one fixed order and stores each under a camel case name.</para>
/// <para>When to use: Wherever the notes are written, read or merged.</para>
/// <para>Expected outcome: The groups in order, and the name of each.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class LossBuckets
{
    /// <summary>The groups in the reference's order.</summary>
    /// <remarks>
    /// <para>Purpose: Ranged, melee, return fire, air strike, missile strike, other.</para>
    /// <para>When to use: To loop over every group.</para>
    /// <para>Expected outcome: Six groups.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<LossBucket> All { get; } = [LossBucket.Ranged, LossBucket.Melee, LossBucket.ReturnFire, LossBucket.AirStrike, LossBucket.MissileStrike, LossBucket.Other];

    /// <summary>Gives the stored name of a group.</summary>
    /// <remarks>
    /// <para>Purpose: The key in the JSON of a loss note.</para>
    /// <para>When to use: When a note is written or read.</para>
    /// <para>Expected outcome: The camel case name, such as returnFire.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="bucket">The group.</param>
    public static string Key(LossBucket bucket) => bucket switch
    {
        LossBucket.Ranged => "ranged",
        LossBucket.Melee => "melee",
        LossBucket.ReturnFire => "returnFire",
        LossBucket.AirStrike => "airStrike",
        LossBucket.MissileStrike => "missileStrike",
        _ => "other",
    };
}
