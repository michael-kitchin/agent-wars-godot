using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Losses;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Reports;

/// <summary>Turns a turn's unit losses into the lines of a report.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>lossSummaryFromResolution.ts</c>, <c>lossSummary.ts</c> (the cause lines) and <c>lossToastUnitSegments.ts</c>. Losses are sorted into the reference's causes, each side's units are listed by name up to three of a type, and larger counts collapse into groups such as "4x Infantry".</para>
/// <para>When to use: When a turn's report is built.</para>
/// <para>Expected outcome: Per-side loss summaries and their cause lines. Nothing keeps state.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class LossLines
{
    /// <summary>Gives the reference's cause for a loss.</summary>
    /// <remarks>
    /// <para>Purpose: Anti-air fire is the return fire at an attacking air unit, and losses that follow from another loss (a carrier, a base, a drop, a ferry) fall under other losses.</para>
    /// <para>When to use: When losses are sorted.</para>
    /// <para>Expected outcome: The bucket.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cause">The cause.</param>
    public static LossBucket Bucket(LossCause cause) => cause switch
    {
        LossCause.RangedAttack => LossBucket.Ranged,
        LossCause.Melee => LossBucket.Melee,
        LossCause.ReturnFire or LossCause.AntiAir => LossBucket.ReturnFire,
        LossCause.AirStrike => LossBucket.AirStrike,
        LossCause.Missile => LossBucket.MissileStrike,
        _ => LossBucket.Other,
    };

    /// <summary>Gives the label of a cause line.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's labels.</para>
    /// <para>When to use: In each cause line.</para>
    /// <para>Expected outcome: The label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="bucket">The cause.</param>
    public static string Label(LossBucket bucket) => bucket switch
    {
        LossBucket.Ranged => "Ranged attack",
        LossBucket.Melee => "Melee attack",
        LossBucket.ReturnFire => "Return fire",
        LossBucket.AirStrike => "Air strike",
        LossBucket.MissileStrike => "Missile strike",
        _ => "Other losses",
    };

    /// <summary>Sorts losses into each side's summary.</summary>
    /// <remarks>
    /// <para>Purpose: A unit counts once, in the cause of its first loss row, and keeps the order of the rows.</para>
    /// <para>When to use: With the losses of one seat's report, its own and the enemy's that it sees.</para>
    /// <para>Expected outcome: One summary for each side that lost a unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="losses">The losses.</param>
    /// <param name="name">Gives a unit's display name.</param>
    public static ImmutableDictionary<Owner, PlayerLossSummary> Summaries(IEnumerable<UnitLoss> losses, Func<UnitId, string> name)
    {
        ArgumentNullException.ThrowIfNull(losses);
        ArgumentNullException.ThrowIfNull(name);
        Dictionary<Owner, PlayerLossSummary> byOwner = [];
        HashSet<UnitId> claimed = [];
        foreach (UnitLoss loss in losses)
        {
            if (!claimed.Add(loss.Unit))
            {
                continue;
            }

            LossBucket bucket = Bucket(loss.Cause);
            PlayerLossSummary summary = byOwner.GetValueOrDefault(loss.Owner, PlayerLossSummary.Empty);
            byOwner[loss.Owner] = summary.With(bucket, summary.Of(bucket).Add(new LostUnit(loss.Unit.Type, name(loss.Unit), loss.Unit)));
        }

        return byOwner.ToImmutableDictionary();
    }

    /// <summary>Writes the cause lines of one side.</summary>
    /// <remarks>
    /// <para>Purpose: "Ranged attack: 1st Infantry, 2nd Armor, 4x Infantry". Named units come first in the order lost, then the groups in the reference's order.</para>
    /// <para>When to use: For each side's section.</para>
    /// <para>Expected outcome: One line for each cause that has a loss.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="summary">The side's summary.</param>
    public static ImmutableArray<ReportLine> CauseLines(PlayerLossSummary summary)
    {
        ArgumentNullException.ThrowIfNull(summary);
        ImmutableArray<ReportLine>.Builder lines = ImmutableArray.CreateBuilder<ReportLine>();
        foreach (LossBucket bucket in LossBuckets.All)
        {
            ImmutableArray<LostUnit> units = summary.Of(bucket);
            if (units.IsEmpty)
            {
                continue;
            }

            lines.Add(UnitLine(Label(bucket), units));
        }

        return lines.ToImmutable();
    }

    /// <summary>Writes one line that lists units after a label.</summary>
    /// <remarks>
    /// <para>Purpose: "Damaged: 2nd Armor, 5th Infantry". Up to three units of a type are named with their flags, and more collapse into a group such as "5x Infantry". Named units come first in the order given, then the groups in the reference's order.</para>
    /// <para>When to use: For each cause line, and for the damaged and worn lines.</para>
    /// <para>Expected outcome: The line.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null label.</para>
    /// </remarks>
    /// <param name="label">The words before the colon.</param>
    /// <param name="units">The units, each once.</param>
    public static ReportLine UnitLine(string label, IReadOnlyList<LostUnit> units)
    {
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(units);
        return Line(label, Entries(units), _ => ", ", string.Empty);
    }

    /// <summary>Writes one sentence that lists units after a label.</summary>
    /// <remarks>
    /// <para>Purpose: "6 units repaired: 1st Armor and 5x Infantry." The units are named and grouped as in <see cref="UnitLine"/>, and joined as prose, because the sentences of Updates end with a full stop.</para>
    /// <para>When to use: For the repaired line.</para>
    /// <para>Expected outcome: The sentence, with a serial comma for three or more entries.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="label">The words before the colon.</param>
    /// <param name="units">The units, each once.</param>
    public static ReportLine UnitSentence(string label, IReadOnlyList<LostUnit> units)
    {
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(units);
        ImmutableArray<ReportRun> entries = Entries(units);
        return Line(label, entries, index => index < entries.Length - 1 ? ", " : entries.Length == 2 ? " and " : ", and ", ".");
    }

    /// <summary>Gives the names and groups of a list of units.</summary>
    /// <remarks>
    /// <para>Purpose: One place decides which units are named and which types collapse.</para>
    /// <para>When to use: By <see cref="UnitLine"/> and <see cref="UnitSentence"/>.</para>
    /// <para>Expected outcome: The named units in the order given, then the groups. Two units of one name, such as those of two sides, each keep their own ID and so their own flag.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="units">The units, each once.</param>
    private static ImmutableArray<ReportRun> Entries(IReadOnlyList<LostUnit> units)
    {
        LossEntrySplit split = LossEntries.Split(units.Select(unit => new LossUnit(IdOf(unit), unit.Type, unit.DisplayName)));
        return
        [
            .. split.Named.Select(named => new ReportRun(ReportRunKind.Unit, named.Name, units.First(unit => IdOf(unit) == named.Id && unit.DisplayName == named.Name && unit.Type == named.Type).Unit, named.Type)),
            .. split.Groups.Select(group => new ReportRun(ReportRunKind.Group, group.Text, null, group.Type)),
        ];

        static string IdOf(LostUnit unit) => unit.Unit is { } id ? id.ToString() : string.Empty;
    }

    /// <summary>Joins a label and entries into one line.</summary>
    /// <remarks>
    /// <para>Purpose: The line and the sentence differ only in their separators and their end.</para>
    /// <para>When to use: By <see cref="UnitLine"/> and <see cref="UnitSentence"/>.</para>
    /// <para>Expected outcome: The label, a colon and the entries.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">The words before the colon.</param>
    /// <param name="entries">The names and groups.</param>
    /// <param name="before">The separator before the entry of an index, from the second one on.</param>
    /// <param name="end">The end of the line.</param>
    private static ReportLine Line(string label, ImmutableArray<ReportRun> entries, Func<int, string> before, string end)
    {
        ImmutableArray<ReportRun>.Builder runs = ImmutableArray.CreateBuilder<ReportRun>();
        runs.Add(ReportRun.Plain(label + ": "));
        for (int index = 0; index < entries.Length; index++)
        {
            if (index > 0)
            {
                runs.Add(ReportRun.Plain(before(index)));
            }

            runs.Add(entries[index]);
        }

        if (end.Length > 0)
        {
            runs.Add(ReportRun.Plain(end));
        }

        return new ReportLine(runs.ToImmutable());
    }
}
