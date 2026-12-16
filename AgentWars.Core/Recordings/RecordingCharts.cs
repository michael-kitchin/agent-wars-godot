using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Relations;
using AgentWars.Core.Seats;
using AgentWars.Core.Statistics;

namespace AgentWars.Core.Recordings;

/// <summary>The statistics and relations that an Electron recording holds, as facts.</summary>
/// <remarks>
/// <para>Purpose: Reads the recording's side statistics, agreements, decisions and attributed losses into the same histories that a live match keeps, so the charts dialog draws a recording as it draws a match. A statistic's turn is the frame's turn. Stances and postures are keyed one turn lower, as the live history keys them, so the charts adapter shifts them back. The terms and reasons of agreements are never read, and no message, prompt or reply is read at all.</para>
/// <para>When to use: Built once by <see cref="MatchRecording.Open"/>, and read by the replay.</para>
/// <para>Expected outcome: Empty histories for a recording with no chart rows. A damaged row is skipped and counted, and never refuses the recording.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RecordingCharts
{
    /// <summary>Keeps the histories that a read produced.</summary>
    /// <remarks>
    /// <para>Purpose: Only <see cref="Read"/> and <see cref="Empty"/> make charts, so the histories are always sorted and hold facts only.</para>
    /// <para>When to use: At the end of a read, and once for the empty charts.</para>
    /// <para>Expected outcome: Charts that hand back the three values unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="statistics">The sorted side statistics and hexes taken.</param>
    /// <param name="relations">The sorted stances, postures, agreements, decisions and attacks.</param>
    /// <param name="turnsWithoutPostures">The statistic turns whose events hold no valid list of postures.</param>
    private RecordingCharts(StatisticsHistory statistics, RelationsHistory relations, ImmutableHashSet<int> turnsWithoutPostures)
    {
        Statistics = statistics;
        Relations = relations;
        TurnsWithoutPostures = turnsWithoutPostures;
    }

    /// <summary>No chart rows at all.</summary>
    /// <remarks>
    /// <para>Purpose: A recording that has none.</para>
    /// <para>When to use: In place of a read.</para>
    /// <para>Expected outcome: Empty histories.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RecordingCharts Empty { get; } = new(StatisticsHistory.Empty, RelationsHistory.Empty, []);

    /// <summary>The side statistics of every recorded frame.</summary>
    /// <remarks>
    /// <para>Purpose: The line charts' numbers.</para>
    /// <para>When to use: When the replay builds a charts snapshot.</para>
    /// <para>Expected outcome: The last event of each turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public StatisticsHistory Statistics { get; }

    /// <summary>The stances, postures, agreements, decisions and attacks.</summary>
    /// <remarks>
    /// <para>Purpose: The relationship stacks and the strips.</para>
    /// <para>When to use: When the replay builds a charts snapshot.</para>
    /// <para>Expected outcome: Facts only. Terms and reasons are empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public RelationsHistory Relations { get; }

    /// <summary>The turns whose events hold no valid list of postures.</summary>
    /// <remarks>
    /// <para>Purpose: Those turns read "not recorded" in the posture strip, as recordings before 3.4.0 do.</para>
    /// <para>When to use: Passed to the charts snapshot builder.</para>
    /// <para>Expected outcome: The statistic turns, not the shifted ones.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableHashSet<int> TurnsWithoutPostures { get; }

    /// <summary>Reads the chart rows.</summary>
    /// <remarks>
    /// <para>Purpose: Unpacks each row into facts and drops the packed bytes with the caller's rows.</para>
    /// <para>When to use: While a recording opens.</para>
    /// <para>Expected outcome: A row that cannot be read is skipped. The log names the row type and the count, and never a payload.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The packed chart rows, in the order they were recorded.</param>
    /// <param name="names">The seat lookup of the recording.</param>
    /// <returns>The charts.</returns>
    internal static RecordingCharts Read(ImmutableArray<PackedChartRow> rows, RecordingNames names)
    {
        ArgumentNullException.ThrowIfNull(names);
        if (rows.IsDefaultOrEmpty)
        {
            return Empty;
        }

        var skipped = new Dictionary<string, int>(StringComparer.Ordinal);
        void Skip(string type) => skipped[type] = skipped.GetValueOrDefault(type) + 1;
        StatisticsHistory statistics = StatisticsHistory.Empty;
        RelationsHistory relations = RelationsHistory.Empty;
        ImmutableHashSet<int>.Builder withoutPostures = ImmutableHashSet.CreateBuilder<int>();
        var latest = new SortedDictionary<int, RecordedStatisticsJson>();
        foreach (PackedChartRow row in rows.Where(row => row.Type == RecordingRows.StatisticsType))
        {
            if (Try(row, out RecordedStatisticsJson? payload) && payload?.TurnNumber is { } turn)
            {
                latest[turn] = payload;
            }
            else
            {
                Skip(row.Type);
            }
        }

        foreach ((int turn, RecordedStatisticsJson payload) in latest)
        {
            if (!TryStatistics(payload, turn, names, ref statistics, ref relations, withoutPostures))
            {
                Skip(RecordingRows.StatisticsType);
            }
        }

        var agreements = new Dictionary<int, AgreementEntry>();
        foreach (PackedChartRow row in rows.Where(row => row.Type == RecordingRows.AgreementType))
        {
            if (!Try(row, out RecordedAgreementJson? payload) || !TryAgreement(payload, row.TurnNumber, names, agreements, ref relations))
            {
                Skip(row.Type);
            }
        }

        foreach (PackedChartRow row in rows.Where(row => row.Type == RecordingRows.DecisionType))
        {
            if (!Try(row, out RecordedDecisionJson? payload) || !TryDecision(payload, row.TurnNumber, agreements, ref relations))
            {
                Skip(row.Type);
            }
        }

        var attacks = new Dictionary<(int Turn, SeatId By, SeatId From), int>();
        foreach (PackedChartRow row in rows.Where(row => row.Type == RecordingRows.LossesType))
        {
            if (!Try(row, out RecordedLossesJson? payload) || !TryLosses(payload, row.TurnNumber, names, attacks))
            {
                Skip(row.Type);
            }
        }

        foreach (((int turn, SeatId by, SeatId from), int units) in attacks.OrderBy(pair => pair.Key.Turn).ThenBy(pair => pair.Key.By.Number).ThenBy(pair => pair.Key.From.Number))
        {
            foreach (AgreementEntry entry in agreements.Values.Where(entry => entry.Seat == by && entry.Counterpart == from))
            {
                relations = relations.Put(new AgreementAttack(entry.Id, turn, units));
            }
        }

        foreach ((string type, int count) in skipped.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            GameLog.Info("A recording has {0} unreadable {1} rows", count, type);
        }

        return new RecordingCharts(statistics.Sorted(), relations.Sorted(), withoutPostures.ToImmutable());
    }

    /// <summary>Unpacks one chart row into its JSON payload.</summary>
    /// <remarks>
    /// <para>Purpose: Turns a damaged row into a false result, so the read can skip and count it without refusing the recording.</para>
    /// <para>When to use: Before each row is read as a statistic, agreement, decision or loss.</para>
    /// <para>Expected outcome: True with the payload when the row unpacks, or false with a null payload when it raises a recording exception.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The packed row.</param>
    /// <param name="payload">The unpacked payload, or null when the row is damaged.</param>
    private static bool Try<T>(PackedChartRow row, out T? payload)
        where T : class
    {
        payload = null;
        try
        {
            payload = RecordingRows.Unpack<T>(new PackedRow(row.RecordId, row.Bytes));
            return true;
        }
        catch (RecordingException)
        {
            return false;
        }
    }

    /// <summary>Reads the side rows, hexes taken, stances and postures of one turn's last statistics event.</summary>
    /// <remarks>
    /// <para>Purpose: Reads everything into copies and keeps them only when the whole event is valid, so a damaged event leaves no partial turn behind. Stances and postures are keyed one turn lower, as the live history keys them.</para>
    /// <para>When to use: Once for each turn, with the last statistics event of that turn.</para>
    /// <para>Expected outcome: True with the histories extended, or false with them unchanged when the event lacks its sides or relationships or holds a damaged field. A turn with no valid posture list is added to <paramref name="withoutPostures"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="payload">The statistics event.</param>
    /// <param name="turn">The turn of the event.</param>
    /// <param name="names">The seat lookup of the recording.</param>
    /// <param name="statistics">The statistics history, replaced on success.</param>
    /// <param name="relations">The relations history, replaced on success.</param>
    /// <param name="withoutPostures">The turns whose events hold no valid list of postures.</param>
    private static bool TryStatistics(RecordedStatisticsJson payload, int turn, RecordingNames names, ref StatisticsHistory statistics, ref RelationsHistory relations, ImmutableHashSet<int>.Builder withoutPostures)
    {
        if (payload.Sides is null || payload.Relationships is null)
        {
            return false;
        }

        try
        {
            var sides = RecordingNames.Guard(payload.Sides).Select(side => SideOf(side, turn, names)).ToList();
            var taken = RecordingNames.Guard(payload.HexesTaken).Select(entry => new HexesTaken(turn, names.Seat(entry.BySeatId), names.Seat(entry.FromSeatId), entry.Hexes ?? throw RecordingNames.Damaged())).ToList();
            var stances = RecordingNames.Guard(payload.Relationships).Select(stance => new StanceEntry(names.Seat(stance.SeatId), names.Seat(stance.TowardSeatId), turn - 1, RecordingNames.Parse(text => StanceNames.TryParse(text) ?? throw RecordingNames.Damaged(), stance.Stance), stance.ReportedTurn ?? throw RecordingNames.Damaged()) { Trust = stance.Trust, Threat = stance.Threat }).ToList();
            List<PostureEntry>? postures = PosturesOf(payload.Postures, turn, names);
            if (postures is null)
            {
                withoutPostures.Add(turn);
            }

            // One merge for each turn: a put for each entry would sort the whole history again every time.
            statistics = statistics.Merge(new StatisticsHistory { Sides = [.. sides], Taken = [.. taken] });
            relations = relations.Merge(new RelationsHistory { Stances = [.. stances], Postures = [.. postures ?? []] });
            return true;
        }
        catch (RecordingException)
        {
            return false;
        }
    }

    /// <summary>Converts one recorded side into a row of side statistics.</summary>
    /// <remarks>
    /// <para>Purpose: Maps the reference's field names onto the live row, so a recording and a match chart the same numbers.</para>
    /// <para>When to use: By the statistics read, for each side of an event.</para>
    /// <para>Expected outcome: The row for the side at the turn. The units lost stay null when the recording has none.</para>
    /// </remarks>
    /// <exception cref="RecordingException">A required number is missing or the seat is unknown.</exception>
    /// <param name="side">The recorded side.</param>
    /// <param name="turn">The turn of the event.</param>
    /// <param name="names">The seat lookup of the recording.</param>
    private static SideStatistics SideOf(RecordedSideJson side, int turn, RecordingNames names) => new()
    {
        Seat = names.Seat(side.SeatId),
        TurnNumber = turn,
        BuiltUnits = TallyOf(side.BuiltUnits ?? throw RecordingNames.Damaged()),
        MercenaryUnits = TallyOf(side.MercenaryUnits ?? throw RecordingNames.Damaged()),
        Hexes = side.Hexes ?? throw RecordingNames.Damaged(),
        ProductionPerTurn = side.ProductionPerTurn ?? throw RecordingNames.Damaged(),
        StoredPoints = side.StoredPoints ?? throw RecordingNames.Damaged(),
        Treasury = side.Treasury ?? throw RecordingNames.Damaged(),
        UpkeepPerTurn = side.UpkeepPerTurn ?? throw RecordingNames.Damaged(),
        UnitsLost = side.UnitsLost,
        CostUsd = side.CostUsd ?? throw RecordingNames.Damaged(),
        IsOut = side.Out == true,
    };

    /// <summary>Converts a recorded count by unit type into a tally.</summary>
    /// <remarks>
    /// <para>Purpose: The reference keys its counts by lower-case type names, and a missing type means none.</para>
    /// <para>When to use: By <see cref="SideOf"/>, for the built and the mercenary units.</para>
    /// <para>Expected outcome: A tally with zero for every type the counts do not name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="counts">The counts keyed by type name.</param>
    private static UnitTally TallyOf(Dictionary<string, int> counts) =>
        new(counts.GetValueOrDefault("infantry"), counts.GetValueOrDefault("armor"), counts.GetValueOrDefault("naval"), counts.GetValueOrDefault("air"), counts.GetValueOrDefault("missile"));

    /// <summary>Reads the postures of a statistics event.</summary>
    /// <remarks>
    /// <para>Purpose: Returns null for a turn with no valid list. An entry with an unknown posture or a missing flag is dropped, so that cell reads "no report".</para>
    /// <para>When to use: By the statistics read.</para>
    /// <para>Expected outcome: The valid entries, keyed one turn lower.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static List<PostureEntry>? PosturesOf(JsonElement? list, int turn, RecordingNames names)
    {
        if (list is not { ValueKind: JsonValueKind.Array } array)
        {
            return null;
        }

        var entries = new List<PostureEntry>();
        foreach (JsonElement item in array.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object
                || !item.TryGetProperty("seatId", out JsonElement seat) || seat.ValueKind != JsonValueKind.String
                || !item.TryGetProperty("posture", out JsonElement posture) || posture.ValueKind != JsonValueKind.String
                || !item.TryGetProperty("declared", out JsonElement declared) || declared.ValueKind is not (JsonValueKind.True or JsonValueKind.False)
                || !item.TryGetProperty("acting", out JsonElement acting) || acting.ValueKind is not (JsonValueKind.True or JsonValueKind.False)
                || Postures.TryParse(posture.GetString()) is not { } known)
            {
                continue;
            }

            try
            {
                entries.Add(new PostureEntry(names.Seat(seat.GetString()), turn - 1, known, declared.GetBoolean(), acting.GetBoolean()));
            }
            catch (RecordingException)
            {
                // A seat the recording does not know is dropped like any other bad entry.
            }
        }

        return entries;
    }

    /// <summary>Reads one agreement event into an entry and a version.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the agreement's fixed facts the first time its id appears, and a version for each event, with the intent's reason left empty so no text of the recording is kept.</para>
    /// <para>When to use: For each agreement row, in recorded order, before the decisions and losses that refer to it.</para>
    /// <para>Expected outcome: True with the entry and version put into the relations, or false when an id, a turn, the zone, the kind, the status, the intent or a seat is missing or unknown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="payload">The agreement event, or null.</param>
    /// <param name="turn">The turn of the row.</param>
    /// <param name="names">The seat lookup of the recording.</param>
    /// <param name="agreements">The entries read so far, keyed by agreement id.</param>
    /// <param name="relations">The relations history, replaced on success.</param>
    private static bool TryAgreement(RecordedAgreementJson? payload, int turn, RecordingNames names, Dictionary<int, AgreementEntry> agreements, ref RelationsHistory relations)
    {
        if (payload is not { AgreementId: { } id, StartTurn: { } startTurn, EndTurn: { } endTurn, ZoneH3: { } zone })
        {
            return false;
        }

        try
        {
            AgreementKind kind = AgreementNames.TryParseKind(payload.Kind) ?? throw RecordingNames.Damaged();
            AgreementStatus status = AgreementNames.TryParseStatus(payload.Status) ?? throw RecordingNames.Damaged();
            AgreementIntent intent = AgreementNames.TryParseIntent(payload.Intent) ?? throw RecordingNames.Damaged();
            var entry = new AgreementEntry(id, names.Seat(payload.SeatId), names.Seat(payload.CounterpartSeatId), kind, startTurn) { Against = names.SeatOrNone(payload.AgainstSeatId) };
            ImmutableArray<HexCell> cells = [.. zone.Select(RecordingNames.Cell)];
            agreements.TryAdd(id, entry);
            relations = relations.Put(agreements[id]).Put(new AgreementVersion(id, turn, status, endTurn, new AgreementIntention(intent, string.Empty)) { Zone = cells });
            return true;
        }
        catch (RecordingException)
        {
            return false;
        }
    }

    /// <summary>Reads one decision event into a verdict.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the decision of an agreement already read, with its reason left empty.</para>
    /// <para>When to use: For each decision row, after every agreement row is read.</para>
    /// <para>Expected outcome: True with the verdict put into the relations, or false when the agreement is unknown or the decision cannot be parsed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="payload">The decision event, or null.</param>
    /// <param name="turn">The turn of the row.</param>
    /// <param name="agreements">The entries read so far, keyed by agreement id.</param>
    /// <param name="relations">The relations history, replaced on success.</param>
    private static bool TryDecision(RecordedDecisionJson? payload, int turn, Dictionary<int, AgreementEntry> agreements, ref RelationsHistory relations)
    {
        if (payload?.AgreementId is not { } id || !agreements.ContainsKey(id) || AgreementNames.TryParseDecision(payload.Decision) is not { } decision)
        {
            return false;
        }

        relations = relations.Put(new AgreementVerdict(id, turn, decision, string.Empty));
        return true;
    }

    /// <summary>Counts the units each seat lost to another in one losses event.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the attacks that the agreement strip marks as breaches. Only losses of a strategic turn from the attacked causes count, and a loss a side caused itself is ignored.</para>
    /// <para>When to use: For each losses row, before the attacks are matched with agreements.</para>
    /// <para>Expected outcome: True with <paramref name="attacks"/> raised by one for each responsible attacker of each lost unit, true with nothing added for another source, or false for a missing payload or an unknown owner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="payload">The losses event, or null.</param>
    /// <param name="turn">The turn of the row.</param>
    /// <param name="names">The seat lookup of the recording.</param>
    /// <param name="attacks">The units lost, keyed by turn, attacker and victim.</param>
    private static bool TryLosses(RecordedLossesJson? payload, int turn, RecordingNames names, Dictionary<(int Turn, SeatId By, SeatId From), int> attacks)
    {
        if (payload is null)
        {
            return false;
        }

        if (!string.Equals(payload.Source, "strategicTurn", StringComparison.Ordinal) || payload.ByOwner is null)
        {
            return true;
        }

        try
        {
            foreach ((string victim, Dictionary<string, List<RecordedLossUnitJson>> causes) in payload.ByOwner)
            {
                if (names.Owner(victim).Seat is not { } from)
                {
                    continue;
                }

                foreach (string cause in RecordingRows.AttackedCauses)
                {
                    foreach (string attacker in (causes.GetValueOrDefault(cause) ?? []).SelectMany(unit => unit.Attribution?.ResponsibleOwnerIds ?? []).Where(owner => !string.Equals(owner, victim, StringComparison.Ordinal)))
                    {
                        if (names.Owner(attacker).Seat is { } by)
                        {
                            (int, SeatId, SeatId) key = (turn, by, from);
                            attacks[key] = attacks.GetValueOrDefault(key) + 1;
                        }
                    }
                }
            }

            return true;
        }
        catch (RecordingException)
        {
            return false;
        }
    }
}
