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

    /// <summary>The beats that the reference refused after its fire because a boarding no longer held, and that the port plays.</summary>
    /// <remarks>
    /// <para>Purpose: The reference refused the whole beat when the beat's own fire destroyed a boarding's carrier or unit, which told the player part of the dice. The port drops the boarding and plays the beat. Each key is a battle and the beat it was on, and the list is checked both ways.</para>
    /// <para>When to use: By <see cref="EveryHumanBeatEndsAsTheReferenceDid"/>.</para>
    /// <para>Expected outcome: The four beats the reference's export holds with that refusal text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal static readonly string[] BoardingsDroppedAfterTheFire =
    [
        "tb-81b2fffffffffff-1700000000083 beat 1",
        "tb-831e86fffffffff-1700000000120 beat 1",
        "tb-82445ffffffffff-1700000000160 beat 2",
        "tb-833969fffffffff-1700000000225 beat 1",
    ];

    /// <summary>Compares each human beat with the reference's.</summary>
    /// <remarks>
    /// <para>Purpose: The refusal text with the combat draws made before it, or the dice, the combat draws, the melee losses and the surviving sub-units with their cells.</para>
    /// <para>When to use: Always.</para>
    /// <para>Expected outcome: No difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryHumanBeatEndsAsTheReferenceDid()
    {
        int compared = 0;
        int refused = 0;
        List<string> droppedAfterTheFire = [];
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
            double[] referenceCombat = [.. answer.GetProperty("draws").EnumerateArray().Where(stream => stream.GetProperty("purpose").GetString() == "combat").SelectMany(stream => stream.GetProperty("draws").EnumerateArray().Select(value => value.GetDouble()))];
            string key = $"{battle.Id} beat {battle.Beat}";
            bool playedInstead = BoardingsDroppedAfterTheFire.Contains(key);
            if (failure is not null)
            {
                refused++;
            }

            if (playedInstead)
            {
                droppedAfterTheFire.Add(key);
                if (failure is null || !failure.StartsWith("Embark units not found on tactical snapshot", StringComparison.Ordinal))
                {
                    differences.Add($"{key}: listed as a boarding dropped after the fire, but the reference's answer is '{failure}'");
                }

                if (attempt.Failure is not null || attempt.Result is null)
                {
                    differences.Add($"{key}: the beat should be played, and was refused with '{attempt.Failure}'");
                }
                else if (!random.Drawn(RandomPurpose.Combat).Take(referenceCombat.Length).SequenceEqual(referenceCombat) || random.Drawn(RandomPurpose.Combat).Count < referenceCombat.Length)
                {
                    differences.Add($"{key}: the combat draws before the reference's refusal differ");
                }

                continue;
            }

            if (failure is not null || attempt.Failure is not null)
            {
                if (failure != attempt.Failure)
                {
                    differences.Add($"{key}: wanted refusal '{failure}', got '{attempt.Failure}'");
                }

                if (!referenceCombat.SequenceEqual(random.Drawn(RandomPurpose.Combat)))
                {
                    differences.Add($"{key}: a refused beat drew {random.Drawn(RandomPurpose.Combat).Count} combat numbers, where the reference drew {referenceCombat.Length}");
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
        Assert.Equal(BoardingsDroppedAfterTheFire.Order(StringComparer.Ordinal), droppedAfterTheFire.Order(StringComparer.Ordinal));
        Assert.Equal(150, compared);
        Assert.Equal(ExportedBeatOrders.FerriesLostByElectron.AsEnumerable(), changes.Order(StringComparer.Ordinal));
        Assert.True(differences.Count == 0, $"{differences.Count} of {compared} beats differ. First: {string.Join(" | ", differences.Take(6))}");
    }
}
