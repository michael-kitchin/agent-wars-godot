using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Production;
using AgentWars.Core.Randomness;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Production;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Turns;

/// <summary>Plays the second half of each recorded turn of the match with fog as one chain.</summary>
/// <remarks>
/// <para>Purpose: Starts from the state after combat and movement, runs control, production, payroll, hires, the end of the turn and the intel refresh, each from the result of the one before, and compares the control changes, new units, queues, points, credits and the intel of every seat with the recording. The part before this, from the orders to combat, cannot be compared until combat is ported.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The recorded state after each of the 13 turns. No seat is knocked out in this match, so the end of the turn must knock out nobody.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RecordedTurnTests
{
    /// <summary>Compares each recorded turn with the chain.</summary>
    /// <remarks>
    /// <para>Purpose: The whole second half of a turn on one state.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryRecordedTurnEndsAsRecorded()
    {
        IReadOnlyList<RecordedTurn> turns = RecordedMatches.FogOn();
        List<string> differences = [];
        foreach (RecordedTurn turn in turns)
        {
            differences.AddRange(Chain(turn).Select(text => $"turn {turn.Turn}: {text}"));
        }

        Assert.Equal(13, turns.Count);
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join("; ", differences.Take(6)));
    }

    /// <summary>Runs one turn's chain and lists what differs.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the test short.</para>
    /// <para>When to use: By <see cref="EveryRecordedTurnEndsAsRecorded"/>.</para>
    /// <para>Expected outcome: An empty list when the turn agrees.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The recorded turn.</param>
    private static List<string> Chain(RecordedTurn turn)
    {
        JsonElement result = turn.Result;
        GameMap map = RecordedStates.MapOf(turn.Match.GetProperty("mapId").GetString() ?? string.Empty);
        MatchState start = RecordedStates.Start(turn);
        string[] names = [.. turn.Match.GetProperty("seats").EnumerateArray().Select(seat => seat[0].GetString() ?? string.Empty)];
        Dictionary<string, Owner> owners = names.Select((name, index) => (name, owner: Owner.Of(start.Seats[index].Id))).ToDictionary(pair => pair.name, pair => pair.owner);
        owners["neutral"] = Owner.Neutral;
        Dictionary<UnitId, JsonElement> before = result.GetProperty("units").EnumerateArray().ToDictionary(row => UnitId.TryParse(row[0].GetString()) ?? throw new InvalidDataException("Bad unit"));
        MatchState state = RecordedProductionTests.Setup(turn, start, owners, before) with { Phase = MatchPhase.Resolving };
        MatchUnit[] planned = [.. before.Values.Select(row => RecordedProductionTests.Unit(row, owners, before))];
        UnitMove[] moves = [.. result.GetProperty("moves").EnumerateArray().Select(row => new UnitMove(UnitId.TryParse(row[0].GetString()) ?? throw new InvalidDataException("Bad unit"), RecordedProductionTests.Cell(row[3])))];
        IReadOnlyDictionary<Owner, ImmutableSortedSet<HexCell>> traversed = Traversal.Collect(map.Hexes.Keys.ToHashSet(), planned, moves);

        (MatchState controlled, _) = ControlResolution.Resolve(state, traversed);
        (MatchState produced, _) = ProductionPass.Run(map, controlled, new SeededRandomSources());
        MatchState hired = RecordedProductionTests.PayAndHire(turn, map, produced, owners, before);
        MatchState finished = TurnLifecycle.FinishTurn(hired, map);
        MatchState known = IntelRefresh.Apply(map, finished, traversed);

        List<string> differences = [];
        if (known.Seats.Any(seat => !seat.IsActive) || known.Result is not null || known.TurnNumber != turn.Turn + 1)
        {
            differences.Add("the end of the turn knocked a seat out, ended the match or numbered the next turn wrongly");
        }

        Check(differences, "queues", [.. result.GetProperty("queuesAfter").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetString()}|{row[2].GetInt32()}")],
            [.. known.Production.SelectMany(pair => pair.Value.Queue.Select(entry => $"{pair.Key}|{BuildRules.ItemName(entry.Item)}|{entry.Count}"))]);
        Check(differences, "points", [.. result.GetProperty("progressAfter").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetInt32()}|{row[2].GetInt32()}|{row[3].GetString() ?? "-"}")],
            [.. known.Production.Where(pair => pair.Value.StoredPoints > 0 || pair.Value.KeepBuilding is not null).Select(pair => $"{pair.Key}|{pair.Value.StoredPoints}|{(pair.Value.KeepBuilding is null ? 0 : 1)}|{(pair.Value.KeepBuilding is { } keep ? BuildRules.ItemName(keep) : "-")}")]);
        Dictionary<string, int> credits = result.GetProperty("creditsAfter").EnumerateArray().ToDictionary(row => row[0].GetString() ?? string.Empty, row => row[1].GetInt32());
        Check(differences, "credits", [.. names.Select(name => $"{name}|{credits.GetValueOrDefault(name)}")], [.. known.Seats.Select((seat, index) => $"{names[index]}|{seat.Credits}")]);
        Check(differences, "new units", [.. result.GetProperty("formed").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[2].GetString()}|{row[3].GetInt32()}|{row[4].GetInt32()}")],
            [.. known.Units.Where(unit => !before.ContainsKey(unit.Id)).Select(unit => $"{unit.Id}|{unit.Cell}|{unit.DisplayOrder}|{(unit.IsMercenary ? 1 : 0)}")]);
        Check(differences, "hex intel", [.. result.GetProperty("hexIntelAfter").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetString()}|{row[2].GetString()}|{row[3].GetInt32()}")],
            [.. known.Seats.SelectMany((seat, index) => seat.Intel.Hexes.Select(pair => $"{names[index]}|{pair.Key}|{(pair.Value.IsVisible ? "visible" : "stale")}|{pair.Value.LastSeenTurn}"))]);
        Check(differences, "unit intel", [.. result.GetProperty("unitIntelAfter").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetString()}|{row[2].GetString()}|{row[3].GetString()}|{row[4].GetInt32()}|{row[5].GetInt32()}")],
            [.. known.Seats.SelectMany((seat, index) => seat.Intel.Units.Values.Select(intel => $"{names[index]}|{intel.Unit}|{intel.Cell}|{(intel.IsCurrent ? "current" : "stale")}|{intel.LastSeenTurn}|{intel.StaleUntilTurn}"))]);
        return differences;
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
        string[] missing = [.. wanted.Except(got, StringComparer.Ordinal).Take(3)];
        string[] extra = [.. got.Except(wanted, StringComparer.Ordinal).Take(3)];
        if (missing.Length > 0 || extra.Length > 0 || wanted.Length != got.Length)
        {
            differences.Add($"{label}: wanted {wanted.Length}, got {got.Length}, missing [{string.Join(", ", missing)}], extra [{string.Join(", ", extra)}]");
        }
    }
}
