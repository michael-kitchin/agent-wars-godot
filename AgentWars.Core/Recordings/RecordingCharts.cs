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

    private static bool TryStatistics(RecordedStatisticsJson payload, int turn, RecordingNames names, ref StatisticsHistory statistics, ref RelationsHistory relations, ImmutableHashSet<int>.Builder withoutPostures)
    {
        if (payload.Sides is null || payload.Relationships is null)
        {
            return false;
        }

        try
        {
            StatisticsHistory nextStatistics = statistics;
            RelationsHistory nextRelations = relations;
            foreach (RecordedSideJson side in payload.Sides)
            {
                nextStatistics = nextStatistics.Put(SideOf(side, turn, names));
            }

            foreach (RecordedTakenJson taken in payload.HexesTaken ?? [])
            {
                nextStatistics = nextStatistics.Put(new HexesTaken(turn, names.Seat(taken.BySeatId), names.Seat(taken.FromSeatId), taken.Hexes ?? throw RecordingNames.Damaged()));
            }

            foreach (RecordedRelationshipJson stance in payload.Relationships)
            {
                nextRelations = nextRelations.Put(new StanceEntry(names.Seat(stance.SeatId), names.Seat(stance.TowardSeatId), turn - 1, RecordingNames.Parse(text => StanceNames.TryParse(text) ?? throw RecordingNames.Damaged(), stance.Stance), stance.ReportedTurn ?? throw RecordingNames.Damaged()) { Trust = stance.Trust, Threat = stance.Threat });
            }

            if (PosturesOf(payload.Postures, turn, names) is { } postures)
            {
                nextRelations = postures.Aggregate(nextRelations, (history, posture) => history.Put(posture));
            }
            else
            {
                withoutPostures.Add(turn);
            }

            statistics = nextStatistics;
            relations = nextRelations;
            return true;
        }
        catch (RecordingException)
        {
            return false;
        }
    }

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

    private static bool TryDecision(RecordedDecisionJson? payload, int turn, Dictionary<int, AgreementEntry> agreements, ref RelationsHistory relations)
    {
        if (payload?.AgreementId is not { } id || !agreements.ContainsKey(id) || AgreementNames.TryParseDecision(payload.Decision) is not { } decision)
        {
            return false;
        }

        relations = relations.Put(new AgreementVerdict(id, turn, decision, string.Empty));
        return true;
    }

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
                SeatId from = names.Seat(victim);
                foreach (string cause in RecordingRows.AttackedCauses)
                {
                    foreach (string attacker in (causes.GetValueOrDefault(cause) ?? []).SelectMany(unit => unit.Attribution?.ResponsibleOwnerIds ?? []).Where(owner => !string.Equals(owner, victim, StringComparison.Ordinal)))
                    {
                        (int, SeatId, SeatId) key = (turn, names.Seat(attacker), from);
                        attacks[key] = attacks.GetValueOrDefault(key) + 1;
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
