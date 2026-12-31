using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Geometry;
using AgentWars.Core.Losses;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Reports;

namespace AgentWars.Presentation.Battles.Reports;

/// <summary>What a beat's report is built from.</summary>
/// <remarks>
/// <para>Purpose: Gathers the facts so that <see cref="BeatReport.Build"/> stays within the argument limit.</para>
/// <para>When to use: When a beat's playback starts.</para>
/// <para>Expected outcome: Plain values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Before">The view that the beat was played from.</param>
/// <param name="After">The view that follows the beat.</param>
/// <param name="Playback">What the beat did.</param>
/// <param name="Viewer">The seat of this client.</param>
/// <param name="SeatOrder">The seats in the order of the match.</param>
/// <param name="SideName">Names the side of an owner.</param>
public sealed record BeatReportInput(BattleView Before, BattleView After, BeatPlayback Playback, SeatId? Viewer, IReadOnlyList<SeatId> SeatOrder, Func<Owner, string> SideName);

/// <summary>Builds the report of one beat of a battle.</summary>
/// <remarks>
/// <para>Purpose: Tells the player what the beat cost each side, by cause, as a turn's report does: "Your Losses", "{name} Losses", "Neutral Losses" and "Updates" with the fortifications that absorbed hits, and under each side the sub-units that were hit and still stand. It reads the loss lines of the turn report, so the words are the same.</para>
/// <para>When to use: When the playback of a beat starts.</para>
/// <para>Expected outcome: A report, or null when the beat had nothing to show.</para>
/// <para>Exceptions: <see cref="ArgumentNullException"/> for a null input.</para>
/// </remarks>
public static class BeatReport
{
    /// <summary>Builds the report of a beat.</summary>
    /// <remarks>
    /// <para>Purpose: Sorts the beat's losses with the core's own sorting, then lays them out in the turn report's sections.</para>
    /// <para>When to use: Once for each beat that played.</para>
    /// <para>Expected outcome: The report, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The facts.</param>
    public static ReportText? Build(BeatReportInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        BeatPlayback playback = input.Playback;
        Dictionary<SubUnitId, SubUnit> removed = [];
        foreach (SubUnit unit in playback.RangedRemoved.Concat(playback.MeleeRemoved))
        {
            removed[unit.Id] = unit;
        }

        var lossInput = new TacticalLossInput
        {
            DirectFire = playback.KillsByDirectFire,
            ReturnFire = playback.KillsByReturnFire,
            Melee = playback.KillsByMelee,
            AirStrike = playback.KillsByAirStrike,
            Removed = [.. removed.Values],
            BeforeFerry = Units(input.Before),
            After = Units(input.After),
            StrikeMoves = playback.StrikeMoves,
            DropMoves = playback.DropMoves,
        };
        TurnLossSummary losses = TacticalLosses.Summarize(lossInput);
        Dictionary<Owner, PlayerLossSummary> summaries = losses.ByOwner.ToDictionary(row => row.Owner, row => row.Summary);
        Dictionary<Owner, ImmutableArray<ReportLine>> extra = [];
        List<ReportLine> updates = [];
        foreach ((Owner owner, ReportLine line) in Damaged(playback, removed.Keys, losses))
        {
            extra[owner] = [line];
        }

        IReadOnlyDictionary<HexCell, string> codes = input.Before.Cells.ToDictionary(cell => cell.Cell, cell => cell.Code);
        foreach ((Owner? who, ReportLine line) in StrikeLines.Fortifications(playback.Fortifications, codes))
        {
            if (who is { } owner)
            {
                extra[owner] = [.. extra.GetValueOrDefault(owner, []), line];
            }
            else
            {
                updates.Add(line);
            }
        }

        ImmutableArray<ReportSection>.Builder sections = ImmutableArray.CreateBuilder<ReportSection>();
        sections.AddRange(TurnLossSections.Build(summaries, input.Viewer, input.SeatOrder, input.SideName, extra));
        if (updates.Count > 0)
        {
            sections.Add(new ReportSection("Updates", null, [.. updates]));
        }

        return sections.Count == 0 ? null : new ReportText(sections.ToImmutable());
    }

    /// <summary>Writes each owner's line of damaged sub-units.</summary>
    /// <remarks>
    /// <para>Purpose: A sub-unit that was hit and still stands is told of, once, in the order of its first hit.</para>
    /// <para>When to use: While a beat's report is built.</para>
    /// <para>Expected outcome: One "Damaged" line for each owner with such a sub-unit. A sub-unit destroyed in the same beat is only under the losses.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="playback">What the beat did.</param>
    /// <param name="removed">The sub-units that fire or melee removed.</param>
    /// <param name="losses">The beat's losses by owner.</param>
    private static IEnumerable<(Owner Owner, ReportLine Line)> Damaged(BeatPlayback playback, IEnumerable<SubUnitId> removed, TurnLossSummary losses)
    {
        HashSet<UnitId> gone =
        [
            .. removed.Concat(playback.AirRemoved.Select(unit => unit.Id)).Select(TacticalLossIds.Encode),
            .. losses.ByOwner.SelectMany(row => LossBuckets.All.SelectMany(bucket => row.Summary.Of(bucket))).Select(unit => unit.Unit).OfType<UnitId>(),
        ];
        return playback.Damaged
            .DistinctBy(row => row.Unit)
            .Where(row => !gone.Contains(TacticalLossIds.Encode(row.Unit)))
            .GroupBy(row => row.Owner)
            .Select(group => (group.Key, LossLines.UnitLine("Damaged", [.. group.Select(row => new LostUnit(row.Unit.Parent.Type, BattleLabels.Of(row.Unit), TacticalLossIds.Encode(row.Unit)))])));
    }

    /// <summary>Turns a battle view's rows into the sub-units that the core's sorting reads.</summary>
    /// <param name="view">The view.</param>
    private static ImmutableArray<SubUnit> Units(BattleView view) =>
        [.. view.Units.Select(row =>
        {
            SubUnitId id = SubUnitId.TryParse(row.Id) ?? throw new FormatException("A sub-unit's ID cannot be read.");
            return new SubUnit(id, row.Owner, row.Type, row.Cell) { EmbarkedOn = SubUnitId.TryParse(row.EmbarkedOn), IsMercenary = row.IsMercenary, StepsLost = row.StepsLost };
        })];
}
