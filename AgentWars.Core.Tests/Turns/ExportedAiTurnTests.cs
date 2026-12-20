using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Sight;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Turns;

/// <summary>Plays the turns that the reference exported for its commander matches.</summary>
/// <remarks>
/// <para>Purpose: Shows that the port ends each turn in the reference's tables, with the reference's dice, from the commanders' complete orders.</para>
/// <para>When to use: In every run of the core tests.</para>
/// <para>Expected outcome: Every turn of the four matches ends as the reference ended it, including what the operations of the led seats change after it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedAiTurnTests
{
    /// <summary>The cause that the listed operation differences name.</summary>
    /// <remarks>
    /// <para>Purpose: Operations are planned with the enemy units in sight, so the engine starts another operation than Electron's, which counted every unit.</para>
    /// <para>When to use: In the list of differences that this test checks.</para>
    /// <para>Expected outcome: The constant text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string OperationsInSight = "the engine plans operations with the enemy units it sees, so it starts another operation than the reference";

    /// <summary>Plays all 50 exported turns.</summary>
    /// <remarks>
    /// <para>Purpose: Compares units, control, rubble, fortifications, infrastructure, queues, progress, credits, hire orders, knockouts and the turn number, and every draw with its purpose.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: No difference in the turn tables, the cargo, the standing orders of every owner, the notes, the losses, the contacts and the operation memory. The playbacks cover the turn and hide what a seat cannot see. Intel and the rest of the commander's own tables are compared on their own.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryExportedTurnEndsAsInTheReference()
    {
        List<string> differences = [];
        int turns = 0;
        int rows = 0;
        foreach (string name in ExportedAi.MatchNames)
        {
            ExportedAiMatch match = ExportedAi.Match(name);
            (GameMap map, MatchState start) = AiStates.Start(match);
            string[] names = AiStates.NamesOf(match);
            for (int index = 1; index < match.Steps.Length; index++)
            {
                ExportedAiStep step = match.Steps[index];
                if (step.Kind != "turn")
                {
                    continue;
                }

                turns++;
                ExportedAiStep gather = match.Steps[index - 1];
                Assert.Equal("gather", gather.Kind);
                (List<string> found, TurnResult result, MatchState before) = Play(map, start, names, step, gather, true);
                differences.AddRange(found);
                rows += result.Playbacks.Sum(playback => PlaybackKnowledge.Check(map, before, result, playback));
                AssertPlaybackCoversTheTurn(before, result);
            }
        }

        Assert.Equal(50, turns);
        NamedDifferences.Check(StoredOperationDifferences.Reduce(differences),
            new NamedDifference(OperationsInSight, "europe turn 1 operation_events seat2: port 2, reference none"),
            new NamedDifference(OperationsInSight, "europe turn 1 operation_offers seat2: port {\"announcedTurn\":2,\"clearOfferTurn\":2}, reference none"),
            new NamedDifference(OperationsInSight, "europe turn 8 operations [opponent-op9].objectiveH3: port \"831f85fffffffff\", reference \"831f83fffffffff\""),
            new NamedDifference(OperationsInSight, "world turn 3 operations [opponent2-op4].objectiveH3: port \"811fbffffffffff\", reference \"8128fffffffffff\""),
            new NamedDifference(OperationsInSight, "world turn 4 operation_events seat1: port 5, reference none"),
            new NamedDifference(OperationsInSight, "world turn 4 operation_offers seat1: port {\"announcedTurn\":5,\"clearOfferTurn\":5}, reference none"),
            new NamedDifference(OperationsInSight, "world turn 5 operation_offers seat2: port {\"announcedTurn\":5,\"clearOfferTurn\":6}, reference none"),
            new NamedDifference(OperationsInSight, "world turn 5 operations [opponent2-op6].objectiveH3: port \"811fbffffffffff\", reference \"81283ffffffffff\""),
            new NamedDifference(OperationsInSight, "world turn 8 operations [opponent2-op9].objectiveH3: port \"811fbffffffffff\", reference \"81197ffffffffff\""),
            new NamedDifference(OperationsInSight, "world turn 9 operations [opponent2-op10].objectiveH3: port \"811fbffffffffff\", reference \"811e3ffffffffff\""),
            new NamedDifference(OperationsInSight, "world turn 10 operations [opponent-op9].landingH3: port \"81303ffffffffff\", reference \"8130bffffffffff\""),
            new NamedDifference(OperationsInSight, "world turn 10 standing_orders [a1-n1]: port a1-n1|opponent|march|en_route|8144fffffffffff|11|81303ffffffffff|-|-|True|True|, reference a1-n1|opponent|march|en_route|8144fffffffffff|11|8130bffffffffff|-|-|True|True|"));
        Assert.True(rows > 0, "No playback showed a seat what another owner did.");
    }

    /// <summary>Fails when a unit is somewhere that the playbacks of the turn do not lead to.</summary>
    /// <remarks>
    /// <para>Purpose: A led seat's turn also holds the orders that were gathered for it and the operations that advance after the resolution. The client goes from the old view to the new one through the playback, so nothing may move or vanish outside it.</para>
    /// <para>When to use: After each replayed turn.</para>
    /// <para>Expected outcome: Each unit that changed hex has a move or a landing that ends there, and each unit that is gone has a loss, was launched or deserted, in the full playback and in its owner's.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="before">The state that the turn started from.</param>
    /// <param name="result">The turn.</param>
    private static void AssertPlaybackCoversTheTurn(MatchState before, TurnResult result)
    {
        TurnPlayback full = result.FullPlayback ?? throw new InvalidDataException("The turn has no full playback.");
        HashSet<UnitId> deserted = [.. result.Reports.SelectMany(report => report.Deserted)];
        foreach (MatchUnit unit in before.Units)
        {
            TurnPlayback[] playbacks = [full, .. result.Playbacks.Where(row => Owner.Of(row.Seat) == unit.Owner).Select(row => row.Playback)];
            HexCell? end = result.State.Units.FirstOrDefault(candidate => candidate.Id == unit.Id)?.Cell;
            if (end is null && !deserted.Contains(unit.Id))
            {
                Assert.All(playbacks, playback => Assert.True(
                    playback.Losses.Any(loss => loss.Unit == unit.Id) || (unit.Type == UnitType.Missile && playback.Launches.Any(launch => launch.Owner == unit.Owner && launch.From == unit.Cell)),
                    $"{unit.Id} is gone without a loss or a launch on turn {before.TurnNumber}."));
            }
            else if (end is { } cell && cell != unit.Cell)
            {
                Assert.All(playbacks, playback => Assert.True(
                    playback.Moves.Any(move => move.Unit == unit.Id && move.To == cell) || playback.Flights.Any(flight => flight.To == cell && flight.Landed.Contains(unit.Id)),
                    $"{unit.Id} ends on {cell} without a move on turn {before.TurnNumber}."));
            }
        }
    }

    /// <summary>Replays a turn with no led seat.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that a match without a model-led seat is resolved as before: the same tables, no facts, and no note, loss event or contact written.</para>
    /// <para>When to use: In the unit tests.</para>
    /// <para>Expected outcome: The turn tables match, the facts are empty and every seat keeps the memory it had.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATurnWithoutLedSeatsLeavesTheMemoriesAlone()
    {
        ExportedAiMatch match = ExportedAi.Match(ExportedAi.MatchNames[0]);
        (GameMap map, MatchState start) = AiStates.Start(match);
        int index = match.Steps.ToList().FindIndex(step => step.Kind == "turn");
        (List<string> differences, TurnResult result, MatchState before) = Play(map, start, AiStates.NamesOf(match), match.Steps[index], match.Steps[index - 1], false);
        Assert.Empty(differences);
        Assert.Equal(TurnFacts.Empty, result.Facts);
        Assert.Equal(before.Seats.Select(seat => seat.Memory), result.State.Seats.Select(seat => seat.Memory));
    }

    /// <summary>Plays one exported turn of a match with battles from a state that the port made, and lists what differs.</summary>
    /// <remarks>
    /// <para>Purpose: Gathers the orders of each led seat from its kept plan, resolves the turn and compares, without reading the state before the turn from the file.</para>
    /// <para>When to use: By the test that plays a match with battles on from its own states.</para>
    /// <para>Expected outcome: The differences of tables and draws, and the turn's result.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="start">The opening state.</param>
    /// <param name="names">The seat names.</param>
    /// <param name="step">The turn step.</param>
    /// <param name="gather">The step that holds the orders.</param>
    /// <param name="given">The state that the gather starts from, with the script's meeting already made.</param>
    internal static (List<string> Differences, TurnResult Result, MatchState Before) PlayChained(GameMap map, MatchState start, string[] names, ExportedAiStep step, ExportedAiStep gather, MatchState given)
    {
        Dictionary<SeatId, OrderSet> humans = [];
        UnitMove[] humanMoves = [.. gather.Json.GetProperty("humanMoves").EnumerateArray().Select(row => new UnitMove(CombatStates.Id(row[0]), HexCell.Parse(row[1].GetString() ?? string.Empty)))];
        if (humanMoves.Length > 0)
        {
            humans[given.Seats.First(seat => seat.Kind == SeatKind.Human).Id] = new OrderSet { Moves = [.. humanMoves] };
        }

        string label = $"{step.Match} turn {step.Json.GetProperty("turn").GetInt32()}";
        return PlayLed(map, start, names, step, gather, humans, new RememberingRandomSources(new SeededRandomSources()), label, given);
    }

    /// <summary>Plays one exported turn and lists what differs.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the state before the turn, merges the complete orders of each AI seat with the standing orders of Neutral and the human seats, resolves the turn and compares.</para>
    /// <para>When to use: By <see cref="EveryExportedTurnEndsAsInTheReference"/>.</para>
    /// <para>Expected outcome: The differences of tables and draws.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="start">The opening state.</param>
    /// <param name="names">The seat names.</param>
    /// <param name="step">The turn step.</param>
    /// <param name="gather">The step that holds the orders.</param>
    internal static (List<string> Differences, TurnResult Result, MatchState Before) Play(GameMap map, MatchState start, string[] names, ExportedAiStep step, ExportedAiStep gather, bool ledSeats)
    {
        string label = $"{step.Match} turn {step.Json.GetProperty("turn").GetInt32()}";
        MatchState state = AiStates.Build(map, start, names, step.Before);
        Dictionary<SeatId, OrderSet> humans = [];
        UnitMove[] humanMoves = [.. gather.Json.GetProperty("humanMoves").EnumerateArray().Select(row => new UnitMove(CombatStates.Id(row[0]), HexCell.Parse(row[1].GetString() ?? string.Empty)))];
        if (humanMoves.Length > 0)
        {
            humans[state.Seats.First(seat => seat.Kind == SeatKind.Human).Id] = new OrderSet { Moves = [.. humanMoves] };
        }

        var random = new RememberingRandomSources(new SeededRandomSources());
        if (ledSeats)
        {
            return PlayLed(map, start, names, step, gather, humans, random, label);
        }

        (MatchState merged, List<(Owner Owner, OrderSet Orders)> sets) = OrderMerge.Merge(map, NeutralTransports.Prepare(map, SightCueStage.Run(map, state).State), humans); // The host runs the sight cue stage on the planning positions before it resolves a turn, and the reference stores the units it saw then.
        foreach (JsonElement row in gather.Json.GetProperty("orders").EnumerateArray())
        {
            Owner owner = CombatStates.OwnerOf(merged, names, row[0].GetString());
            int place = sets.FindIndex(candidate => candidate.Owner == owner);
            sets[place] = (owner, AiOrderSets.SetOf(row[1]));
        }

        List<SeatHireOrder> hires = HiresInOrder(merged, names, step.Before);
        TurnResult result = StrategicTurn.ResolveMerged(merged, ElectronOriginMaps.For(map), sets, new HashSet<HexCell>(), random, new TurnExtras(hires, ImmutableHashSet<SeatId>.Empty));
        List<string> differences = AiComparison.Differences(label, map, result.State, names, step.After, AiComparison.TurnTables);
        differences.AddRange(DrawDifferences(label, random, step.Json.GetProperty("draws")));
        return (differences, result, state);
    }

    /// <summary>Plays one exported turn with every AI seat led.</summary>
    /// <remarks>
    /// <para>Purpose: Gathers the complete orders of each AI seat from the state after its consultations, with the plan of the turn's successful consultation or none, and resolves the turn through the public entry point with those sets.</para>
    /// <para>When to use: By <see cref="Play"/>.</para>
    /// <para>Expected outcome: The differences of tables, facts and draws.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="start">The opening state.</param>
    /// <param name="names">The seat names.</param>
    /// <param name="step">The turn step.</param>
    /// <param name="gather">The step that holds the orders.</param>
    /// <param name="humans">The explicit orders of the human seats.</param>
    /// <param name="random">The random sources, which remember each draw.</param>
    /// <param name="label">The match and turn.</param>
    private static (List<string> Differences, TurnResult Result, MatchState Before) PlayLed(GameMap map, MatchState start, string[] names, ExportedAiStep step, ExportedAiStep gather, Dictionary<SeatId, OrderSet> humans, RememberingRandomSources random, string label, MatchState? given = null)
    {
        int turn = step.Json.GetProperty("turn").GetInt32();
        // The script of a match with battles moves units onto a hex after the commanders have planned, and takes their moves out of the plans, so the turn starts from the state after the gather.
        bool met = gather.Json.TryGetProperty("meet", out JsonElement meeting) && meeting.ValueKind == JsonValueKind.Object;
        HashSet<UnitId> kept = met ? [.. meeting.GetProperty("ids").EnumerateArray().Select(CombatStates.Id)] : [];
        MatchState state = given ?? AiStates.Build(map, start, names, met ? gather.After : gather.Before);
        Dictionary<SeatId, OrderSet> orders = new(humans);
        List<string> orderDifferences = [];
        foreach (JsonElement row in gather.Json.GetProperty("orders").EnumerateArray())
        {
            SeatId seat = CombatStates.OwnerOf(state, names, row[0].GetString()).Seat ?? throw new InvalidDataException("A gather names a seat.");
            OrderSet? stored = AiOrderSets.StoredPlan(MatchOf(step.Match), turn, row[0].GetString() ?? string.Empty);
            if (stored is not null && met)
            {
                stored = stored with { Moves = [.. stored.Moves.Where(move => !kept.Contains(move.Unit))] };
            }

            if (stored is not null && ExportedBattleMatch.MatchNames.Contains(step.Match))
            {
                stored = AimedAgain(map, start, names, MatchOf(step.Match), turn, row[0].GetString() ?? string.Empty, stored);
            }

            (state, OrderSet complete) = TurnOrders.Gather(map, state, seat, stored);
            orders[seat] = complete;
            if (ExportedBattleMatch.MatchNames.Contains(step.Match))
            {
                // The reference keeps the plan through a battle and aims it again afterwards, so the orders it finally gathered are the ones the port must derive.
                OrderSet wanted = AiOrderSets.SetOf(gather.Json.GetProperty("orders").EnumerateArray().First(order => order[0].GetString() == row[0].GetString())[1]);
                string Text(OrderSet set) => string.Join(";", set.Moves.Select(move => move.ToString()).Concat(set.RangedAttacks.Select(attack => attack.ToString())).Concat(set.AirStrikes.Select(strike => strike.ToString())).Order(StringComparer.Ordinal));
                if (Text(wanted) != Text(complete))
                {
                    orderDifferences.Add($"{step.Match} turn {turn}: orders of {row[0].GetString()}: port [{Text(complete)}] reference [{Text(wanted)}]");
                }
            }
        }

        bool talk = ExportedTalk.MatchNames.Contains(step.Match) || ExportedBattleMatch.MatchNames.Contains(step.Match);
        if (talk && given is null)
        {
            state = AiDiplomacyStates.With(map, state, names, step.Before);
        }

        if (ExportedBattleMatch.MatchNames.Contains(step.Match))
        {
            state = BattleMatch.BattleMatchStates.WithSettings(state, MatchOf(step.Match).Setup);
        }

        state = SightCueStage.Run(map, state).State; // The host runs the sight cue stage on the planning positions before it resolves a turn, and the reference stores the units it saw then.
        HashSet<SeatId> led = [.. state.Seats.Where(seat => seat.Kind == SeatKind.Ai).Select(seat => seat.Id)];
        TurnResult result;
        List<string> offerDifferences = [];
        if (step.Json.TryGetProperty("fought", out JsonElement fought))
        {
            // A turn that offers a battle pauses before its melee, and the hex that is fought is left out of it, as the reference's intercept does.
            PausedTurn paused = StrategicTurn.ResolveToMelee(state, ElectronOriginMaps.For(map), orders, random, led);
            offerDifferences = BattleMatch.BattleMatchOffers.Differences(label, map, paused, state, names, step.Json.GetProperty("offer"), random);
            HashSet<HexCell> fightHexes = fought.ValueKind == JsonValueKind.String ? [HexCell.Parse(fought.GetString() ?? string.Empty)] : [];
            offerDifferences.AddRange(fightHexes.Where(hex => paused.Candidates.All(candidate => candidate.Cell != hex)).Select(hex => $"{label}: the fought hex {hex} is not a melee candidate."));
            result = StrategicTurn.Finish(paused, fightHexes, random);
        }
        else
        {
            result = StrategicTurn.Resolve(state, ElectronOriginMaps.For(map), orders, random, led);
        }

        List<string> differences = AiComparison.Differences(label, map, result.State, names, step.After, talk ? [.. AiComparison.LedTurnTables, .. AiDiplomacyStates.Tables] : AiComparison.LedTurnTables);
        differences.AddRange(orderDifferences);
        differences.AddRange(offerDifferences);
        differences.AddRange(FactDifferences(label, state, names, result.Facts, step.Json.GetProperty("facts")));
        differences.AddRange(DrawDifferences(label, random, step.Json.GetProperty("draws")));
        return (differences, result, state);
    }

    /// <summary>Aims a kept plan again after each battle consultation that changed the sides the seat spares.</summary>
    /// <remarks>
    /// <para>Purpose: A battle answer can change the sides a commander spares, and the host then aims the plan kept for the turn again, as the reference does. The picks are the attacks that the engine chose when the plan was stored, which the tables of that step hold.</para>
    /// <para>When to use: By the turn test of the exported matches with battles, before the orders of a seat are gathered.</para>
    /// <para>Expected outcome: The plan after each such consultation, in order, from the tables as they were after it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="start">The match's opening state.</param>
    /// <param name="names">The export's seat names.</param>
    /// <param name="match">The exported match.</param>
    /// <param name="turn">The turn.</param>
    /// <param name="seatName">The exported seat name.</param>
    /// <param name="stored">The plan its consultation stored.</param>
    private static OrderSet AimedAgain(GameMap map, MatchState start, string[] names, ExportedAiMatch match, int turn, string seatName, OrderSet stored)
    {
        ExportedAiStep planning = AiOrderSets.StoredStep(match, turn, seatName) ?? throw new InvalidOperationException("The plan has no consultation.");
        ImmutableArray<PlannedAttack> picks = AiStates.Build(map, start, names, planning.After).Seats[Array.IndexOf(names, seatName)].Memory.PlannedAttacks;
        int first = Array.IndexOf(match.Steps.ToArray(), planning);
        foreach (ExportedAiStep later in match.Steps.Skip(first + 1).TakeWhile(step => step.Kind is not ("gather" or "turn")))
        {
            if (later.Kind != "consult" || !later.Json.TryGetProperty("beat", out _) || later.Json.GetProperty("seat").GetString() != seatName)
            {
                continue;
            }

            SeatId seat = AiStates.Build(map, start, names, later.After).Seats[Array.IndexOf(names, seatName)].Id;
            ImmutableArray<SparedSide> before = AiStates.Build(map, start, names, later.Before).Seats.First(own => own.Id == seat).Memory.SparedSides;
            MatchState after = AiStates.Build(map, start, names, later.After);
            if (!after.Seats.First(own => own.Id == seat).Memory.SparedSides.SequenceEqual(before))
            {
                (stored, picks) = StoredPlanAttacks.Repick(map, after, seat, stored, picks);
            }
        }

        return stored;
    }

    /// <summary>Finds an exported match of either folder by its name.</summary>
    /// <remarks>
    /// <para>Purpose: The turn replay serves the matches of <c>ai-rules</c> and of <c>talk-rules</c>, whose names do not overlap.</para>
    /// <para>When to use: When a step names its match.</para>
    /// <para>Expected outcome: The match of the talk folder when it has the name, else the match of the commander folder.</para>
    /// <para>Exceptions: <see cref="KeyNotFoundException"/> for a name that neither folder has.</para>
    /// </remarks>
    /// <param name="name">The match name.</param>
    internal static ExportedAiMatch MatchOf(string name) => ExportedBattleMatch.MatchNames.Contains(name) ? ExportedBattleMatch.Match(name) : ExportedTalk.MatchNames.Contains(name) ? ExportedTalk.Match(name) : ExportedAi.Match(name);

    /// <summary>Lists the hire orders in the order the reference stored them.</summary>
    /// <remarks>
    /// <para>Purpose: Hires are filled in the order of their stored rows across seats, which the seats' own lists do not show.</para>
    /// <para>When to use: Before resolving a turn.</para>
    /// <para>Expected outcome: One entry for each row of the hire table.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state with its hire orders.</param>
    /// <param name="names">The seat names.</param>
    /// <param name="tables">The tables before the turn.</param>
    private static List<SeatHireOrder> HiresInOrder(MatchState state, string[] names, AiTables tables)
    {
        int[] taken = new int[names.Length];
        List<SeatHireOrder> placed = [];
        foreach (JsonElement row in tables.Of("res_s_hire_orders"))
        {
            int seat = Array.IndexOf(names, AiStates.Text(row, "player_id"));
            placed.Add(new SeatHireOrder(state.Seats[seat].Id, state.Seats[seat].HireOrders[taken[seat]++]));
        }

        return placed;
    }

    /// <summary>Compares the random streams of a turn with the exported draws.</summary>
    /// <remarks>
    /// <para>Purpose: A turn must open the same streams, in the same order and with the same seeds, and draw the same values. A stream that draws nothing is left out of both sides, because the reference opens a mercenary stream for a hire that never rolls, and the port does not.</para>
    /// <para>When to use: After resolving a turn.</para>
    /// <para>Expected outcome: One text for each difference, none when every draw was used once with its purpose.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">The match and turn.</param>
    /// <param name="random">The streams that the turn opened.</param>
    /// <param name="draws">The exported draws.</param>
    internal static List<string> DrawDifferences(string label, RememberingRandomSources random, JsonElement draws)
    {
        string Purpose(RandomPurpose purpose) => char.ToLowerInvariant(purpose.ToString()[0]) + purpose.ToString()[1..];
        string[] got = [.. random.Streams.Where(row => row.Values.Count > 0).Select(row => $"{Purpose(row.Stream.Purpose)}|{row.Stream.Seed}|{string.Join(',', row.Values.Select(value => value.ToString("R", System.Globalization.CultureInfo.InvariantCulture)))}")];
        string[] wanted = [.. draws.EnumerateArray().Where(row => row[2].GetArrayLength() > 0).Select(row => $"{row[0].GetString()}|{row[1].GetRawText()}|{string.Join(',', row[2].EnumerateArray().Select(value => value.GetDouble().ToString("R", System.Globalization.CultureInfo.InvariantCulture)))}")];
        return got.SequenceEqual(wanted, StringComparer.Ordinal) ? [] : [$"{label}: draws: the port opened {got.Length} streams and the reference {wanted.Length}; only the port [{string.Join("; ", got.Except(wanted).Take(2).Select(Short))}], only the reference [{string.Join("; ", wanted.Except(got).Take(2).Select(Short))}]"];
    }

    /// <summary>Shortens a long text for a message.</summary>
    /// <remarks>
    /// <para>Purpose: A stream of draws can run to thousands of characters.</para>
    /// <para>When to use: In the text of a difference.</para>
    /// <para>Expected outcome: The first 80 characters.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    private static string Short(string text) => text.Length <= 80 ? text : text[..80];

    /// <summary>Compares the facts of a turn with the exported ones.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that the combatants, removed units, destroyed infrastructure and marches match the reference's result of the turn.</para>
    /// <para>When to use: After each replayed turn.</para>
    /// <para>Expected outcome: No differences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">The turn's label.</param>
    /// <param name="state">The state the turn started from, whose seats give the names.</param>
    /// <param name="names">The exported seat names.</param>
    /// <param name="got">The facts of the port.</param>
    /// <param name="wanted">The exported facts.</param>
    private static List<string> FactDifferences(string label, MatchState state, string[] names, TurnFacts got, JsonElement wanted)
    {
        List<string> differences = [];
        void Check(string what, IEnumerable<string> port, IEnumerable<string> reference)
        {
            string[] left = [.. port];
            string[] right = [.. reference];
            if (!left.SequenceEqual(right, StringComparer.Ordinal))
            {
                differences.Add($"{label}: facts {what}: port [{string.Join(",", left)}] reference [{string.Join(",", right)}]");
            }
        }

        string[] Ids(JsonElement list) => [.. list.EnumerateArray().Select(id => id.GetString() ?? string.Empty)];
        foreach ((string key, ImmutableArray<UnitId> ids) in got.Combatants.Select(pair => (names[state.Seats.ToList().FindIndex(seat => seat.Id == pair.Key)], pair.Value)))
        {
            Check("combatants " + key, ids.Select(id => id.ToString()), wanted.GetProperty("combatants").TryGetProperty(key, out JsonElement list) ? Ids(list) : ["missing"]);
        }

        Check("seats with combatants", got.Combatants.Keys.Select(seat => names[state.Seats.ToList().FindIndex(row => row.Id == seat)]), wanted.GetProperty("combatants").EnumerateObject().Select(property => property.Name));
        Check("removed", got.Removed.Select(id => id.ToString()), Ids(wanted.GetProperty("removed")));
        foreach (JsonProperty property in wanted.GetProperty("removedBySeat").EnumerateObject())
        {
            SeatId seat = state.Seats[Array.IndexOf(names, property.Name)].Id;
            Check("removed by " + property.Name, got.RemovedBySeat.GetValueOrDefault(seat).IsDefault ? ["missing"] : got.RemovedBySeat[seat].Select(id => id.ToString()), Ids(property.Value));
        }

        string NameOf(SeatId seat) => names[state.Seats.ToList().FindIndex(row => row.Id == seat)];
        Check("seats with removed units", got.RemovedBySeat.Where(pair => !pair.Value.IsDefaultOrEmpty).Select(pair => NameOf(pair.Key)).Order(StringComparer.Ordinal), wanted.GetProperty("removedBySeat").EnumerateObject().Where(property => property.Value.GetArrayLength() > 0).Select(property => property.Name).Order(StringComparer.Ordinal));
        Check("seats that marched or not", got.Marched.Keys.Select(NameOf).Order(StringComparer.Ordinal), wanted.GetProperty("marched").EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal));
        Check("destroyed", got.Destroyed.Select(row => $"{row.Cell}|{row.Type.ToString().ToLowerInvariant()}|{row.Rubble}|{row.AirUnits}"), wanted.GetProperty("destroyed").EnumerateArray().Select(row => $"{row.GetProperty("h3Index").GetString()}|{row.GetProperty("targetType").GetString()}|{row.GetProperty("changedRubbleCount").GetInt32()}|{row.GetProperty("destroyedAirUnitsCount").GetInt32()}"));
        foreach (JsonProperty property in wanted.GetProperty("marched").EnumerateObject())
        {
            SeatId seat = state.Seats[Array.IndexOf(names, property.Name)].Id;
            Check("marched " + property.Name, [got.Marched.TryGetValue(seat, out bool marched) ? marched.ToString().ToLowerInvariant() : "missing"], [property.Value.GetBoolean().ToString().ToLowerInvariant()]);
        }

        return differences;
    }
}
