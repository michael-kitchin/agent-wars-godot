using System.Collections.Immutable;
using AgentWars.Core.Units;

namespace AgentWars.Core.Losses;

/// <summary>The units one owner lost in a turn, by cause.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's PlayerLossSummary.</para>
/// <para>When to use: In the loss notes of a commander.</para>
/// <para>Expected outcome: An immutable value that holds an array for each of the six groups.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Ranged">Lost to direct fire.</param>
/// <param name="Melee">Lost in melee.</param>
/// <param name="ReturnFire">Lost to return fire.</param>
/// <param name="AirStrike">Lost to air strikes.</param>
/// <param name="MissileStrike">Lost to missile strikes.</param>
/// <param name="Other">Lost for other reasons.</param>
public sealed record PlayerLossSummary(ImmutableArray<LostUnit> Ranged, ImmutableArray<LostUnit> Melee, ImmutableArray<LostUnit> ReturnFire, ImmutableArray<LostUnit> AirStrike, ImmutableArray<LostUnit> MissileStrike, ImmutableArray<LostUnit> Other)
{
    /// <summary>A summary with no losses.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's emptyPlayerLossSummary.</para>
    /// <para>When to use: When an owner lost nothing.</para>
    /// <para>Expected outcome: Six empty arrays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static PlayerLossSummary Empty { get; } = new([], [], [], [], [], []);

    /// <summary>Gives the units of one group.</summary>
    /// <remarks>
    /// <para>Purpose: Lets code loop over the groups.</para>
    /// <para>When to use: When groups are handled in turn.</para>
    /// <para>Expected outcome: The group's array.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="bucket">The group.</param>
    public ImmutableArray<LostUnit> Of(LossBucket bucket) => bucket switch
    {
        LossBucket.Ranged => Ranged,
        LossBucket.Melee => Melee,
        LossBucket.ReturnFire => ReturnFire,
        LossBucket.AirStrike => AirStrike,
        LossBucket.MissileStrike => MissileStrike,
        _ => Other,
    };

    /// <summary>Gives a copy with one group replaced.</summary>
    /// <remarks>
    /// <para>Purpose: Builds a summary one group at a time.</para>
    /// <para>When to use: When a group is filled or an attribution is added.</para>
    /// <para>Expected outcome: A new summary.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="bucket">The group.</param>
    /// <param name="units">The group's new units.</param>
    public PlayerLossSummary With(LossBucket bucket, ImmutableArray<LostUnit> units) => bucket switch
    {
        LossBucket.Ranged => this with { Ranged = units },
        LossBucket.Melee => this with { Melee = units },
        LossBucket.ReturnFire => this with { ReturnFire = units },
        LossBucket.AirStrike => this with { AirStrike = units },
        LossBucket.MissileStrike => this with { MissileStrike = units },
        _ => this with { Other = units },
    };

    /// <summary>Joins summaries into one.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's mergePlayerLossSummaries: each group holds the units of every part, in order.</para>
    /// <para>When to use: When the losses of every other owner are shown together.</para>
    /// <para>Expected outcome: The merged summary.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="parts">The summaries.</param>
    public static PlayerLossSummary Merge(IEnumerable<PlayerLossSummary> parts)
    {
        PlayerLossSummary[] all = [.. parts];
        PlayerLossSummary merged = Empty;
        foreach (LossBucket bucket in LossBuckets.All)
        {
            merged = merged.With(bucket, [.. all.SelectMany(part => part.Of(bucket))]);
        }

        return merged;
    }

    /// <summary>Lists the IDs of every unit in the summary.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's lostUnitIdsOf for one summary.</para>
    /// <para>When to use: When the units that a note lists are compared with another list.</para>
    /// <para>Expected outcome: The IDs in the order of the groups.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IEnumerable<UnitId> UnitIds() => LossBuckets.All.SelectMany(bucket => Of(bucket)).Where(unit => unit.Unit is not null).Select(unit => unit.Unit ?? default);
}
