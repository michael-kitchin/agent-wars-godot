using System.Text.Json;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Losses;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Beats;

/// <summary>Tests that every exported human beat leaves what the reference left behind.</summary>
/// <remarks>
/// <para>Purpose: Checks, for each beat, the strategic state after it, the casualties of each phase, the fortification and infrastructure reports, the destroyed parents, and the loss note's sorting.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedBeatAfterTests
{
    /// <summary>The number of exported beats that the port resolves, human and AI parties together.</summary>
    /// <remarks>
    /// <para>Purpose: The golden file is fixed, so the count is exact.</para>
    /// <para>When to use: By <see cref="Run"/>.</para>
    /// <para>Expected outcome: Fixed by the golden file.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int ExpectedBeats = 164;

    /// <summary>The number of exported refusals.</summary>
    /// <remarks>
    /// <para>Purpose: Each refused beat must be refused by the port too, and the golden file is fixed, so the count is exact.</para>
    /// <para>When to use: By <see cref="Run"/>.</para>
    /// <para>Expected outcome: 13.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int ExpectedRefusals = 13;

    /// <summary>Every unmatched fact found in the beats, as text.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a case collect all its differences before it fails.</para>
    /// <para>When to use: Not applicable.</para>
    /// <para>Expected outcome: Not applicable.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Beats">The number of beats compared.</param>
    /// <param name="Differences">The differences found.</param>
    private sealed record Findings(int Beats, List<string> Differences);

    /// <summary>Runs every exported human beat and hands each to a check.</summary>
    /// <remarks>
    /// <para>Purpose: Starts each beat from its exported state, orders and standing orders, as the other exported beat cases do.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: The number of beats and the differences the check reported.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="check">The check, given the beat's answer, the map, the opening state, the seat names, the state before, the attempt and the result.</param>
    private static Findings Run(Action<Context, List<string>> check)
    {
        int compared = 0;
        int refusals = 0;
        List<string> played = [];
        List<string> differences = [];
        List<string> changes = [];
        foreach (GoldenCase beat in ExportedBattles.Beats())
        {
            JsonElement answer = beat.Answer;
            bool twoAi = answer.GetProperty("battle").GetProperty("leadPartyId").ValueKind != JsonValueKind.Null;
            bool exportedRefusal = answer.GetProperty("failure").ValueKind != JsonValueKind.Null;
            (GameMap map, MatchState opening) = CombatStates.Start(beat.Args[0], (uint)beat.Number(1));
            JsonElement before = answer.GetProperty("before");
            string[] names = [.. before.GetProperty("seats").EnumerateArray().Select(row => row[0].GetString() ?? string.Empty)];
            MatchState state = CombatStates.With(map, opening, before, names, before.GetProperty("control"), before.GetProperty("turn").GetInt32());
            JsonElement exported = answer.GetProperty("battle");
            Battle battle = ExportedBattleSnapshots.WithOrigins(ExportedBattleSnapshots.Read(exported, opening, names), state, exported, map);
            if (twoAi)
            {
                // A battle between two AI parties carries its quiet streak and the match's beat limit, as the beat test of those battles sets them.
                JsonElement limit = beat.Args[0].GetProperty("beatLimit");
                battle = battle with { QuietBeatStreak = exported.GetProperty("quietBeatStreak").ValueKind == JsonValueKind.Null ? null : exported.GetProperty("quietBeatStreak").GetInt32() };
                state = state with { Settings = state.Settings with { Battles = state.Settings.Battles with { BeatLimit = limit.ValueKind == JsonValueKind.Null ? null : limit.GetInt32() } } };
            }

            state = ExportedBeatTests.WithStanding(state with { Seed = (uint)beat.Number(1), Battle = battle }, before, opening, names);
            JsonElement orders = answer.GetProperty("orders");
            List<(SeatId Seat, BeatOrders Orders)> plans = [(battle.Parties.Lead.Seat ?? throw new InvalidDataException("No lead seat"), twoAi ? ExportedBeatOrders.AsElectronUsed(battle.Id.ToString(), answer, "lead", changes) : ExportedBeatOrders.Read(orders.GetProperty("human")))];
            if (battle.Parties.Opposing.Seat is { } seat)
            {
                plans.Add((seat, ExportedBeatOrders.AsElectronUsed(battle.Id.ToString(), answer, "opposing", changes)));
            }

            BeatAttempt attempt = BattleBeat.Resolve(map, state, plans, new SeededRandomSources());
            if (exportedRefusal)
            {
                refusals++;
                string key = $"{battle.Id} beat {battle.Beat}";
                if (ExportedBeatTests.BoardingsDroppedAfterTheFire.Contains(key))
                {
                    // The reference refused after its fire because a boarding no longer held, and the port drops the boarding and plays the beat.
                    played.Add(key);
                    if (attempt.Failure is not null)
                    {
                        differences.Add($"{key}: the port should play the beat, but refused '{attempt.Failure}'");
                    }
                }
                else if (attempt.Failure is null)
                {
                    differences.Add($"{key}: the reference refused the beat, but the port resolved it");
                }

                continue;
            }

            if (attempt.Result is not { } result)
            {
                differences.Add($"{battle.Id}: the port refused '{attempt.Failure}', but the reference resolved the beat");
                continue;
            }

            compared++;
            check(new Context(answer, map, opening, names, state, battle, attempt, result), differences);
        }

        Assert.Equal(ExpectedRefusals, refusals);
        Assert.Equal(ExportedBeatTests.BoardingsDroppedAfterTheFire.Order(StringComparer.Ordinal), played.Order(StringComparer.Ordinal));
        Assert.Equal(ExpectedBeats, compared);
        Assert.Equal(ExportedBeatOrders.LostByElectron, changes.Order(StringComparer.Ordinal));
        return new Findings(compared, differences);
    }

    /// <summary>Everything a check reads about one beat.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the check's arguments under the limit.</para>
    /// <para>When to use: By the checks of this class.</para>
    /// <para>Expected outcome: Not applicable.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Answer">The reference's answer.</param>
    /// <param name="Map">The map.</param>
    /// <param name="Opening">The opening state of the match.</param>
    /// <param name="Names">The seat names of the export.</param>
    /// <param name="State">The state before the beat.</param>
    /// <param name="Battle">The battle before the beat.</param>
    /// <param name="Attempt">The attempt.</param>
    /// <param name="Result">The beat's result.</param>
    private sealed record Context(JsonElement Answer, GameMap Map, MatchState Opening, string[] Names, MatchState State, Battle Battle, BeatAttempt Attempt, BeatResult Result);

    /// <summary>Gives the name the export uses for an owner.</summary>
    /// <remarks>
    /// <para>Purpose: Loss rows name their owner as <c>human</c> or <c>opponent</c>.</para>
    /// <para>When to use: By the checks of this class.</para>
    /// <para>Expected outcome: The name, or <c>neutral</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The beat.</param>
    /// <param name="owner">The owner.</param>
    private static string NameOf(Context context, Owner owner) =>
        owner == Owner.Neutral ? "neutral" : context.Names.First(name => CombatStates.OwnerOf(context.Opening, context.Names, name) == owner);

    /// <summary>Compares two lists and notes a difference.</summary>
    /// <remarks>
    /// <para>Purpose: Reports what one fact of a beat is in each version.</para>
    /// <para>When to use: By the checks of this class.</para>
    /// <para>Expected outcome: A line in the differences when the lists differ.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="differences">Where a difference is noted.</param>
    /// <param name="context">The beat.</param>
    /// <param name="label">What is compared.</param>
    /// <param name="wanted">The reference's rows.</param>
    /// <param name="got">The port's rows.</param>
    private static void Same(List<string> differences, Context context, string label, IEnumerable<string> wanted, IEnumerable<string> got) =>
        Same(differences, context.Battle.Id.ToString(), label, wanted, got);

    /// <summary>Reports what one fact of a beat is in each version, for a battle that is named by its ID.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the comparison itself, so that a test can prove that it fails.</para>
    /// <para>When to use: By the overload above and by <see cref="AChangedFactIsReportedInEitherDirection"/>.</para>
    /// <para>Expected outcome: A line in the differences when the lists differ in order or in a row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="differences">Where a difference is noted.</param>
    /// <param name="battleId">The battle's ID.</param>
    /// <param name="label">What is compared.</param>
    /// <param name="wanted">The reference's rows.</param>
    /// <param name="got">The port's rows.</param>
    private static void Same(List<string> differences, string battleId, string label, IEnumerable<string> wanted, IEnumerable<string> got)
    {
        string[] want = [.. wanted];
        string[] have = [.. got];
        if (!want.SequenceEqual(have))
        {
            differences.Add($"{battleId} {label}: want-only {string.Join(",", want.Except(have).Take(3))} got-only {string.Join(",", have.Except(want).Take(3))}; wanted {string.Join(",", want.Take(6))}; got {string.Join(",", have.Take(6))}");
        }
    }

    /// <summary>Gives the loss rows of a beat as text.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>lossRows</c>: the sub-unit, its owner's name and its cell.</para>
    /// <para>When to use: By the checks of this class.</para>
    /// <para>Expected outcome: One text for each row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The beat.</param>
    /// <param name="units">The sub-units.</param>
    private static IEnumerable<string> Rows(Context context, IEnumerable<SubUnit> units) => units.Select(unit => $"{unit.Id}|{NameOf(context, unit.Owner)}|{unit.Cell}");

    /// <summary>Reads the reference's loss rows as text.</summary>
    /// <remarks>
    /// <para>Purpose: The same text as <see cref="Rows"/>.</para>
    /// <para>When to use: By the checks of this class.</para>
    /// <para>Expected outcome: One text for each row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The beat.</param>
    /// <param name="name">The field.</param>
    private static IEnumerable<string> Wanted(Context context, string name) =>
        context.Answer.GetProperty(name).EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetString()}|{row[2].GetString()}");

    /// <summary>The casualties of each phase, the reports and the destroyed parents equal the reference's.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the playback's losses, drops, fortification and infrastructure rows against the export.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: No difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCasualtiesAndReportsOfEveryHumanBeatEqualTheReferences()
    {
        Findings found = Run((context, differences) =>
        {
            BeatPlayback playback = BeatPlayback.Build(BattleContext.Of(context.Map, context.State, context.Battle), context.Attempt);
            Same(differences, context, "strike losses", Wanted(context, "strikeLosses"), Rows(context, playback.AirRemoved));
            Same(differences, context, "ranged losses", Wanted(context, "rangedLosses"), Rows(context, playback.RangedRemoved));
            Same(differences, context, "melee losses", Wanted(context, "meleeLosses"), Rows(context, playback.MeleeRemoved));
            Same(
                differences,
                context,
                "fortification reports",
                context.Answer.GetProperty("fortificationLosses").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetString()}|{row[2].GetInt32()}|{row[3].GetInt32()}"),
                playback.Fortifications.Select(report => $"{report.Cell}|{NameOf(context, report.Owner ?? Owner.Neutral)}|{report.Lost}|{report.Remaining}"));
            Same(
                differences,
                context,
                "infrastructure",
                context.Answer.GetProperty("destroyedInfrastructure").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetString()}|{row[2].GetInt32()}|{row[3].GetInt32()}"),
                playback.Infrastructure.Select(row => $"{row.Hex}|{row.Type.ToString().ToLowerInvariant()}|{row.ChangedRubbleCount}|{row.DestroyedAirUnits}"));
            HashSet<UnitId> after = [.. context.Result.State.Units.Select(unit => unit.Id)];
            Same(
                differences,
                context,
                "destroyed parents",
                context.Answer.GetProperty("destroyedParents").EnumerateArray().Select(row => row.GetString() ?? string.Empty).Order(StringComparer.Ordinal),
                context.State.Units.Where(unit => !after.Contains(unit.Id)).Select(unit => unit.Id.ToString()).Order(StringComparer.Ordinal));
        });
        Assert.True(found.Differences.Count == 0, $"{found.Differences.Count} of {found.Beats} beats differ. First: {string.Join(" | ", found.Differences.Take(5))}");
    }

    /// <summary>The strategic state after every human beat equals the reference's.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the units, the control, the rubble, the fortified cells and the infrastructure counts the beat leaves, which also shows that the counts follow the destroyed cells with no separate step.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: No difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheStrategicStateAfterEveryHumanBeatEqualsTheReferences()
    {
        Findings found = Run((context, differences) =>
        {
            JsonElement rows = context.Answer.GetProperty("after").GetProperty("state");
            MatchState wanted = CombatStates.With(context.Map, context.Opening, rows, context.Names, rows.GetProperty("control"), rows.GetProperty("turn").GetInt32());
            MatchState got = context.Result.State;
            Same(differences, context, "units", wanted.Units.Select(UnitText).Order(StringComparer.Ordinal), got.Units.Select(UnitText).Order(StringComparer.Ordinal));
            Same(differences, context, "rubble", wanted.Rubble.Select(row => $"{row.Key}|{row.Value}"), got.Rubble.Select(row => $"{row.Key}|{row.Value}"));
            Same(differences, context, "fortified", wanted.FortifiedCells.SelectMany(row => row.Value).Select(cell => cell.ToString()), got.FortifiedCells.SelectMany(row => row.Value).Select(cell => cell.ToString()));
            Same(differences, context, "control", wanted.Control.Select(row => $"{row.Key}|{row.Value}"), got.Control.Select(row => $"{row.Key}|{row.Value}"));
            foreach (var row in wanted.Infrastructure.Where(row => !got.Infrastructure.TryGetValue(row.Key, out HexInfrastructure value) || value != row.Value))
            {
                differences.Add($"{context.Battle.Id} infrastructure of {row.Key} differs");
            }

            foreach (var row in got.Infrastructure.Where(row => !wanted.Infrastructure.TryGetValue(row.Key, out HexInfrastructure value) || value != row.Value))
            {
                differences.Add($"{context.Battle.Id} infrastructure of {row.Key} is only in the port");
            }
        });
        Assert.True(found.Differences.Count == 0, $"{found.Differences.Count} of {found.Beats} beats differ. First: {string.Join(" | ", found.Differences.Take(5))}");
    }

    /// <summary>Gives a unit as text for comparison.</summary>
    /// <remarks>
    /// <para>Purpose: A unit's identity, owner, cell, display order and carrier.</para>
    /// <para>When to use: By the state case.</para>
    /// <para>Expected outcome: One text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    private static string UnitText(MatchUnit unit) => $"{unit.Id}|{unit.Owner}|{unit.Cell}|{unit.DisplayOrder}|{unit.Carrier}";

    /// <summary>The loss note of every beat holds each casualty once, under its owner.</summary>
    /// <remarks>
    /// <para>Purpose: Every sub-unit that a phase removed must appear in exactly one group of its owner's row, in the beat that lost it.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: No difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheLossNoteOfEveryHumanBeatHoldsEachCasualtyOnceUnderItsOwner()
    {
        Findings found = Run((context, differences) =>
        {
            BeatPlayback playback = BeatPlayback.Build(BattleContext.Of(context.Map, context.State, context.Battle), context.Attempt);
            BeatLossNote note = BeatLossNote.Capture(context.Result, playback);
            Dictionary<SubUnitId, SubUnit> lost = [];
            foreach (SubUnit unit in playback.RangedRemoved.Concat(playback.MeleeRemoved))
            {
                lost[unit.Id] = unit;
            }

            string[] want = [.. lost.Values.Select(unit => $"{unit.Id}|{unit.Owner}").Order(StringComparer.Ordinal)];
            string[] have = [.. note.Losses.ByOwner.SelectMany(row => row.Summary.UnitIds().Select(id => $"{TacticalLossIds.Decode(id)}|{row.Owner}")).Order(StringComparer.Ordinal)];
            Same(differences, context, "loss note", want, have);
            if (note.Beat != context.Battle.Beat)
            {
                differences.Add($"{context.Battle.Id} note beat {note.Beat} differs from {context.Battle.Beat}");
            }
        });
        Assert.True(found.Differences.Count == 0, $"{found.Differences.Count} of {found.Beats} beats differ. First: {string.Join(" | ", found.Differences.Take(5))}");
    }

    /// <summary>A row that differs, that is missing, or that only the port has, is reported.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the comparison can fail: a changed row, a row only the reference has, a row only the port has and a changed order each give a line.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: One line for each changed list, none for equal lists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AChangedFactIsReportedInEitherDirection()
    {
        List<string> found = [];
        Same(found, "tb-1", "ranged losses", ["a|1", "b|2"], ["a|1", "b|2"]);
        Assert.Empty(found);
        Same(found, "tb-1", "ranged losses", ["a|1"], ["a|2"]);
        Same(found, "tb-1", "ranged losses", ["a|1", "c|3"], ["a|1"]);
        Same(found, "tb-1", "ranged losses", ["a|1"], ["a|1", "d|4"]);
        Same(found, "tb-1", "ranged losses", ["a|1", "b|2"], ["b|2", "a|1"]);
        Assert.Equal(4, found.Count);
        Assert.Contains("got-only d|4", found[2], StringComparison.Ordinal);
    }
}
