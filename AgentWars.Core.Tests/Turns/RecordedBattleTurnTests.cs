using System.Text.Json;
using AgentWars.Core.Battles;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Battles;
using AgentWars.Core.Tests.Battles.Beats;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Turns;

/// <summary>Joins the recorded battles with the recorded turns they were fought in.</summary>
/// <remarks>
/// <para>Purpose: A battle is fought in a turn's planning, and the turn then leaves its hex out of melee. This proves on real data that the hexes the units left in the turn before are remembered as the battle's start recorded them, and that the state the battle leaves is the state the recording resolves its turn from.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every recorded battle that has a turn and an end agrees with both comparisons.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RecordedBattleTurnTests
{
    /// <summary>One recorded battle with the turn that left its hex to it and the turn it was fought in.</summary>
    /// <remarks>
    /// <para>Purpose: A battle is fought in the planning of the turn after the one whose melee skipped its hex. The pair holds the case and recorded turn of both.</para>
    /// <para>When to use: Made by <see cref="Pairs"/> only.</para>
    /// <para>Expected outcome: A plain value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Battle">The recorded battle.</param>
    /// <param name="Before">The case and recorded turn whose melee left the hex to the battle.</param>
    /// <param name="Next">The case and recorded turn the battle was fought in, or null when the recording ends before it.</param>
    private sealed record Pair(RecordedBattle Battle, (ReplayCase Replay, RecordedTurn Turn) Before, (ReplayCase Replay, RecordedTurn Turn)? Next);

    /// <summary>Finds the turn of each recorded battle.</summary>
    /// <remarks>
    /// <para>Purpose: A battle has the number of the turn it was fought in, and the turn before it has its hex as the <c>battleHex</c> of its combat facts.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: One pair for each recorded battle whose turn left that hex to a battle.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> when a battle has no such turn.</para>
    /// </remarks>
    private static List<Pair> Pairs()
    {
        IReadOnlyList<ReplayCase> cases = ReplayCases.Recorded();
        IReadOnlyList<RecordedTurn> off = RecordedMatches.FogOff();
        IReadOnlyList<RecordedTurn> on = RecordedMatches.FogOn();
        List<Pair> pairs = [];
        foreach ((string name, IReadOnlyList<RecordedBattle> battles, IReadOnlyList<RecordedTurn> turns, int first) in new[] { ("fog-off", RecordedBattles.FogOff(), off, 0), ("fog-on", RecordedBattles.FogOn(), on, off.Count) })
        {
            foreach (RecordedBattle battle in battles)
            {
                string hex = battle.Result.GetProperty("start").GetProperty("snapshot").GetProperty("enclosingStrategicH3Index").GetString() ?? string.Empty;
                int at = turns.ToList().FindIndex(turn => turn.Turn == battle.Turn - 1);
                if (at < 0 || cases[first + at].Result.GetProperty("battleHex").GetString() != hex)
                {
                    throw new InvalidDataException($"{name}: battle {battle.BattleId} has no turn before it that left its hex to it.");
                }

                pairs.Add(new Pair(battle, (cases[first + at], turns[at]), at + 1 < turns.Count ? (cases[first + at + 1], turns[at + 1]) : null));
            }
        }

        return pairs;
    }

    /// <summary>The hexes the units left in the turn before a battle are remembered as the battle's start recorded them.</summary>
    /// <remarks>
    /// <para>Purpose: Replays the turn before each recorded battle and compares the previous hex of every unit that moved in it with the <c>previousHexes</c> of the battle's start.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No difference over the units that moved. Older entries are not compared, because each recorded turn starts from its own recorded state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PreviousHexesOfTheTurnBeforeAreAsTheBattleStartRecorded()
    {
        List<string> differences = [];
        int compared = 0;
        foreach (Pair pair in Pairs())
        {
            (ReplayCase replay, RecordedTurn turn) = pair.Before;
            (MatchState state, List<SeatHireOrder> placed, _, _) = RecordedTurnTests.Prepare(replay, turn);
            TurnResult played = RecordedTurnTests.Play(replay, state, placed);
            Dictionary<UnitId, HexCell> left = state.Units.ToDictionary(unit => unit.Id, unit => unit.Cell);
            Dictionary<UnitId, HexCell> arrived = played.State.Units.ToDictionary(unit => unit.Id, unit => unit.Cell);
            foreach (JsonElement row in pair.Battle.Result.GetProperty("start").GetProperty("previousHexes").EnumerateArray())
            {
                UnitId unit = UnitId.TryParse(row[0].GetString()) ?? throw new InvalidDataException("Bad unit " + row[0]);
                if (!left.TryGetValue(unit, out HexCell from) || !arrived.TryGetValue(unit, out HexCell to) || from == to || WasDropped(state, played.State, unit))
                {
                    continue;
                }

                compared++;
                HexCell wanted = HexCell.Parse(row[1].GetString() ?? string.Empty);
                if (!played.State.PreviousHexes.TryGetValue(unit, out HexCell got) || got != wanted)
                {
                    differences.Add($"{pair.Battle.BattleId}: {unit} came from {wanted} and the port wrote {(played.State.PreviousHexes.TryGetValue(unit, out HexCell other) ? other.ToString() : "nothing")}");
                }
            }
        }

        Assert.True(compared >= 20, "Too few moved units were compared: " + compared);
        Assert.True(differences.Count == 0, $"{differences.Count} of {compared} previous hexes differ. First: {string.Join(" | ", differences.Take(5))}");
    }

    /// <summary>The state a recorded battle leaves is the state its turn is resolved from.</summary>
    /// <remarks>
    /// <para>Purpose: Plays each recorded battle from its start to its end and compares the units, the rubble and, for the hexes the start lists as damaged, the infrastructure it leaves (the start's rows with the rows the recording says the battle added). The start lists only the hexes of the battle, and a later turn's rows hold damage that came after the battle, so the rows of the turn are not compared with the state of the turn it was fought in when that turn's orders were resolved. A battle after the last recorded turn is not compared.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No difference, for every recorded battle that has an end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheStateABattleLeavesIsTheStateItsTurnIsResolvedFrom()
    {
        List<string> differences = [];
        int compared = 0;
        foreach (Pair pair in Pairs())
        {
            List<string> played = [];
            (_, MatchState? ended, _) = RecordedBeatTests.Play(pair.Battle, played);
            if (ended is null || pair.Next is not { } next)
            {
                continue;
            }

            compared++;
            string NameOf(Owner owner) => owner.Seat is { } seat ? RecordedStartTests.Names[seat.Number - 1] : "neutral";
            string[] wantUnits = [.. next.Turn.Result.GetProperty("units").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetString()}|{row[2].GetString()}").Order(StringComparer.Ordinal)];
            string[] gotUnits = [.. ended.Units.Select(unit => $"{unit.Id}|{NameOf(unit.Owner)}|{unit.Cell}").Order(StringComparer.Ordinal)];
            Add(differences, pair, "units", wantUnits, gotUnits);
            string[] wantRubble = [.. next.Replay.Result.GetProperty("rubble").EnumerateArray().Select(row => $"{row[0].GetString()}|{Flag(row[1])}|{Flag(row[2])}|{Flag(row[3])}").Order(StringComparer.Ordinal)];
            string[] gotRubble = [.. ended.Rubble.Select(row => $"{row.Key}|{(row.Value.IsUrban ? 1 : 0)}|{(row.Value.IsAirport ? 1 : 0)}|{(row.Value.IsSeaport ? 1 : 0)}").Order(StringComparer.Ordinal)];
            Add(differences, pair, "rubble", wantRubble, gotRubble);
            JsonElement recorded = pair.Battle.Result;
            Dictionary<string, string> wantDamaged = [];
            foreach (JsonElement row in recorded.GetProperty("start").GetProperty("state").GetProperty("damaged").EnumerateArray().Concat(recorded.GetProperty("end").GetProperty("state").TryGetProperty("damaged", out JsonElement added) ? added.GetProperty("added").EnumerateArray() : []))
            {
                wantDamaged[row[0].GetString() ?? string.Empty] = $"{row[1].GetInt32()}|{row[2].GetInt32()}|{row[3].GetInt32()}";
            }

            string[] want = [.. wantDamaged.Select(row => $"{row.Key}|{row.Value}").Order(StringComparer.Ordinal)];
            string[] gotDamaged = [.. wantDamaged.Keys.Select(hex => ended.Infrastructure.GetValueOrDefault(HexCell.Parse(hex))).Zip(wantDamaged.Keys, (infra, hex) => $"{hex}|{infra.UrbanCells}|{infra.Airports}|{infra.Seaports}").Order(StringComparer.Ordinal)];
            Add(differences, pair, "damaged hexes", want, gotDamaged);
        }

        Assert.True(compared >= 18, "Too few battles were compared: " + compared);
        Assert.True(differences.Count == 0, $"{differences.Count} differences in {compared} battles. First: {string.Join(" | ", differences.Take(5))}");
    }

    /// <summary>Tells whether an aircraft dropped a unit in the turn.</summary>
    /// <remarks>
    /// <para>Purpose: The reference remembers the hex before a move only for a move order, an air ferry and a sealift move, so an air drop leaves the old entry of the dropped unit, which the replay of one turn does not have.</para>
    /// <para>When to use: By the case above, to leave such a unit out of the comparison.</para>
    /// <para>Expected outcome: True when the unit sat in an aircraft before the turn and sits in none after it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="before">The state the turn started from.</param>
    /// <param name="after">The state after the turn.</param>
    /// <param name="unit">The unit.</param>
    private static bool WasDropped(MatchState before, MatchState after, UnitId unit) =>
        before.Units.First(candidate => candidate.Id == unit).Carrier is { } carrier
        && before.Units.First(candidate => candidate.Id == carrier).Type == UnitType.Air
        && after.Units.First(candidate => candidate.Id == unit).Carrier is null;

    /// <summary>Gives a recorded flag as 1 or 0.</summary>
    /// <remarks>
    /// <para>Purpose: The facts write flags as numbers or as booleans.</para>
    /// <para>When to use: By the case above.</para>
    /// <para>Expected outcome: "1" or "0".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The flag.</param>
    private static string Flag(JsonElement value) => value.ValueKind == JsonValueKind.True || (value.ValueKind == JsonValueKind.Number && value.GetInt32() != 0) ? "1" : "0";

    /// <summary>Adds a line when two sorted lists differ.</summary>
    /// <remarks>
    /// <para>Purpose: Names the battle, the field and the first rows that are missing or extra.</para>
    /// <para>When to use: By the case above.</para>
    /// <para>Expected outcome: A line in the list when the two differ, and nothing otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="differences">The list to add to.</param>
    /// <param name="pair">The battle.</param>
    /// <param name="label">The field.</param>
    /// <param name="wanted">The recorded rows.</param>
    /// <param name="got">The rows the port reached.</param>
    private static void Add(List<string> differences, Pair pair, string label, string[] wanted, string[] got)
    {
        if (!wanted.SequenceEqual(got, StringComparer.Ordinal))
        {
            differences.Add($"{pair.Battle.BattleId} {label}: wanted {wanted.Length}, got {got.Length}, missing [{string.Join(", ", wanted.Except(got, StringComparer.Ordinal).Take(3))}], extra [{string.Join(", ", got.Except(wanted, StringComparer.Ordinal).Take(3))}]");
        }
    }
}
