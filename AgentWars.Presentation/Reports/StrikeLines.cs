using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Text;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Reports;

/// <summary>Writes the missile and fortification sentences of a report.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>missileStrikeReport.ts</c>, <c>fortificationReport.ts</c> and <c>fortificationUpdateLines.ts</c>. Strikes are grouped by the side that held the target, fortification hits by the side that held the fortified hex, and each group is one sentence. The report a seat receives already holds only what it may see, so no visibility test is repeated here.</para>
/// <para>When to use: When a turn's report is built.</para>
/// <para>Expected outcome: One line for each side that took a strike or absorbed a hit, keyed by that side. Nothing keeps state.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StrikeLines
{
    /// <summary>Writes the missile sentences.</summary>
    /// <remarks>
    /// <para>Purpose: "Missile strike in A and B destroyed 2 city cells and an airport; 1 squadron lost."</para>
    /// <para>When to use: For a turn's missile strikes.</para>
    /// <para>Expected outcome: One line for each side that held a target, and for a target that nobody held under the null key (Neutral's own hexes are held by Neutral).</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="strikes">The strikes.</param>
    /// <param name="losses">The turn's losses, for the squadrons that a strike destroyed on the ground.</param>
    /// <param name="controllerOf">Says who holds a hex, or null for nobody.</param>
    /// <param name="codes">The code of each hex.</param>
    public static ImmutableArray<(Owner? Controller, ReportLine Line)> Missiles(IEnumerable<MissileStrikeReport> strikes, IEnumerable<UnitLoss> losses, Func<HexCell, Owner?> controllerOf, IReadOnlyDictionary<HexCell, string> codes)
    {
        ArgumentNullException.ThrowIfNull(strikes);
        ArgumentNullException.ThrowIfNull(losses);
        ArgumentNullException.ThrowIfNull(controllerOf);
        ArgumentNullException.ThrowIfNull(codes);
        UnitLoss[] air = [.. losses.Where(loss => loss.Cause == LossCause.Missile && loss.Unit.Type == UnitType.Air)];
        List<(Owner? Key, List<MissileStrikeReport> Group)> groups = [];
        foreach (MissileStrikeReport strike in strikes)
        {
            Owner? key = controllerOf(strike.Target);
            (Owner? Key, List<MissileStrikeReport> Group) found = groups.FirstOrDefault(group => group.Key == key);
            if (found.Group is null)
            {
                found = (key, []);
                groups.Add(found);
            }

            found.Group.Add(strike);
        }

        return [.. groups.Select(group => (group.Key, ReportLine.Of(MissileSentence(group.Group, air, codes))))];
    }

    /// <summary>Writes the fortification sentences.</summary>
    /// <remarks>
    /// <para>Purpose: "Fortifications in A absorbed 3 hits."</para>
    /// <para>When to use: For a turn's fortification reports.</para>
    /// <para>Expected outcome: One line for each controller whose fortifications lost cells. A hex that lost none adds nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reports">The reports.</param>
    /// <param name="codes">The code of each hex.</param>
    public static ImmutableArray<(Owner? Controller, ReportLine Line)> Fortifications(IEnumerable<FortificationReport> reports, IReadOnlyDictionary<HexCell, string> codes)
    {
        ArgumentNullException.ThrowIfNull(reports);
        ArgumentNullException.ThrowIfNull(codes);
        ImmutableArray<(Owner? Controller, ReportLine Line)>.Builder lines = ImmutableArray.CreateBuilder<(Owner? Controller, ReportLine Line)>();
        foreach (IGrouping<Owner?, FortificationReport> group in reports.GroupBy(report => report.Owner))
        {
            FortificationReport[] hit = [.. group.Where(report => report.Lost > 0)];
            if (hit.Length == 0)
            {
                continue;
            }

            int total = hit.Sum(report => report.Lost);
            lines.Add((group.Key, ReportLine.Of($"Fortifications in {ProseList.Hexes(hit.Select(report => codes.GetValueOrDefault(report.Cell)))} absorbed {ReportText.Count(total, "hit", "hits")}.")));
        }

        return lines.ToImmutable();
    }

    /// <summary>Writes one missile sentence for a group of strikes.</summary>
    /// <remarks>
    /// <para>Purpose: Adds up what the strikes destroyed.</para>
    /// <para>When to use: By <see cref="Missiles"/>.</para>
    /// <para>Expected outcome: The sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="group">The strikes on one side's hexes.</param>
    /// <param name="air">The air units that missiles destroyed.</param>
    /// <param name="codes">The code of each hex.</param>
    private static string MissileSentence(List<MissileStrikeReport> group, UnitLoss[] air, IReadOnlyDictionary<HexCell, string> codes)
    {
        string?[] parts =
        [
            Phrase(group.Sum(strike => strike.Urban), "city cell", "city cells"),
            Phrase(group.Sum(strike => strike.Airports), "airport", "airports"),
            Phrase(group.Sum(strike => strike.Seaports), "seaport", "seaports"),
            Phrase(group.Sum(strike => strike.Fortifications), "fortification", "fortifications"),
        ];
        string[] phrases = [.. parts.OfType<string>()];
        string destroyed = phrases.Length == 0 ? "destroyed nothing" : "destroyed " + ProseList.WithSerialComma(phrases);
        HashSet<HexCell> targets = [.. group.Select(strike => strike.Target)];
        int squadrons = air.Count(loss => targets.Contains(loss.Cell));
        string squadron = squadrons == 0 ? string.Empty : "; " + ReportText.Count(squadrons, "squadron", "squadrons") + " lost";
        return $"Missile {(group.Count == 1 ? "strike" : "strikes")} in {ProseList.Hexes(group.Select(strike => codes.GetValueOrDefault(strike.Target)))} {destroyed}{squadron}.";
    }

    /// <summary>Writes a count with its noun, or nothing for none.</summary>
    /// <remarks>
    /// <para>Purpose: A missile sentence names only what was destroyed.</para>
    /// <para>When to use: By <see cref="MissileSentence"/>.</para>
    /// <para>Expected outcome: "2 airports", or null for a count of zero.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="count">The count.</param>
    /// <param name="singular">The singular.</param>
    /// <param name="plural">The plural.</param>
    private static string? Phrase(int count, string singular, string plural) => count <= 0 ? null : ReportText.Count(count, singular, plural);
}
