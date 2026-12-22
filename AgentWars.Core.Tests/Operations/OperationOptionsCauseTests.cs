using System.Collections.Immutable;
using System.Text.Json;
using System.Text.RegularExpressions;
using AgentWars.Core.Briefings;
using AgentWars.Core.Campaigns;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Operations;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Consultations;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Operations;

/// <summary>Traces the listed differences of the Operation Options table to the enemy units out of sight.</summary>
/// <remarks>
/// <para>Purpose: Shows that each listed difference from Electron has its cause in an unseen enemy unit.</para>
/// <para>When to use: Part of the operation tests.</para>
/// <para>Expected outcome: Every listed consultation has a cause.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class OperationOptionsCauseTests
{
    /// <summary>Traces every listed difference of the Operation Options table to the enemy units the seat does not see.</summary>
    /// <remarks>
    /// <para>Purpose: A row of the table differs from Electron's only because Electron counted units that the seat could not see (and, in the sea rows, seaports that it did not know of). The rows are made once more with fog switched off, as Electron saw the map. For each of the 44 listed consultations (23 of europe and world, 15 of concert and player, 6 of the battle match campaign), the sea and air rows made from all units must be the ones Electron briefed, those made from the seat's view must differ, and at least one single enemy unit out of sight must change them alone. Land rows came from the units in sight in Electron too, so they are left out.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Every listed consultation has an unseen enemy unit whose presence alone changes the rows, and all units give Electron's rows.</para>
    /// <para>Exceptions: An assertion failure that names the consultations without such a cause.</para>
    /// </remarks>
    [Fact]
    public void EveryListedDifferenceHasAnUnseenEnemyUnitAsItsCause()
    {
        List<string> problems = [];
        int traced = 0;
        Visited.Clear();
        traced += ExportedAi.MatchNames.Sum(name => Trace(ReplayMatch.Of(ExportedAi.Match(name)), string.Empty, ExportedAi.Text, problems));
        traced += ExportedTalk.MatchNames.Sum(name => Trace(ReplayMatch.Of(ExportedTalk.Match(name)), string.Empty, ExportedTalk.Text, problems));
        traced += ExportedBattleMatch.MatchNames.Sum(name => Trace(ReplayMatch.Of(ExportedBattleMatch.Match(name), true), string.Empty, ExportedBattleMatch.Text, problems));
        Assert.True(problems.Count == 0, string.Join(" || ", problems));
        Assert.True(OptionRowDifferences.All.SetEquals(Visited), "Not reached: " + string.Join(", ", OptionRowDifferences.All.Except(Visited)));
        Assert.Equal(OptionRowDifferences.All.Count, traced);
        Assert.Equal(44, traced);
    }

    private sealed record StoredCase(string Match, int Turn, string Seat, string[] Cells, string[] Units);

    /// <summary>Names the unseen enemy unit behind every stored difference of the operation tables.</summary>
    /// <remarks>
    /// <para>Purpose: A reply that names a row now means another objective when the row was made without the unseen units, and the engine starts other operations. For each of the eight consultations, the row that the reply names must be the reference's objective in the rows made as Electron made them and the port's objective in the seat's own rows. For each turn case, an enemy unit that the seat does not see must stand within 2 hexes of an objective or landing that the case names, within the contact radius of an own unit that the case names, or, for the cases that name none, within 2 hexes of an objective of one of the seat's own rows.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Every stored case has its cause.</para>
    /// <para>Exceptions: An assertion failure that names the cases without one.</para>
    /// </remarks>
    [Fact]
    public void EveryStoredDifferenceHasAnUnseenEnemyUnitAsItsCause()
    {
        StoredCase[] consultations =
        [
            new("europe", 7, "opponent3", ["831fb4fffffffff", "831f90fffffffff"], []),
            new("world", 9, "opponent", ["811ebffffffffff", "8131bffffffffff"], []),
            new("concert", 6, "opponent", ["831f83fffffffff", "831f84fffffffff"], []),
            new("player", 2, "opponent", ["811ebffffffffff", "8144bffffffffff"], []),
            new("player", 3, "opponent3", ["812e7ffffffffff", "8164bffffffffff"], []),
            new("player", 4, "opponent3", ["812e7ffffffffff", "8144bffffffffff"], []),
            new("player", 8, "opponent2", ["811fbffffffffff", "8164bffffffffff"], []),
            new("player", 9, "opponent3", ["812e7ffffffffff", "813c3ffffffffff"], []),
        ];
        StoredCase[] turns =
        [
            new("europe", 1, "seat2", [], []),
            new("europe", 8, "opponent", ["831f85fffffffff", "831f83fffffffff"], []),
            new("world", 3, "opponent2", ["811fbffffffffff", "8128fffffffffff"], []),
            new("world", 4, "seat1", [], []),
            new("world", 5, "seat2", [], []),
            new("world", 5, "opponent2", ["811fbffffffffff", "81283ffffffffff"], []),
            new("world", 8, "opponent2", ["811fbffffffffff", "81197ffffffffff"], []),
            new("world", 9, "opponent2", ["811fbffffffffff", "811e3ffffffffff"], []),
            new("world", 10, "opponent", ["81303ffffffffff", "8130bffffffffff"], []),
            new("concert", 5, "opponent4", ["831fa5fffffffff", "831f12fffffffff"], []),
        ];
        List<string> problems = [];
        foreach (StoredCase stored in consultations)
        {
            CheckConsultation(stored, problems);
        }

        foreach (StoredCase stored in turns)
        {
            CheckTurn(stored, problems);
        }

        CheckLift(new StoredCase("concert", 11, "opponent3", ["opponent3-op12"], ["a3-i12", "a3-i14"]), ["a3-i21"], problems);
        CheckLift(new StoredCase("player", 4, "opponent", ["opponent-op5"], ["a1-i2", "a1-i1"]), ["a1-i2"], problems);

        Assert.True(problems.Count == 0, string.Join(" || ", problems));
    }

    private static ReplayMatch StoredReplay(string name) =>
        ExportedAi.MatchNames.Contains(name) ? ReplayMatch.Of(ExportedAi.Match(name)) : ReplayMatch.Of(ExportedTalk.Match(name));

    private static SeatId SeatOf(MatchState state, ReplayMatch replay, string key) =>
        state.Seats.FirstOrDefault(seat => seat.Id.ToString() == key)?.Id ?? state.Seats[Array.IndexOf(replay.Names, key)].Id;

    private static void CheckConsultation(StoredCase stored, List<string> problems)
    {
        ReplayMatch replay = StoredReplay(stored.Match);
        string label = $"{stored.Match} turn {stored.Turn} {stored.Seat}";
        ExportedAiStep step = ExportedConsultations.Consultations(replay.Match).Single(candidate => !candidate.Json.TryGetProperty("beat", out _) && candidate.Json.GetProperty("turn").GetInt32() == stored.Turn && candidate.Json.GetProperty("seat").GetString() == stored.Seat);
        MatchState state = replay.StateOf(step.Before);
        SeatId seat = SeatOf(state, replay, stored.Seat);
        state = ConsultationReplayTests.ContactsTakenLikeTheReference(ConsultationReplayTests.NumberedLikeTheReference(state, seat, stored.Seat, step), seat);
        MatchState prepared = ConsultPreparation.Prepare(replay.Map, state, seat, true);
        CommanderView seen = CommanderView.For(replay.Map, prepared, seat);
        string finalReply = step.Json.GetProperty("exchanges").EnumerateArray()
            .Select(exchange => exchange.GetProperty("reply"))
            .Where(reply => !reply.TryGetProperty("tool_calls", out JsonElement calls) || calls.ValueKind != JsonValueKind.Array)
            .Select(reply => reply.TryGetProperty("content", out JsonElement text) && text.ValueKind == JsonValueKind.String ? text.GetString() ?? string.Empty : string.Empty)
            .Last();
        Match named = Regex.Match(finalReply, "\"option\"\\s*:\\s*\"([A-Z])\"");
        if (!named.Success)
        {
            problems.Add($"{label}: the final reply names no option letter");
            return;
        }

        int index = OperationRules.OptionLetters.IndexOf(named.Groups[1].Value);
        ImmutableArray<OperationCandidate> electron = ElectronMenu(seen, WithUnits(seen, prepared.Units), seat);
        ImmutableArray<OperationCandidate> ours = OperationCandidates.ForSeat(new OperationCandidateRequest { View = seen, Active = prepared.Seats.First(candidate => candidate.Id == seat).Memory.Operations, IncludeLand = true });
        string reference = index < electron.Length ? electron[index].Objective.ToString() : string.Empty;
        string port = index < ours.Length ? ours[index].Objective.ToString() : string.Empty;
        if (reference != stored.Cells[1] || port != stored.Cells[0])
        {
            problems.Add($"{label}: row {named.Groups[1].Value} is {reference} as Electron made the rows (wanted {stored.Cells[1]}) and {port} in the seat's own rows (wanted {stored.Cells[0]})");
        }
    }

    private static void CheckTurn(StoredCase stored, List<string> problems)
    {
        ReplayMatch replay = StoredReplay(stored.Match);
        string label = $"{stored.Match} turn {stored.Turn} {stored.Seat}";
        ExportedAiStep step = replay.Match.Steps.Single(candidate => candidate.Kind == "turn" && candidate.Json.GetProperty("turn").GetInt32() == stored.Turn);
        bool found = false;
        foreach (AiTables tables in new[] { step.Before, step.After })
        {
            MatchState state = replay.StateOf(tables);
            SeatId seat = SeatOf(state, replay, stored.Seat);
            CommanderView seen = CommanderView.For(replay.Map, state, seat);
            HashSet<UnitId> known = [.. seen.Units.Select(unit => unit.Id)];
            MatchUnit[] hidden = [.. state.Units.Where(unit => unit.Owner.Seat != seat && !known.Contains(unit.Id))];
            HexCell[] near = [.. stored.Cells.Select(HexCell.Parse)];
            if (stored.Cells.Length == 0 && stored.Units.Length == 0)
            {
                near = [.. OperationCandidates.ForSeat(new OperationCandidateRequest { View = seen, Active = [], IncludeLand = false }).Select(candidate => candidate.Objective)];
            }

            found |= hidden.Any(enemy => near.Any(cell => HexRange.IsWithin(cell, enemy.Cell, 2))
                || state.Units.Any(own => stored.Units.Contains(own.Id.ToString()) && HexRange.IsWithin(own.Cell, enemy.Cell, CampaignRules.ContactRadius)));
        }

        if (!found)
        {
            problems.Add($"{label}: no unit out of sight stands near the objectives or units of the case");
        }
    }

    private static void CheckLift(StoredCase stored, string[] referenceUnits, List<string> problems)
    {
        ReplayMatch replay = StoredReplay(stored.Match);
        string label = $"{stored.Match} turn {stored.Turn} {stored.Seat}";
        ExportedAiStep step = replay.Match.Steps.Single(candidate => candidate.Kind == "turn" && candidate.Json.GetProperty("turn").GetInt32() == stored.Turn);
        List<string> got = [];
        foreach ((string moment, AiTables tables) in new[] { ("before the turn", step.Before), ("after the turn", step.After) })
        {
            MatchState state = replay.StateOf(tables);
            SeatId seat = SeatOf(state, replay, stored.Seat);
            ImmutableArray<Operation> active = [.. state.Seats.First(candidate => candidate.Id == seat).Memory.Operations.Where(operation => operation.Id.ToString() != stored.Cells[0])];
            string ours = FirstAirUnits(CommanderView.For(replay.Map, state, seat), active);
            string everything = FirstAirUnits(CommanderView.For(replay.Map, state with { Settings = state.Settings with { FogOfWar = false } }, seat), active);
            string[] units = everything.Split(',');
            if (ours == string.Join(",", stored.Units) && referenceUnits.All(units.Contains) && stored.Units.Except(referenceUnits).Any(unit => !units.Contains(unit)))
            {
                return;
            }

            got.Add($"{moment}: {ours} from the seat's view and {everything} with every unit in sight");
        }

        problems.Add($"{label}: wanted {string.Join(",", stored.Units)} from the seat's view, and with every unit in sight {string.Join(",", referenceUnits)} and not every one of the first; got " + string.Join("; ", got));
    }

    private static string FirstAirUnits(CommanderView view, ImmutableArray<Operation> active)
    {
        OperationCandidate? first = OperationCandidates.ForSeat(new OperationCandidateRequest { View = view, Active = active }).FirstOrDefault(row => row.Method == OperationChoiceMethod.Air);
        return first is null ? "none" : string.Join(",", first.Units.Select(unit => unit.ToString()));
    }

    private static ImmutableArray<OperationCandidate> ElectronMenu(CommanderView seen, CommanderView counted, SeatId seat)
    {
        MatchState state = seen.State;
        MatchSeat own = state.Seats.First(candidate => candidate.Id == seat);
        ImmutableArray<Operation> active = own.Memory.Operations;
        PostureSettings settings = PostureSettings.ForSeat(own);
        var terrain = new LiftTerrain(counted);
        CampaignPlan? plan = CampaignObjectiveFlow.PlanFor(seen);
        HashSet<UnitId> protectedIds = LiftRules.ProtectedUnitIds(counted.Units, seat, terrain.EnemyUnitsWithin, [.. plan?.Defenders ?? []]);
        ImmutableArray<OperationCandidate> land = LandOperationCandidates.List(seen, new LiftTerrain(seen), null);
        ImmutableArray<OperationCandidate> sea = OperationCandidates.MethodHasRoom(state, active, OperationMethod.Sea, settings)
            ? SeaOperationCandidates.List(new SeaCandidateInput
            {
                View = counted,
                Terrain = terrain,
                Active = active,
                ProtectedUnitIds = protectedIds,
                HasCampaignPlan = plan is not null,
                OnlyObjective = null,
                Settings = settings,
                ReserveForCampaignLift = CampaignStrandedUnits.ReserveApplies(counted, counted.Units, active, protectedIds),
            })
            : [];
        ImmutableArray<OperationCandidate> air = OperationCandidates.MethodHasRoom(state, active, OperationMethod.Air, settings)
            ? AirOperationCandidates.List(new AirCandidateInput(counted, terrain, active, protectedIds, null))
            : [];
        ImmutableArray<OperationCandidate> rows = OperationCandidates.MenuRows(land, sea, air);
        return [.. settings.MenuMethodOrder.SelectMany(method => rows.Where(row => row.Method == method))];
    }

    private static readonly HashSet<string> Visited = [];

    private static int Trace(ReplayMatch replay, string prefix, Func<System.Text.Json.JsonElement, string> text, List<string> problems)
    {
        int traced = 0;
        GameMap map = replay.Map;
        foreach (ExportedAiStep step in ExportedConsultations.Consultations(replay.Match).Where(candidate => !candidate.Json.TryGetProperty("beat", out _)))
        {
            string seatName = step.Json.GetProperty("seat").GetString() ?? string.Empty;
            string label = $"{prefix}{replay.Name} turn {step.Json.GetProperty("turn").GetInt32()} {seatName}";
            if (!OptionRowDifferences.Applies(label))
            {
                continue;
            }

            Visited.Add(label);
            MatchState state = replay.StateOf(step.Before);
            SeatId seat = state.Seats[Array.IndexOf(replay.Names, seatName)].Id;
            state = ConsultationReplayTests.ContactsTakenLikeTheReference(ConsultationReplayTests.NumberedLikeTheReference(state, seat, seatName, step), seat);
            MatchState prepared = ConsultPreparation.Prepare(map, state, seat, true);
            CommanderView seen = CommanderView.For(map, prepared, seat);
            ImmutableArray<MatchUnit> hidden = [.. prepared.Units.Where(unit => unit.Owner.Seat != seat && seen.Units.All(known => known.Id != unit.Id))];
            string? section = ExportedConsultations.Section(text(step.Json.GetProperty("prompt")[2][1]), "### Operation Options");
            string[] briefed = [.. section!.Split('\n').Where(line => line.StartsWith("| ", StringComparison.Ordinal)).Skip(2)];
            HashSet<string> seenRows = SeaAndAirRows(map, seen, seen, seat);
            HashSet<string> electronMade = SeaAndAirRows(map, seen, WithUnits(seen, prepared.Units), seat);
            string[] electronRows = [.. briefed.Select(row => OperationOptionsTests.Wanted([.. row.Trim('|').Split(" | ").Select(cell => cell.Trim())])).Where(wanted => !wanted.Contains(" land ", StringComparison.Ordinal)).Select(wanted => wanted[1..])];
            int culprits = hidden.Count(unit => !SeaAndAirRows(map, seen, WithUnits(seen, [.. prepared.Units.Where(candidate => candidate.Id == unit.Id || seen.Units.Any(known => known.Id == candidate.Id))]), seat).SetEquals(seenRows));
            if (electronRows.Any(row => !electronMade.Contains(row)) || seenRows.SetEquals(electronMade) || culprits == 0)
            {
                problems.Add($"{label}: the rows made as Electron made them hold {electronRows.Count(row => electronMade.Contains(row))} of its {electronRows.Length} sea and air rows, the view's rows {(seenRows.SetEquals(electronMade) ? "equal" : "differ from")} those, {hidden.Length} unseen enemy units, {culprits} change the rows alone");
            }
            else
            {
                traced++;
            }
        }

        return traced;
    }

    private static CommanderView WithUnits(CommanderView view, ImmutableArray<MatchUnit> units) => view with { Perspective = view.Perspective with { Units = units } };

    /// <summary>Lists the facts of the sea and air rows that the table offers.</summary>
    /// <remarks>
    /// <para>Purpose: Land rows always came from the units in sight, in Electron too, so only the sea and air rows tell whether the planning counted the unseen units. Electron built them from the state as the seat sees it, with the units of the whole map, so the campaign plan, its defenders and the known cities come from the seat's view and the terrain, the protected units and the enemy counts come from the units given.</para>
    /// <para>When to use: By the cause test.</para>
    /// <para>Expected outcome: The facts of every sea and air row of the menu, without its letter.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="seen">The seat's view, which plans the campaign.</param>
    /// <param name="counted">The view whose units the terrain counts.</param>
    /// <param name="seat">The consulted seat.</param>
    private static HashSet<string> SeaAndAirRows(GameMap map, CommanderView seen, CommanderView counted, SeatId seat)
    {
        MapCodes codes = MapCodes.For(map);
        return [.. ElectronMenu(seen, counted, seat).Where(candidate => candidate.Method != OperationChoiceMethod.Land).Select(candidate => OperationOptionsTests.Facts(codes, 0, candidate)[1..])];
    }
}
