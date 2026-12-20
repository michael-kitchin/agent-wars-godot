using System.Text.Json;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.Orders;
using AgentWars.Core.Memories;
using AgentWars.Core.Seats;
using AgentWars.Core.Units;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Battles.Beats;

/// <summary>Plays every exported beat of a battle with a human party through the seat-list entry.</summary>
/// <remarks>
/// <para>Purpose: Proves the whole path, from the raw orders to the refusal, the dice, the draws, the losses and the sub-units after the beat, equals the reference's.</para>
/// <para>When to use: Whenever the beat, the marches, the sweep or the draft check changes.</para>
/// <para>Expected outcome: Every case matches.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedBeatTests
{
    /// <summary>Puts the hold fire orders and the spared sides of the export into a state.</summary>
    /// <remarks>
    /// <para>Purpose: The sweep reads both from the match, so the state must hold what the reference's database held.</para>
    /// <para>When to use: After the state of an exported case is built.</para>
    /// <para>Expected outcome: The state with the orders and memories.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="before">The exported facts before the beat.</param>
    /// <param name="opening">The opening state, for the seats.</param>
    /// <param name="names">The seat names of the export.</param>
    internal static MatchState WithStanding(MatchState state, JsonElement before, MatchState opening, string[] names)
    {
        foreach (JsonElement row in before.GetProperty("standing").EnumerateArray())
        {
            UnitId id = CombatStates.Id(row[0]);
            if (row[1].GetString() != "hold_fire")
            {
                continue;
            }

            // A parent whose row is gone keeps its standing order in the reference, and its sub-units still hold fire in the battle.
            MatchUnit? unit = state.Units.FirstOrDefault(candidate => candidate.Id == id);
            SubUnit? fighting = state.Battle?.SubUnits.FirstOrDefault(candidate => candidate.Parent == id);
            if (unit is not null)
            {
                state = state with { StandingOrders = state.StandingOrders.SetItem(id, NewUnitOrders.HoldFire(id, unit.Owner, unit.Cell, 0)) };
            }
            else if (fighting is not null && state.Battle is { } battle)
            {
                state = state with { StandingOrders = state.StandingOrders.SetItem(id, NewUnitOrders.HoldFire(id, fighting.Owner, battle.Hex, 0)) };
            }
        }

        foreach (JsonElement row in before.GetProperty("spared").EnumerateArray())
        {
            Owner owner = CombatStates.OwnerOf(opening, names, row[0].GetString());
            SparedSide[] spared = [.. row[1].EnumerateArray().Select(name => new SparedSide(CombatStates.OwnerOf(opening, names, name.GetString()).Seat ?? throw new InvalidDataException("No seat"), 0))];
            state = state with { Seats = [.. state.Seats.Select(seat => Owner.Of(seat.Id) == owner ? seat with { Memory = seat.Memory with { SparedSides = [.. spared] } } : seat)] };
        }

        return state;
    }

    /// <summary>Compares the marches of each human beat's playback with the reference's.</summary>
    /// <remarks>
    /// <para>Purpose: Proves each sub-unit that the reference lists as marching has the same start, stop and path in the port's playback.</para>
    /// <para>When to use: Always.</para>
    /// <para>Expected outcome: No difference. The reference lists only sub-units still alive to move, so only those are compared.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThePlaybackMarchesOfEveryHumanBeatEqualTheReferences()
    {
        int compared = 0;
        List<string> differences = [];
        List<string> changes = [];
        foreach (GoldenCase beat in ExportedBattles.Beats())
        {
            JsonElement answer = beat.Answer;
            if (answer.GetProperty("failure").ValueKind != JsonValueKind.Null || answer.GetProperty("battle").GetProperty("leadPartyId").ValueKind != JsonValueKind.Null)
            {
                continue;
            }

            (GameMap map, MatchState opening) = CombatStates.Start(beat.Args[0], (uint)beat.Number(1));
            JsonElement before = answer.GetProperty("before");
            string[] names = [.. before.GetProperty("seats").EnumerateArray().Select(row => row[0].GetString() ?? string.Empty)];
            MatchState state = CombatStates.With(map, opening, before, names, before.GetProperty("control"), before.GetProperty("turn").GetInt32());
            Battle battle = ExportedBattleSnapshots.WithOrigins(ExportedBattleSnapshots.Read(answer.GetProperty("battle"), opening, names), state, answer.GetProperty("battle"), map);
            state = WithStanding(state with { Seed = (uint)beat.Number(1), Battle = battle }, before, opening, names);
            JsonElement orders = answer.GetProperty("orders");
            List<(SeatId Seat, BeatOrders Orders)> plans = [(battle.Parties.Lead.Seat ?? throw new InvalidDataException("No lead seat"), ExportedBeatOrders.Read(orders.GetProperty("human")))];
            if (battle.Parties.Opposing.Seat is { } seat)
            {
                plans.Add((seat, ExportedBeatOrders.AsElectronUsed(battle.Id.ToString(), answer, "opposing", changes)));
            }

            BeatAttempt attempt = BattleBeat.Resolve(map, state, plans, new SeededRandomSources());
            BeatPlayback playback = BeatPlayback.Build(BattleContext.Of(map, state, battle), attempt);
            ILookup<string, PlaybackMarch> got = playback.LeadMoves.Concat(playback.OpposingMoves).ToLookup(row => row.Unit.ToString());
            foreach (IGrouping<string, JsonElement> rows in answer.GetProperty("moves").EnumerateArray().GroupBy(row => row[0].GetString() ?? string.Empty))
            {
                string[] want = [.. rows.Select(row => $"{row[1].GetString()}>{row[2].GetString()} [{string.Join(",", row[3].ValueKind == JsonValueKind.Array ? row[3].EnumerateArray().Select(cell => cell.GetString()) : [])}]")];
                string[] have = [.. got[rows.Key].Select(march => $"{march.From}>{march.To} [{string.Join(",", march.Path ?? [])}]")];
                compared += want.Length;
                if (!want.SequenceEqual(have))
                {
                    differences.Add($"{battle.Id} {rows.Key}: wanted {string.Join(";", want)}, got {string.Join(";", have)}");
                }
            }
        }

        Assert.Equal(1622, compared);
        Assert.Equal(ExportedBeatOrders.FerriesLostByElectron.AsEnumerable(), changes.Order(StringComparer.Ordinal));
        Assert.True(differences.Count == 0, $"{differences.Count} of {compared} marches differ. First: {string.Join(" | ", differences.Take(5))}");
    }

    /// <summary>Compares each human beat with the reference's.</summary>
    /// <remarks>
    /// <para>Purpose: The refusal text with the combat draws made before it and the match it leaves, or the dice, the combat draws, the melee losses and the surviving sub-units with their cells.</para>
    /// <para>When to use: Always.</para>
    /// <para>Expected outcome: No difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryHumanBeatEndsAsTheReferenceDid()
    {
        int compared = 0;
        int refused = 0;
        int changedWhenRefused = 0;
        List<string> differences = [];
        List<string> changes = [];
        foreach (GoldenCase beat in ExportedBattles.Beats())
        {
            JsonElement answer = beat.Answer;
            if (answer.GetProperty("battle").GetProperty("leadPartyId").ValueKind != JsonValueKind.Null)
            {
                continue;
            }

            (GameMap map, MatchState opening) = CombatStates.Start(beat.Args[0], (uint)beat.Number(1));
            JsonElement before = answer.GetProperty("before");
            string[] names = [.. before.GetProperty("seats").EnumerateArray().Select(row => row[0].GetString() ?? string.Empty)];
            MatchState state = CombatStates.With(map, opening, before, names, before.GetProperty("control"), before.GetProperty("turn").GetInt32());
            Battle battle = ExportedBattleSnapshots.WithOrigins(ExportedBattleSnapshots.Read(answer.GetProperty("battle"), opening, names), state, answer.GetProperty("battle"), map);
            state = WithStanding(state with { Seed = (uint)beat.Number(1), Battle = battle }, before, opening, names);
            JsonElement orders = answer.GetProperty("orders");
            List<(SeatId Seat, BeatOrders Orders)> plans = [(battle.Parties.Lead.Seat ?? throw new InvalidDataException("No lead seat"), ExportedBeatOrders.Read(orders.GetProperty("human")))];
            if (battle.Parties.Opposing.Seat is { } seat)
            {
                plans.Add((seat, ExportedBeatOrders.AsElectronUsed(battle.Id.ToString(), answer, "opposing", changes)));
            }

            var random = new RememberingRandomSources(new SeededRandomSources());
            BeatAttempt attempt = BattleBeat.Resolve(map, state, plans, random);
            compared++;
            string? failure = answer.GetProperty("failure").GetString();
            if (failure is not null || attempt.Failure is not null)
            {
                refused++;
                if (failure != attempt.Failure)
                {
                    differences.Add($"{battle.Id}: wanted refusal '{failure}', got '{attempt.Failure}'");
                }

                double[] refusedDraws = [.. answer.GetProperty("draws").EnumerateArray().Where(stream => stream.GetProperty("purpose").GetString() == "combat").SelectMany(stream => stream.GetProperty("draws").EnumerateArray().Select(value => value.GetDouble()))];
                if (!refusedDraws.SequenceEqual(random.Drawn(RandomPurpose.Combat)))
                {
                    differences.Add($"{battle.Id}: a refused beat drew {random.Drawn(RandomPurpose.Combat).Count} combat numbers, where the reference drew {refusedDraws.Length}");
                }

                if (answer.GetProperty("changedWhenRefused").GetArrayLength() > 0)
                {
                    changedWhenRefused++;
                    if (!RefusedStateDifferences(battle, map, opening, names, answer, state).Any())
                    {
                        differences.Add($"{battle.Id}: the reference changed the match when it refused the beat, and the port was expected to differ from that on purpose, but the match it left equals the reference's");
                    }
                }

                continue;
            }

            BeatResult result = attempt.Result ?? throw new InvalidOperationException("No result");
            string NameOf(Owner owner) => owner == Owner.Neutral ? "neutral" : names[Enumerable.Range(0, names.Length).First(index => CombatStates.OwnerOf(opening, names, names[index]) == owner)];
            string[][] expected = [.. answer.GetProperty("dice").EnumerateArray().Select(list => list.EnumerateArray().Select(ExportedBeatPhaseTests.Text).ToArray())];
            string[][] actual =
            [
                [.. result.Fire.AirDice.Select(roll => ExportedBeatPhaseTests.Text(roll, NameOf))],
                [.. result.Fire.RangedDice.Select(roll => ExportedBeatPhaseTests.Text(roll, NameOf))],
                [.. result.Melee.Dice.Select(roll => ExportedBeatPhaseTests.Text(roll, NameOf))],
            ];
            for (int stage = 0; stage < 3; stage++)
            {
                if (!expected[stage].SequenceEqual(actual[stage]))
                {
                    differences.Add($"{battle.Id} dice {stage}: expected {expected[stage].Length}, got {actual[stage].Length}");
                }
            }

            double[] drawn = [.. answer.GetProperty("draws").EnumerateArray().Where(stream => stream.GetProperty("purpose").GetString() == "combat").SelectMany(stream => stream.GetProperty("draws").EnumerateArray().Select(value => value.GetDouble()))];
            if (!drawn.SequenceEqual(random.Drawn(RandomPurpose.Combat)))
            {
                differences.Add($"{battle.Id} combat draws differ");
            }

            string[] want = [.. answer.GetProperty("after").GetProperty("battle").GetProperty("subUnits").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[4].GetString()}").Order(StringComparer.Ordinal)];
            string[] got = [.. result.Battle.SubUnits.Select(unit => $"{unit.Id}|{unit.Cell}").Order(StringComparer.Ordinal)];
            if (!want.SequenceEqual(got))
            {
                differences.Add($"{battle.Id} sub-units after: want-only {string.Join(",", want.Except(got).Take(3))} got-only {string.Join(",", got.Except(want).Take(3))}");
            }

            if (result.Battle.Beat != answer.GetProperty("after").GetProperty("battle").GetProperty("tacticalTurnNumber").GetInt32())
            {
                differences.Add($"{battle.Id} beat number differs");
            }
        }

        Assert.Equal(13, refused);
        Assert.Equal(3, changedWhenRefused);
        Assert.Equal(150, compared);
        Assert.Equal(ExportedBeatOrders.FerriesLostByElectron.AsEnumerable(), changes.Order(StringComparer.Ordinal));
        Assert.True(differences.Count == 0, $"{differences.Count} of {compared} beats differ. First: {string.Join(" | ", differences.Take(6))}");
    }

    /// <summary>Compares the match that a refused beat leaves with the reference's.</summary>
    /// <remarks>
    /// <para>Purpose: The reference kept the losses, rubble and fortifications of a refused beat's fire, a bug that the port fixes: a refused beat changes nothing. The caller passes the match as it was before the beat, which must differ from the reference's state after in the three listed cases.</para>
    /// <para>When to use: By <see cref="EveryHumanBeatEndsAsTheReferenceDid"/>, for each refusal the reference says changed the match.</para>
    /// <para>Expected outcome: At least one difference for each of those refusals.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle, for the messages.</param>
    /// <param name="map">The map.</param>
    /// <param name="opening">The opening state of the export.</param>
    /// <param name="names">The seat names of the export.</param>
    /// <param name="answer">The reference's answer.</param>
    /// <param name="got">The port's match after the refusal.</param>
    private static IEnumerable<string> RefusedStateDifferences(Battle battle, GameMap map, MatchState opening, string[] names, JsonElement answer, MatchState got)
    {
        JsonElement rows = answer.GetProperty("after").GetProperty("state");
        MatchState wanted = CombatStates.With(map, opening, rows, names, rows.GetProperty("control"), rows.GetProperty("turn").GetInt32());
        static string UnitText(MatchUnit unit) => $"{unit.Id}|{unit.Owner}|{unit.Cell}|{unit.Carrier}";
        (string Part, IEnumerable<string> Want, IEnumerable<string> Have)[] parts =
        [
            ("units", wanted.Units.Select(UnitText), got.Units.Select(UnitText)),
            ("rubble", wanted.Rubble.Select(row => $"{row.Key}|{row.Value}"), got.Rubble.Select(row => $"{row.Key}|{row.Value}")),
            ("fortified", wanted.FortifiedCells.SelectMany(row => row.Value).Select(cell => cell.ToString()), got.FortifiedCells.SelectMany(row => row.Value).Select(cell => cell.ToString())),
        ];
        foreach ((string part, IEnumerable<string> want, IEnumerable<string> have) in parts)
        {
            string[] listed = [.. want.Order(StringComparer.Ordinal)];
            string[] had = [.. have.Order(StringComparer.Ordinal)];
            if (!listed.SequenceEqual(had))
            {
                yield return $"{battle.Id}: the {part} a refused beat leaves differ, wanted only {string.Join(",", listed.Except(had).Take(4))}, got only {string.Join(",", had.Except(listed).Take(4))}";
            }
        }
    }
}
