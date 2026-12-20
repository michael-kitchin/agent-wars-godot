using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Combat;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Movement;
using AgentWars.Core.Production;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Production;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Turns;

/// <summary>Plays each recorded turn of both recorded matches whole.</summary>
/// <remarks>
/// <para>Purpose: Starts from the recorded state of each turn with its recorded orders, hire orders and intel, and resolves the turn from the orders to the intel refresh with the recorded battle hex. It then compares the knockouts, queues, points, credits, new units, rubble, fortified cells, every unit's hex, the control after the turn, cargo and, with fog on, the intel of every seat with the recording.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The recorded state after each of the 13 turns with fog on and the 14 with fog off. The seat that the fog-off match knocks out in its twelfth turn is knocked out by the port in that turn and no other. The extract has no per-seat record of a knocked-out seat's report text, so only values are compared.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RecordedTurnTests
{
    /// <summary>Plays every recorded turn whole and compares what the reference recorded.</summary>
    /// <remarks>
    /// <para>Purpose: Each turn starts from the recorded state with its recorded orders and hire orders, and goes through combat, control, production, payroll, hires, the end of turn rules and the intel with the recorded battle hex. The comparison covers the knockouts, queues, points, credits, new units, intel, control, rubble, fortified cells and every unit's hex at the next turn, the cargo, and the operations the recording held after the operations tick.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No difference over 14 and 13 turns, with 1 and 0 knockouts, except for the turn of the fog recording where an anti-air shot of an acclimated armored defender, destroyed by the same strike, now hits and the port loses one unit more (named in the list at the end of the case), and no cargo pair that only one side has. The operations tick runs on the operations and standing orders that the recording held before the turn, and the operations that the recording shows as new after it are launched as the engine launched them, because the campaigns, postures and agreements of the recorded matches are not in the extract and the engine's own choice cannot be repeated. The result must hold the recorded phase, landing hex, units and ships of every operation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryRecordedTurnEndsAsRecorded()
    {
        IReadOnlyList<ReplayCase> cases = ReplayCases.Recorded();
        IReadOnlyList<RecordedTurn> off = RecordedMatches.FogOff();
        IReadOnlyList<RecordedTurn> on = RecordedMatches.FogOn();
        Assert.Equal((14, 13), (off.Count, on.Count));
        List<string> differences = [];
        int[] cargo = [0, 0];
        int knockouts = 0;
        int[] knockoutsOf = [0, 0];
        for (int index = 0; index < cases.Count; index++)
        {
            bool isOff = index < off.Count;
            IReadOnlyList<RecordedTurn> turns = isOff ? off : on;
            int at = isOff ? index : index - off.Count;
            RecordedTurn turn = turns[at];
            knockoutsOf[isOff ? 0 : 1] += turn.Result.GetProperty("knockedOut").GetArrayLength();
            differences.AddRange(Whole(cases[index], turn, at + 1 < turns.Count ? turns[at + 1] : null, cargo, RecordedOperations.Turns(isOff ? "fog-off" : "fog-on")[at]).Select(text => $"{cases[index].Label}: {text}"));
        }

        knockouts = knockoutsOf[0] + knockoutsOf[1];
        Assert.Equal([1, 0], knockoutsOf);
        Assert.Equal(1, knockouts);
        const string Bug = "a defender that a strike just destroyed keeps its weather tags";
        NamedDifferences.Check(
            differences,
            new NamedDifference(Bug, "fog-on turn 3: units after: wanted 77, got 76, missing [a1-a1|opponent|8120bffffffffff], extra []"),
            new NamedDifference(Bug, "fog-on turn 3: units after: wanted 77, got 76, missing [a1-a1|opponent|8120bffffffffff], extra []"),
            // The missing unit saw these 11 hexes, all within 3 hexes of it, so in the port they are stale and not visible to its seat.
            new NamedDifference(Bug, "fog-on turn 3: hex intel: wanted 459, got 459, missing [opponent|810b3ffffffffff|visible|4, opponent|81217ffffffffff|visible|4, opponent|812cbffffffffff|visible|4, opponent|81423ffffffffff|visible|4, opponent|8142bffffffffff|visible|4, opponent|8142fffffffffff|visible|4, opponent|81433ffffffffff|visible|4, opponent|8143bffffffffff|visible|4, opponent|81537ffffffffff|visible|4, opponent|8160bffffffffff|visible|4, opponent|8160fffffffffff|visible|4], extra [opponent|810b3ffffffffff|stale|3, opponent|81217ffffffffff|stale|3, opponent|812cbffffffffff|stale|3, opponent|81423ffffffffff|stale|3, opponent|8142bffffffffff|stale|3, opponent|8142fffffffffff|stale|3, opponent|81433ffffffffff|stale|3, opponent|8143bffffffffff|stale|3, opponent|81537ffffffffff|stale|3, opponent|8160bffffffffff|stale|3, opponent|8160fffffffffff|stale|3]"));
        Assert.Equal([0, 0], cargo);
    }

    /// <summary>No report names a unit of another owner that its seat could not know of.</summary>
    /// <remarks>
    /// <para>Purpose: Over the 13 recorded turns with fog, every unit of another owner that a combat report names was seen before or after the turn, was in a fight with the seat, or was lost to its missile.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No hidden unit is named, and a missile's ID and origin go to its launcher alone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ReportsNameNoHiddenUnit()
    {
        IReadOnlyList<ReplayCase> cases = [.. ReplayCases.Recorded().Where(replay => replay.Label.StartsWith("fog-on", StringComparison.Ordinal))];
        IReadOnlyList<RecordedTurn> turns = RecordedMatches.FogOn();
        Assert.Equal(13, cases.Count);
        List<string> named = [];
        for (int index = 0; index < cases.Count; index++)
        {
            (MatchState state, List<SeatHireOrder> placed, _, _) = Prepare(cases[index], turns[index]);
            TurnResult played = Play(cases[index], state, placed);
            foreach (TurnReport report in played.Reports)
            {
                Owner owner = Owner.Of(report.Seat);
                HashSet<HexCell> seen = [.. SeatPerspective.For(cases[index].Map, state, report.Seat).Visible, .. SeatPerspective.For(cases[index].Map, played.State, report.Seat).Visible];
                HashSet<HexCell> fought = [.. state.Units.Where(unit => unit.Owner == owner).Select(unit => unit.Cell), .. played.State.Units.Where(unit => unit.Owner == owner).Select(unit => unit.Cell), .. report.Combat.OwnLosses.Select(loss => loss.Cell)];
                named.AddRange(report.Combat.EnemyLosses.Where(loss => !(loss.By == owner && loss.Cause == LossCause.Missile) && !seen.Contains(loss.Cell) && !fought.Contains(loss.Cell)).Select(loss => $"{cases[index].Label}: {report.Seat} hears of {loss.Unit}"));
                named.AddRange(report.Combat.MissileStrikes.Where(strike => strike.Owner != owner && (strike.Missile is not null || strike.From is not null)).Select(strike => $"{cases[index].Label}: {report.Seat} learns a missile of {strike.Owner}"));
            }
        }

        Assert.True(named.Count == 0, string.Join("; ", named.Take(5)));
    }

    /// <summary>Plays one recorded turn whole.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the state the recorded hire orders, credits and unit counters, resolves the turn and lists what differs.</para>
    /// <para>When to use: By the case above.</para>
    /// <para>Expected outcome: The differences, and the cargo pairs that only one side has added to the counts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="replay">The recorded turn with its combat facts.</param>
    /// <param name="turn">The recorded turn.</param>
    /// <param name="next">The next recorded turn, or null for the last one.</param>
    /// <param name="cargo">The counts of pairs only the recording has and pairs only the port has.</param>
    private static List<string> Whole(ReplayCase replay, RecordedTurn turn, RecordedTurn? next, int[] cargo, GoldenCase operations)
    {
        JsonElement result = turn.Result;
        JsonElement facts = replay.Result;
        string[] names = replay.Names;
        (MatchState state, List<SeatHireOrder> placed, Dictionary<string, Owner> owners, Dictionary<UnitId, JsonElement> before) = Prepare(replay, turn);
        (MatchState known, string[] kept) = RecordedOperationTick.Replay(replay.Map, Play(replay, state, placed).State, names, operations.Answer);
        Assert.Equal(turn.Turn, operations.Args.GetProperty("turn").GetInt32());

        List<string> differences = [];
        Check(differences, "operations", RecordedOperationTick.Recorded(operations.Answer, names), kept);
        string[] wantedOut = [.. result.GetProperty("outBefore").EnumerateArray().Concat(result.GetProperty("knockedOut").EnumerateArray()).Select(seat => seat.GetString() ?? string.Empty).Order(StringComparer.Ordinal)];
        string[] gotOut = [.. known.Seats.Select((seat, index) => (seat, name: names[index])).Where(pair => !pair.seat.IsActive).Select(pair => pair.name).Order(StringComparer.Ordinal)];
        if (!wantedOut.SequenceEqual(gotOut, StringComparer.Ordinal) || known.Result is not null || known.TurnNumber != turn.Turn + 1)
        {
            differences.Add($"the end of the turn knocked out [{string.Join(", ", gotOut)}] and not [{string.Join(", ", wantedOut)}], ended the match or numbered the next turn wrongly");
        }

        Check(differences, "queues", [.. result.GetProperty("queuesAfter").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetString()}|{row[2].GetInt32()}")],
            [.. known.Production.SelectMany(pair => pair.Value.Queue.Select(entry => $"{pair.Key}|{BuildRules.ItemName(entry.Item)}|{entry.Count}"))]);
        Check(differences, "points", [.. result.GetProperty("progressAfter").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetInt32()}|{row[2].GetInt32()}|{row[3].GetString() ?? "-"}")],
            [.. known.Production.Where(pair => pair.Value.StoredPoints > 0 || pair.Value.KeepBuilding is not null).Select(pair => $"{pair.Key}|{pair.Value.StoredPoints}|{(pair.Value.KeepBuilding is null ? 0 : 1)}|{(pair.Value.KeepBuilding is { } keep ? BuildRules.ItemName(keep) : "-")}")]);
        Dictionary<string, int> credits = result.GetProperty("creditsAfter").EnumerateArray().ToDictionary(row => row[0].GetString() ?? string.Empty, row => row[1].GetInt32());
        Check(differences, "credits", [.. names.Select(name => $"{name}|{credits.GetValueOrDefault(name)}")], [.. known.Seats.Select((seat, index) => $"{names[index]}|{seat.Credits}")]);
        Check(differences, "new units", [.. result.GetProperty("formed").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[2].GetString()}|{row[3].GetInt32()}|{row[4].GetInt32()}")],
            [.. known.Units.Where(unit => !before.ContainsKey(unit.Id)).Select(unit => $"{unit.Id}|{unit.Cell}|{unit.DisplayOrder}|{(unit.IsMercenary ? 1 : 0)}")]);
        Check(differences, "rubble", [.. facts.GetProperty("rubbleAfter").EnumerateArray().Select(row => $"{row[0].GetString()}|{Flag(row[1])}|{Flag(row[2])}|{Flag(row[3])}")],
            [.. known.Rubble.Select(pair => $"{pair.Key}|{(pair.Value.IsUrban ? 1 : 0)}|{(pair.Value.IsAirport ? 1 : 0)}|{(pair.Value.IsSeaport ? 1 : 0)}")]);
        Check(differences, "fortified", [.. facts.GetProperty("fortifiedAfter").EnumerateArray().Select(cell => cell.GetString() ?? string.Empty)], [.. known.FortifiedCells.Values.SelectMany(cells => cells).Select(cell => cell.ToString())]);
        string NameOf(Owner owner) => owners.First(pair => pair.Value == owner).Key;
        Check(differences, "units after", [.. facts.GetProperty("unitsAfter").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetString()}|{row[2].GetString()}")],
            [.. known.Units.Select(unit => $"{unit.Id}|{NameOf(unit.Owner)}|{unit.Cell}")]);
        CheckCargo(differences, facts, known, cargo);
        if (turn.HasFog)
        {
            CheckIntel(differences, result, known, names);
        }

        if (next is not null)
        {
            CheckAfterTurn(differences, known, next, owners);
        }

        return differences;
    }

    /// <summary>Gives the state a recorded turn starts from.</summary>
    /// <remarks>
    /// <para>Purpose: The replayed state with the recorded hire orders, credits, unit counters and knockouts.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: The state, the hire orders in placed order, the owners by name and the recorded units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="replay">The recorded turn with its combat facts.</param>
    /// <param name="turn">The recorded turn.</param>
    internal static (MatchState State, List<SeatHireOrder> Placed, Dictionary<string, Owner> Owners, Dictionary<UnitId, JsonElement> Before) Prepare(ReplayCase replay, RecordedTurn turn)
    {
        JsonElement result = turn.Result;
        string[] names = replay.Names;
        MatchState start = replay.State;
        Dictionary<string, Owner> owners = names.Select((name, index) => (name, owner: Owner.Of(start.Seats[index].Id))).ToDictionary(pair => pair.name, pair => pair.owner);
        owners["neutral"] = Owner.Neutral;
        Dictionary<UnitId, JsonElement> before = result.GetProperty("units").EnumerateArray().ToDictionary(row => UnitId.TryParse(row[0].GetString()) ?? throw new InvalidDataException("Bad unit"));
        MatchState recorded = RecordedProductionTests.Setup(turn, start, owners, before);
        List<HireOrder>[] hires = [.. names.Select(_ => new List<HireOrder>())];
        List<SeatHireOrder> placed = [];
        foreach (JsonElement row in result.GetProperty("hireOrders").EnumerateArray())
        {
            int seat = Array.IndexOf(names, row[0].GetString());
            bool raise = row[1].GetString() == "raise";
            HireOrder order = new(hires[seat].Count + 1, raise ? HireKind.Raise : HireKind.Rehire, RecordedProductionTests.Cell(row[2]), Enum.Parse<UnitType>(row[3].GetString() ?? string.Empty, true), row[4].GetInt32(), row[6].GetInt32(), raise ? null : UnitId.TryParse(row[5].GetString()));
            hires[seat].Add(order);
            placed.Add(new SeatHireOrder(start.Seats[seat].Id, order));
        }

        MatchState state = start with
        {
            Seats = [.. start.Seats.Select((seat, index) => seat with { Credits = recorded.Seats[index].Credits, Sequences = recorded.Seats[index].Sequences, Knockout = recorded.Seats[index].Knockout, HireOrders = [.. hires[index]] })],
        };
        return (state, placed, owners, before);
    }

    /// <summary>Resolves a recorded turn from its recorded state.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the turn with the recorded orders and hire order up to melee, checks that the recorded battle hex is one of the melee candidates, and finishes it with that hex left to the battle, for the comparison and for the report checks.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: The result of the turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="replay">The recorded turn with its combat facts.</param>
    /// <param name="state">The state to start from, with the recorded hires, credits and counters.</param>
    /// <param name="placed">The hire orders in the order they were placed.</param>
    internal static TurnResult Play(ReplayCase replay, MatchState state, List<SeatHireOrder> placed)
    {
        JsonElement facts = replay.Result;
        HashSet<HexCell> battle = facts.TryGetProperty("battleHex", out JsonElement hex) && hex.ValueKind == JsonValueKind.String ? new HashSet<HexCell> { HexCell.Parse(hex.GetString() ?? string.Empty) } : new HashSet<HexCell>();
        var random = new SeededRandomSources();
        PausedTurn paused = StrategicTurn.ResolveMergedToMelee(state, ElectronOriginMaps.For(replay.Map), replay.Orders, random, new TurnExtras(placed, ImmutableHashSet<SeatId>.Empty));
        Assert.True(battle.Count == 0 || paused.Candidates.Any(candidate => battle.Contains(candidate.Cell)), "The recorded battle hex is not a melee candidate");
        return StrategicTurn.Finish(paused, battle, random);
    }

    /// <summary>Compares the cargo pairs after the turn.</summary>
    /// <remarks>
    /// <para>Purpose: The operations tick boards and lands units after the turn, so the cargo of the port must equal the recorded cargo. A pair that only one side has is a difference when its units are lost or apart, and is counted otherwise, and the count must stay zero.</para>
    /// <para>When to use: By <see cref="Whole"/>.</para>
    /// <para>Expected outcome: A difference for a pair whose units are lost or apart, and the counts raised for the rest.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="differences">The differences found so far.</param>
    /// <param name="facts">The recorded combat facts.</param>
    /// <param name="known">The state the port reached.</param>
    /// <param name="cargo">The counts of pairs only the recording has and pairs only the port has.</param>
    private static void CheckCargo(List<string> differences, JsonElement facts, MatchState known, int[] cargo)
    {
        HashSet<string> wanted = [.. facts.GetProperty("cargoAfter").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetString()}")];
        HashSet<string> got = [.. known.Units.Where(unit => unit.Carrier is not null).Select(unit => $"{unit.Id}|{unit.Carrier}")];
        Dictionary<string, MatchUnit> alive = known.Units.ToDictionary(unit => unit.Id.ToString(), StringComparer.Ordinal);
        for (int side = 0; side < 2; side++)
        {
            foreach (string pair in (side == 0 ? wanted.Except(got) : got.Except(wanted)).Order(StringComparer.Ordinal))
            {
                string[] ids = pair.Split('|');
                if (alive.TryGetValue(ids[0], out MatchUnit? passenger) && alive.TryGetValue(ids[1], out MatchUnit? carrier) && passenger.Cell == carrier.Cell)
                {
                    cargo[side]++;
                }
                else
                {
                    differences.Add($"cargo pair {pair} that only {(side == 0 ? "the recording" : "the port")} has has a unit lost or apart");
                }
            }
        }
    }

    /// <summary>Gives a recorded flag as 1 or 0.</summary>
    /// <remarks>
    /// <para>Purpose: The facts write flags as numbers or as booleans.</para>
    /// <para>When to use: By <see cref="Whole"/>.</para>
    /// <para>Expected outcome: "1" or "0".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The flag.</param>
    private static string Flag(JsonElement value) => value.ValueKind == JsonValueKind.True || (value.ValueKind == JsonValueKind.Number && value.GetInt32() != 0) ? "1" : "0";

    /// <summary>Compares what each seat knows after a turn with the recording.</summary>
    /// <remarks>
    /// <para>Purpose: Intel is refreshed last, so it shows an error of any step before it.</para>
    /// <para>When to use: By the chain, for a recording with fog.</para>
    /// <para>Expected outcome: Lines in the list for hex and unit intel that differ.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="differences">The list to add to.</param>
    /// <param name="result">The recorded turn.</param>
    /// <param name="known">The state at the end of the chain.</param>
    /// <param name="names">The recorded name of each seat, in seat order.</param>
    private static void CheckIntel(List<string> differences, JsonElement result, MatchState known, string[] names)
    {
        Check(differences, "hex intel", [.. result.GetProperty("hexIntelAfter").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetString()}|{row[2].GetString()}|{row[3].GetInt32()}")],
            [.. known.Seats.SelectMany((seat, index) => seat.Intel.Hexes.Select(pair => $"{names[index]}|{pair.Key}|{(pair.Value.IsVisible ? "visible" : "stale")}|{pair.Value.LastSeenTurn}"))]);
        Check(differences, "unit intel", [.. result.GetProperty("unitIntelAfter").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetString()}|{row[2].GetString()}|{row[3].GetString()}|{row[4].GetInt32()}|{row[5].GetInt32()}")],
            [.. known.Seats.SelectMany((seat, index) => seat.Intel.Units.Values.Select(intel => $"{names[index]}|{intel.Unit}|{intel.Cell}|{(intel.IsCurrent ? "current" : "stale")}|{intel.LastSeenTurn}|{intel.StaleUntilTurn}"))]);
    }

    /// <summary>Compares the control and the units after a turn with the next recorded turn's planning state.</summary>
    /// <remarks>
    /// <para>Purpose: The next recorded turn lists the control and the planned units as the reference left them, a knocked-out seat's neutral units and cleared hexes included.</para>
    /// <para>When to use: By the chain, for every turn but the last.</para>
    /// <para>Expected outcome: Differences are added to the list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="differences">The list to add to.</param>
    /// <param name="known">The state at the end of the chain.</param>
    /// <param name="next">The next recorded turn.</param>
    /// <param name="owners">The owner of each recorded name.</param>
    private static void CheckAfterTurn(List<string> differences, MatchState known, RecordedTurn next, Dictionary<string, Owner> owners)
    {
        string NameOf(Owner owner) => owners.First(pair => pair.Value == owner).Key;
        Check(differences, "control after", [.. next.Result.GetProperty("control").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetString()}")],
            [.. known.Control.Select(pair => $"{pair.Key}|{NameOf(pair.Value)}")]);
        Check(differences, "units after", [.. next.Result.GetProperty("plannedUnits").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetString()}|{row[2].GetString()}")],
            [.. known.Units.Select(unit => $"{unit.Id}|{NameOf(unit.Owner)}|{unit.Cell}")]);
    }

    /// <summary>Compares two lists as sets with sizes.</summary>
    /// <remarks>
    /// <para>Purpose: Reports the first rows that are missing or extra.</para>
    /// <para>When to use: By <see cref="Chain"/>.</para>
    /// <para>Expected outcome: A line in the list when the two differ.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="differences">The list to add to.</param>
    /// <param name="label">The field.</param>
    /// <param name="wanted">The recorded rows.</param>
    /// <param name="got">The rows of the chain.</param>
    private static void Check(List<string> differences, string label, string[] wanted, string[] got)
    {
        string[] missing = [.. wanted.Except(got, StringComparer.Ordinal)];
        string[] extra = [.. got.Except(wanted, StringComparer.Ordinal)];
        if (missing.Length > 0 || extra.Length > 0 || wanted.Length != got.Length)
        {
            differences.Add($"{label}: wanted {wanted.Length}, got {got.Length}, missing [{string.Join(", ", missing)}], extra [{string.Join(", ", extra)}]");
        }
    }
}
