using System.Text.Json;
using AgentWars.Core.Battles;
using AgentWars.Core.Orders;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Losses;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Battles.Beats;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles;

/// <summary>Tests that leaving a battle ends as the reference ends it.</summary>
/// <remarks>
/// <para>Purpose: Runs every exported exit (a plain end, a human bailout and a two-party exit, each with a battle that is whole, cut, below half, over half, wiped out or already played) and compares the parents destroyed, the strategic state, the transport links, the commanders' subscriptions and the loss notes.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedExitTests
{
    /// <summary>Everything one exported exit holds, with the port's own result.</summary>
    /// <remarks>
    /// <para>Purpose: Lets each check read the same pieces.</para>
    /// <para>When to use: By the checks of this class.</para>
    /// <para>Expected outcome: An immutable value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Answer">The exported result.</param>
    /// <param name="Opening">The opening state of the match.</param>
    /// <param name="Map">The map.</param>
    /// <param name="Names">The recorded names of the seats.</param>
    /// <param name="Start">The state that the exit starts from.</param>
    /// <param name="Ended">The port's result.</param>
    /// <param name="Label">The battle id, for a message.</param>
    private sealed record Exit(JsonElement Answer, MatchState Opening, GameMap Map, string[] Names, MatchState Start, BattleEnd Ended, string Label);

    /// <summary>Plays every exported exit and runs a check on each.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the state from the exported rows, closes the battle in the exported mode and hands the pieces to the check.</para>
    /// <para>When to use: By each test of this class.</para>
    /// <para>Expected outcome: The differences that the check found and the number of exits compared.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="check">Adds the differences of one exit.</param>
    private static (int Compared, List<string> Differences) Run(Action<Exit, List<string>> check)
    {
        int compared = 0;
        List<string> differences = [];
        foreach (GoldenCase exit in ExportedBattles.Exits())
        {
            JsonElement answer = exit.Answer;
            (GameMap map, MatchState opening) = CombatStates.Start(exit.Args[0], (uint)exit.Number(1));
            JsonElement before = answer.GetProperty("before");
            string[] names = [.. before.GetProperty("seats").EnumerateArray().Select(row => row[0].GetString() ?? string.Empty)];
            MatchState state = CombatStates.With(map, opening, before, names, before.GetProperty("control"), before.GetProperty("turn").GetInt32());
            Battle battle = ExportedBattleSnapshots.WithOrigins(ExportedBattleSnapshots.Read(answer.GetProperty("battle"), opening, names), state, answer.GetProperty("battle"), map);
            state = ExportedBeatTests.WithStanding(state with { Seed = (uint)exit.Number(1), Battle = battle }, before, opening, names);
            state = state with
            {
                TransportBaseline = [.. answer.GetProperty("baseline").EnumerateArray().Select(row => new TransportLink(UnitIdOf(row, "landUnitId"), UnitIdOf(row, "navalUnitId")))],
                CallbackStash = new CallbackStash([.. StashRows(answer.GetProperty("stash")).Select(row => new SeatCallbacks(SeatOf(opening, names, row.GetProperty("seatId").GetString()), [.. row.GetProperty("subscriptions").EnumerateArray().Select(Subscription)]))]),
            };
            state = WithCallbacks(state, opening, names, before);
            BattleEndMode mode = exit.Args[3].GetString() switch
            {
                "human" => BattleEndMode.Human,
                "twoParty" => BattleEndMode.TwoParty,
                _ => BattleEndMode.Plain,
            };
            BattleEnd ended = BattleSession.End(map, state, mode);
            compared++;
            check(new Exit(answer, opening, map, names, state, ended, battle.Id.ToString()), differences);
        }

        Assert.Equal(24, compared);
        return (compared, differences);
    }

    /// <summary>Compares two lists of rows and notes a difference in either direction.</summary>
    /// <remarks>
    /// <para>Purpose: Reports what one part of the state is in each version, with the rows that only one of them has.</para>
    /// <para>When to use: By the state check.</para>
    /// <para>Expected outcome: A line in the differences when the lists differ.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="found">Where a difference is noted.</param>
    /// <param name="exit">The exit, for its label.</param>
    /// <param name="part">What is compared.</param>
    /// <param name="wanted">The reference's rows.</param>
    /// <param name="got">The port's rows.</param>
    private static void Same(List<string> found, Exit exit, string part, IEnumerable<string> wanted, IEnumerable<string> got)
    {
        string[] want = [.. wanted.Order(StringComparer.Ordinal)];
        string[] have = [.. got.Order(StringComparer.Ordinal)];
        if (!want.SequenceEqual(have))
        {
            found.Add($"{exit.Label}: {part} differ, only in the reference [{string.Join("; ", want.Except(have).Take(3))}], only in the port [{string.Join("; ", have.Except(want).Take(3))}]");
        }
    }

    /// <summary>Lists the seats that the exported stash holds.</summary>
    /// <remarks>
    /// <para>Purpose: The stash names the opposing seat, and for a battle of two parties the lead seat as well.</para>
    /// <para>When to use: By <see cref="Run"/>.</para>
    /// <para>Expected outcome: The opposing seat's row, then the lead seat's row when there is one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stash">The exported stash.</param>
    private static IEnumerable<JsonElement> StashRows(JsonElement stash) =>
        stash.TryGetProperty("leadSeat", out JsonElement lead) && lead.ValueKind == JsonValueKind.Object ? [stash, lead] : [stash];

    /// <summary>Reads a unit id from a named field of a row.</summary>
    /// <remarks>
    /// <para>Purpose: The exported baseline names its units by field.</para>
    /// <para>When to use: By <see cref="Run"/>.</para>
    /// <para>Expected outcome: The id.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for an id that does not parse.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="name">The field.</param>
    private static UnitId UnitIdOf(JsonElement row, string name) => CombatStates.Id(row.GetProperty(name));

    /// <summary>Finds the seat of a recorded name.</summary>
    /// <remarks>
    /// <para>Purpose: The export names seats <c>human</c>, <c>opponent</c> and so on.</para>
    /// <para>When to use: By the checks of this class.</para>
    /// <para>Expected outcome: The seat.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a name that is not a seat.</para>
    /// </remarks>
    /// <param name="opening">The opening state.</param>
    /// <param name="names">The recorded names.</param>
    /// <param name="name">The name.</param>
    private static SeatId SeatOf(MatchState opening, string[] names, string? name) =>
        CombatStates.OwnerOf(opening, names, name).Seat ?? throw new InvalidDataException("No seat " + name);

    /// <summary>Reads one exported subscription.</summary>
    /// <remarks>
    /// <para>Purpose: A subscription holds an event, its parameters as JSON and the turn it began.</para>
    /// <para>When to use: By <see cref="Run"/>.</para>
    /// <para>Expected outcome: The subscription.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The object with the three fields.</param>
    private static CallbackSubscription Subscription(JsonElement row) =>
        new(row.GetProperty("event").GetString() ?? string.Empty, row.GetProperty("params").GetRawText(), row.GetProperty("subscribedTurn").GetInt32());

    /// <summary>Reads one subscription written as a three-item row.</summary>
    /// <remarks>
    /// <para>Purpose: The exported state lists each seat's subscriptions as rows.</para>
    /// <para>When to use: By <see cref="WithCallbacks"/> and the callback check.</para>
    /// <para>Expected outcome: The subscription.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    private static CallbackSubscription Listed(JsonElement row) => new(row[0].GetString() ?? string.Empty, row[1].GetRawText(), row[2].GetInt32());

    /// <summary>Gives each seat the subscriptions that the export lists.</summary>
    /// <remarks>
    /// <para>Purpose: The state starts with the subscriptions of the moment before the exit.</para>
    /// <para>When to use: By <see cref="Run"/>.</para>
    /// <para>Expected outcome: The state with those subscriptions.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="opening">The opening state.</param>
    /// <param name="names">The recorded names.</param>
    /// <param name="rows">The exported state, with its callbacks.</param>
    private static MatchState WithCallbacks(MatchState state, MatchState opening, string[] names, JsonElement rows)
    {
        foreach (JsonElement row in rows.GetProperty("callbacks").EnumerateArray())
        {
            CallbackSubscription[] listed = [.. row[1].EnumerateArray().Select(Listed)];
            state = state.WithSeat(SeatOf(opening, names, row[0].GetString()), seat => seat with { Memory = seat.Memory with { Callbacks = [.. listed] } });
        }

        return state;
    }

    /// <summary>Writes a unit as the text that the checks compare.</summary>
    /// <remarks>
    /// <para>Purpose: One line holds the id, owner, hex, display order and transport link.</para>
    /// <para>When to use: By the state check.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    private static string UnitText(MatchUnit unit) => $"{unit.Id}|{unit.Owner}|{unit.Cell}|{unit.DisplayOrder}|{unit.Carrier}";

    /// <summary>Reads the parents the reference destroyed in the exit itself.</summary>
    /// <remarks>
    /// <para>Purpose: A battle that was played first has parents that its beats destroyed, and they are not in the exported state. Those are checked by the beat tests, so only the parents that were still in the roster are compared here.</para>
    /// <para>When to use: By the checks of this class.</para>
    /// <para>Expected outcome: The exported rows of the parents that the exit removed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="exit">The exit.</param>
    private static JsonElement[] ExitDestroyed(Exit exit)
    {
        HashSet<string> present = [.. exit.Answer.GetProperty("before").GetProperty("units").EnumerateArray().Select(row => row[0].GetString() ?? string.Empty)];
        return [.. exit.Answer.GetProperty("destroyed").EnumerateArray().Where(row => present.Contains(row[0].GetString() ?? string.Empty))];
    }

    /// <summary>Names an owner as the export does.</summary>
    /// <remarks>
    /// <para>Purpose: The export writes owners by the recorded names.</para>
    /// <para>When to use: By the checks of this class.</para>
    /// <para>Expected outcome: The name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="exit">The exit.</param>
    /// <param name="owner">The owner.</param>
    private static string NameOf(Exit exit, Owner owner) =>
        owner == Owner.Neutral ? "neutral" : exit.Names.First(name => CombatStates.OwnerOf(exit.Opening, exit.Names, name) == owner);

    /// <summary>The parents an exit destroys equal the reference's.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the id, owner, type, name, hex, birth hex, formed turn and tech tier of each parent the exit removed, in order.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: No difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheParentsEveryExitDestroysEqualTheReferences()
    {
        (int compared, List<string> differences) = Run((exit, found) =>
        {
            JsonElement[] wanted = ExitDestroyed(exit);
            HashSet<string> wantedIds = [.. wanted.Select(row => row[0].GetString() ?? string.Empty)];
            DestroyedBattleParent[] got = [.. exit.Ended.Destroyed.Where(parent => wantedIds.Contains(parent.Id.ToString()) || exit.Start.Units.Any(unit => unit.Id == parent.Id))];
            string[] want = [.. wanted.Select(row => $"{row[0].GetString()}|{row[1].GetString()}|{row[2].GetString()}|{row[3].GetString()}|{row[4].GetString()}|{row[5].GetProperty("birthH3Index").GetString()}|{row[6].GetInt32()}|{(row.GetArrayLength() > 8 ? row[8].GetString() : "-")}")];
            string[] have = [.. got.Select(parent => $"{parent.Id}|{NameOf(exit, parent.Owner)}|{parent.Unit.Type.ToString().ToLowerInvariant()}|{parent.DisplayName}|{parent.Hex}|{parent.Unit.Origin.StrategicCell}|{parent.Unit.FormedTurn}|{TechText(exit, parent, wanted)}")];
            if (!want.SequenceEqual(have))
            {
                found.Add($"{exit.Label}: want {string.Join(";", want)} got {string.Join(";", have)}");
            }
        });
        Assert.True(differences.Count == 0, $"{differences.Count} of {compared} exits differ. First: {string.Join(" | ", differences.Take(3))}");
    }

    /// <summary>Gives the tech tier of a destroyed parent where the export names one.</summary>
    /// <remarks>
    /// <para>Purpose: The export carries a tier only when the tech bonus is on.</para>
    /// <para>When to use: By the destroyed-parents check.</para>
    /// <para>Expected outcome: <c>advanced</c> or <c>basic</c>, or a dash for a parent the export gives no tier.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="exit">The exit.</param>
    /// <param name="parent">The parent.</param>
    /// <param name="wanted">The exported rows.</param>
    private static string TechText(Exit exit, DestroyedBattleParent parent, JsonElement[] wanted) =>
        wanted.First(row => row[0].GetString() == parent.Id.ToString()).GetArrayLength() > 8 ? (TechRules.IsAdvanced(exit.Map, parent.Unit.Origin.StrategicCell) ? "advanced" : "basic") : "-";

    /// <summary>The state after every exit equals the reference's.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the units with their transport links, the subscriptions of each seat, and that no battle, baseline or stash remains.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: No difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheStateAfterEveryExitEqualsTheReferences()
    {
        (int compared, List<string> differences) = Run((exit, found) =>
        {
            JsonElement rows = exit.Answer.GetProperty("after");
            MatchState wanted = CombatStates.With(exit.Map, exit.Opening, rows, exit.Names, rows.GetProperty("control"), rows.GetProperty("turn").GetInt32());
            MatchState got = exit.Ended.State;
            if (!wanted.Units.Select(UnitText).Order(StringComparer.Ordinal).SequenceEqual(got.Units.Select(UnitText).Order(StringComparer.Ordinal)))
            {
                found.Add($"{exit.Label}: units differ");
            }

            if (got.Battle is not null || got.TransportBaseline is not null || got.CallbackStash is not null)
            {
                found.Add($"{exit.Label}: the battle, baseline or stash remains");
            }

            // Rubble, control, fortified cells, infrastructure damage, cargo and standing orders are compared in both directions, so a row that only the port has is found as well.
            Same(found, exit, "rubble", wanted.Rubble.Select(row => $"{row.Key}|{row.Value}"), got.Rubble.Select(row => $"{row.Key}|{row.Value}"));
            Same(found, exit, "control", wanted.Control.Select(row => $"{row.Key}|{row.Value}"), got.Control.Select(row => $"{row.Key}|{row.Value}"));
            Same(found, exit, "fortified", wanted.FortifiedCells.SelectMany(row => row.Value).Select(cell => cell.ToString()), got.FortifiedCells.SelectMany(row => row.Value).Select(cell => cell.ToString()));
            Same(found, exit, "infrastructure", wanted.Infrastructure.Select(row => $"{row.Key}|{row.Value}"), got.Infrastructure.Select(row => $"{row.Key}|{row.Value}"));
            Same(found, exit, "standing orders", rows.GetProperty("standing").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetString()}"), got.StandingOrders.Select(row => $"{row.Key}|{StandingOrderMessages.Name(row.Value.Type)}"));

            foreach (JsonElement row in rows.GetProperty("callbacks").EnumerateArray())
            {
                string[] want = [.. row[1].EnumerateArray().Select(Listed).Select(item => $"{item.EventType}|{item.Parameters}|{item.SubscribedTurn}")];
                string[] have = [.. got.Seats.First(seat => seat.Id == SeatOf(exit.Opening, exit.Names, row[0].GetString())).Memory.Callbacks.Select(item => $"{item.EventType}|{item.Parameters}|{item.SubscribedTurn}")];
                if (!want.SequenceEqual(have))
                {
                    found.Add($"{exit.Label}: subscriptions of {row[0]} differ");
                }
            }
        });
        Assert.True(differences.Count == 0, $"{differences.Count} of {compared} exits differ. First: {string.Join(" | ", differences.Take(3))}");
    }

    /// <summary>The battle loss notes of every exit equal the reference's strategic rows.</summary>
    /// <remarks>
    /// <para>Purpose: Compares, for each active AI seat, the units that the exit's own deletes put in its own and its other column, with their attribution. Rows of the tactical scope are not kept yet.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: No difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheBattleLossNotesOfEveryExitEqualTheReferencesStrategicRows()
    {
        (int compared, List<string> differences) = Run((exit, found) =>
        {
            HashSet<string> exitIds = [.. ExitDestroyed(exit).Select(row => row[0].GetString() ?? string.Empty)];
            foreach (JsonElement note in exit.Answer.GetProperty("notes").EnumerateArray().Where(row => row[1].GetString() == "strategic"))
            {
                SeatId seat = SeatOf(exit.Opening, exit.Names, note[0].GetString());
                BattleLossEntry? entry = exit.Ended.State.Seats.First(candidate => candidate.Id == seat).Memory.BattleLosses.FirstOrDefault(row => row.Battle.ToString() == note[2].GetString());
                string[] want = [.. LostOf(note[4]).Concat(LostOf(note[5])).Where(text => exitIds.Contains(text.Split('|')[0]))];
                if (entry is null)
                {
                    if (want.Length > 0)
                    {
                        found.Add($"{exit.Label}: {note[0]} has no battle note");
                    }

                    continue;
                }

                string[] have = [.. LostOf(entry.OwnLossJson, exit).Concat(LostOf(entry.OtherLossJson, exit)).Where(text => exitIds.Contains(text.Split('|')[0]))];
                if (!want.SequenceEqual(have))
                {
                    found.Add($"{exit.Label}: {note[0]} note differs: want {string.Join(";", want)} got {string.Join(";", have)}");
                }
            }

            // The other direction: a note that only the port holds, for a unit that the exit destroyed.
            HashSet<string> exportedNotes = [.. exit.Answer.GetProperty("notes").EnumerateArray().Where(row => row[1].GetString() == "strategic").Select(row => $"{SeatOf(exit.Opening, exit.Names, row[0].GetString())}|{row[2].GetString()}")];
            foreach (MatchSeat seatState in exit.Ended.State.Seats)
            {
                foreach (BattleLossEntry entry in seatState.Memory.BattleLosses.Where(row => row.Battle.ToString() == exit.Label))
                {
                    string[] lost = [.. LostOf(entry.OwnLossJson, exit).Concat(LostOf(entry.OtherLossJson, exit)).Where(text => exitIds.Contains(text.Split('|')[0]))];
                    if (lost.Length > 0 && !exportedNotes.Contains($"{seatState.Id}|{entry.Battle}"))
                    {
                        found.Add($"{exit.Label}: {seatState.Id} has a battle note that the reference lacks: {string.Join(";", lost)}");
                    }
                }
            }
        });
        Assert.True(differences.Count == 0, $"{differences.Count} of {compared} exits differ. First: {string.Join(" | ", differences.Take(3))}");
    }

    /// <summary>Lists the units of an exported loss column as text.</summary>
    /// <remarks>
    /// <para>Purpose: The exported column holds buckets of units, each with an attribution. The checks compare the units of the other bucket.</para>
    /// <para>When to use: By the loss note check.</para>
    /// <para>Expected outcome: One text for each unit: id, owner, hex and responsible owners.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="column">The exported column.</param>
    private static IEnumerable<string> LostOf(JsonElement column) =>
        column.GetProperty("other").EnumerateArray().Select(unit => $"{unit.GetProperty("unitId").GetString()}|{unit.GetProperty("attribution").GetProperty("ownerId").GetString()}|{unit.GetProperty("attribution").GetProperty("lossH3Index").GetString()}|{string.Join(",", unit.GetProperty("attribution").GetProperty("responsibleOwnerIds").EnumerateArray().Select(id => id.GetString()))}");

    /// <summary>Lists the units of a stored loss column as text.</summary>
    /// <remarks>
    /// <para>Purpose: The same text as for the exported column, read from the port's note.</para>
    /// <para>When to use: By the loss note check.</para>
    /// <para>Expected outcome: One text for each unit of the other bucket.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="json">The stored column.</param>
    /// <param name="exit">The exit, for the owner names.</param>
    private static IEnumerable<string> LostOf(string? json, Exit exit) =>
        LossSummaryJson.Read(json).Other.Select(unit => $"{unit.Unit}|{NameOf(exit, unit.Attribution?.Owner ?? Owner.Neutral)}|{unit.Attribution?.LossHex}|{string.Join(",", (unit.Attribution?.Responsible ?? []).Select(owner => NameOf(exit, owner)))}");

    /// <summary>A row that differs, or that only one side has, is reported.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the comparison can fail: a changed row, a row only the reference has and a row only the port has each give a line.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: One line for each changed list, none for equal lists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AChangedRowIsReportedInEitherDirection()
    {
        var exit = new Exit(default, null!, null!, [], null!, null!, "battle");
        List<string> found = [];
        Same(found, exit, "rubble", ["a|1", "b|2"], ["b|2", "a|1"]);
        Assert.Empty(found);
        Same(found, exit, "rubble", ["a|1"], ["a|2"]);
        Same(found, exit, "rubble", ["a|1", "c|3"], ["a|1"]);
        Same(found, exit, "rubble", ["a|1"], ["a|1", "d|4"]);
        Assert.Equal(3, found.Count);
        Assert.Contains("only in the port [d|4]", found[2], StringComparison.Ordinal);
    }
}
