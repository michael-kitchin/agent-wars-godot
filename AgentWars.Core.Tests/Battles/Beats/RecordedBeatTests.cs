using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Start;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Beats;

/// <summary>Tests that every beat of the recorded battles plays as the recorded match played it.</summary>
/// <remarks>
/// <para>Purpose: Starts each recorded battle as the recording placed it, then plays each beat from the recorded sub-units and the stored drafts, and compares the dice, the draws, the casualties, the marches, the sub-units after, the activity and the end reason.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Passes. A difference is a bug of the port and is never accepted.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RecordedBeatTests
{
    /// <summary>Gives the seat of a recorded name.</summary>
    /// <remarks>
    /// <para>Purpose: A recording names its AI seats <c>opponent</c>, <c>opponent2</c> and so on.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: The seat.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for an unknown name.</para>
    /// </remarks>
    /// <param name="name">The recorded name.</param>
    private static SeatId SeatOf(string? name) => new(Array.IndexOf(RecordedStartTests.Names, name) + 1 is var number and > 0 ? number : throw new InvalidDataException("Unknown seat " + name));

    /// <summary>Reads a stored draft.</summary>
    /// <remarks>
    /// <para>Purpose: A stored draft holds marches, ranged attacks, air strikes and the exit flag.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: The draft as orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="draft">The stored draft.</param>
    private static BeatOrders OrdersOf(JsonElement draft)
    {
        HexCell Cell(JsonElement value) => HexCell.Parse(value.GetString() ?? string.Empty);
        SubUnitId Id(JsonElement value) => SubUnitId.TryParse(value.GetString()) ?? throw new InvalidDataException("Bad sub-unit " + value);
        return new BeatOrders(
            [.. draft.GetProperty("moves").EnumerateArray().Select(row => new BeatMove(Id(row[0]), Cell(row[1])))],
            [.. draft.GetProperty("ranged").EnumerateArray().Select(row => new BeatFire(Id(row[0]), Cell(row[1])))],
            [.. draft.GetProperty("strikes").EnumerateArray().Select(row => new BeatStrike(Id(row[0]), Cell(row[1]), Enum.Parse<StrikeTarget>(row[2].GetString() ?? string.Empty, true)))],
            [],
            [],
            [],
            draft.GetProperty("exit").GetBoolean());
    }

    /// <summary>Puts the recorded sub-units of a beat onto the battle.</summary>
    /// <remarks>
    /// <para>Purpose: Each beat starts from the recording's own sub-units, with the origin that the placement gave each one.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: The battle with the recorded sub-units, the recorded beat and the quiet streak so far.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle so far.</param>
    /// <param name="rows">The recorded sub-unit rows.</param>
    /// <param name="beat">The recorded beat number.</param>
    /// <param name="origins">The sub-units as placed, for their origins.</param>
    private static Battle WithRecorded(Battle battle, JsonElement rows, int beat, Dictionary<SubUnitId, SubUnit> origins)
    {
        ImmutableArray<SubUnit> units =
        [
            .. rows.EnumerateArray().Select(row =>
            {
                SubUnitId id = SubUnitId.TryParse(row[0].GetString()) ?? throw new InvalidDataException("Bad sub-unit " + row[0]);
                SubUnit placed = origins[id];
                return placed with
                {
                    Cell = HexCell.Parse(row[4].GetString() ?? string.Empty),
                    EmbarkedOn = row[5].ValueKind == JsonValueKind.Null ? null : SubUnitId.TryParse(row[5].GetString()),
                };
            }),
        ];
        return battle with { SubUnits = units, Beat = beat };
    }

    /// <summary>Plays one recorded battle from its start to its end and compares each beat.</summary>
    /// <remarks>
    /// <para>Purpose: Starts the battle from the recorded state, plays every recorded beat with its drafts and compares the dice, draws, losses, marches and sub-units. At the end it closes the battle and compares the destroyed parents and the units removed.</para>
    /// <para>When to use: By the case above and by the tests that join the battles with the recorded turns.</para>
    /// <para>Expected outcome: The map, the state after the battle closed, or null when the recording has no end, and the number of beats played. Each difference is added to the list.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the battle cannot be placed.</para>
    /// </remarks>
    /// <param name="recorded">The recorded battle.</param>
    /// <param name="differences">The list to add the differences to.</param>
    internal static (GameMap Map, MatchState? Ended, int Beats) Play(RecordedBattle recorded, List<string> differences)
    {
        int beats = 0;
        MatchState? endedState = null;
        JsonElement start = recorded.Result.GetProperty("start");
        (GameMap map, MatchState state) = RecordedStartTests.StateOf(recorded, start);
        BattlePlacement placed = BattleStart.Place(map, state, HexCell.Parse(start.GetProperty("snapshot").GetProperty("enclosingStrategicH3Index").GetString() ?? string.Empty), new BattleId(recorded.BattleId), new SeededRandomSources());
        Battle battle = placed.Battle ?? throw new InvalidOperationException("No battle: " + placed.Failure);
        state = state with { Seed = recorded.Match.GetProperty("seed").GetUInt32(), Settings = state.Settings with { Battles = state.Settings.Battles with { BeatLimit = recorded.Match.GetProperty("aiOnlyBeatLimit").ValueKind == JsonValueKind.Null ? null : recorded.Match.GetProperty("aiOnlyBeatLimit").GetInt32() } } };
        Dictionary<SubUnitId, SubUnit> origins = battle.SubUnits.ToDictionary(unit => unit.Id);
        HashSet<UnitId> opening = [.. state.Units.Select(unit => unit.Id)];
        foreach (JsonElement beat in recorded.Result.GetProperty("beats").EnumerateArray())
        {
            int number = beat.GetProperty("beat").GetInt32();
            JsonElement before = beat.GetProperty("before");
            if (before.TryGetProperty("subUnits", out JsonElement rows))
            {
                battle = WithRecorded(battle, rows, number, origins);
            }

            foreach (JsonElement row in beat.GetProperty("spared").EnumerateArray())
            {
                SeatId seat = SeatOf(row[0].GetString());
                SparedSide[] spared = [.. row[1].EnumerateArray().Select(item => new SparedSide(SeatOf(item[0].GetString()), item[1].GetInt32()))];
                state = state with { Seats = [.. state.Seats.Select(own => own.Id == seat ? own with { Memory = own.Memory with { SparedSides = [.. spared] } } : own)] };
            }

            state = state with { Battle = battle };
            List<(SeatId Seat, BeatOrders Orders)> plans = [.. beat.GetProperty("drafts").EnumerateArray().Select(draft => (SeatOf(draft.GetProperty("seat").GetString()), OrdersOf(draft)))];
            var random = new RememberingRandomSources(new SeededRandomSources());
            BeatAttempt attempt = BattleBeat.Resolve(map, state, plans, random);
            beats++;
            string where = $"{recorded.BattleId} beat {number}";
            if (attempt.Result is not { } result)
            {
                differences.Add($"{where}: refused '{attempt.Failure}'");
                break;
            }

            Compare(differences, where, beat, attempt, result, BattleContext.Of(map, state, battle), random);
            battle = result.Battle;
            state = result.State;
            if (battle.EndReason is not null)
            {
                string recordedReason = recorded.Result.GetProperty("end").GetProperty("reason").GetString() ?? string.Empty;
                string reason = battle.EndReason switch
                {
                    BattleEndReason.Elimination => "elimination",
                    BattleEndReason.BeatLimit => "beat_limit",
                    BattleEndReason.Quiet => "quiet",
                    BattleEndReason.Exit => "exit",
                    BattleEndReason.Mutual => "mutual",
                    BattleEndReason other => other.ToString(),
                };
                if (recordedReason != reason)
                {
                    differences.Add($"{where}: ended as {reason}, recorded {recordedReason}");
                }
            }
        }

        if (state.Battle is not null && recorded.Result.GetProperty("end").ValueKind == JsonValueKind.Object)
        {
            BattleEnd ended = BattleSession.End(map, state with { Battle = battle }, BattleEndMode.TwoParty);
            endedState = ended.State;
            JsonElement end = recorded.Result.GetProperty("end");
            string[] wantDestroyed = [.. end.GetProperty("destroyedParents").EnumerateArray().Select(row => row.GetString() ?? string.Empty).Order(StringComparer.Ordinal)];
            // The recording lists every unit that is gone from the roster when the battle ends. The reference's list of destroyed parents holds only the parents that a battle phase deleted itself, so the air units that were based at a rubbled airport are gone from the roster and are not on that list.
            HashSet<UnitId> remaining = [.. endedState.Units.Select(unit => unit.Id)];
            string[] gotDestroyed = [.. opening.Where(id => !remaining.Contains(id)).Select(id => id.ToString()).Order(StringComparer.Ordinal)];
            string[] unlisted = [.. ended.Destroyed.Select(parent => parent.Id.ToString()).Where(id => !wantDestroyed.Contains(id, StringComparer.Ordinal))];
            if (!wantDestroyed.SequenceEqual(gotDestroyed) || unlisted.Length > 0)
            {
                differences.Add($"{recorded.BattleId} ({end.GetProperty("reason").GetString()}): destroyed parents differ: want {string.Join(",", wantDestroyed)} got {string.Join(",", gotDestroyed)} and listed {string.Join(",", unlisted)} that are not gone");
            }

            HashSet<UnitId> left = [.. ended.State.Units.Select(unit => unit.Id)];
            string[] wantRemoved = [.. (end.GetProperty("state").TryGetProperty("units", out JsonElement changed) ? changed.GetProperty("removed").EnumerateArray() : Enumerable.Empty<JsonElement>()).Select(row => row[0].GetString() ?? string.Empty).Order(StringComparer.Ordinal)];
            string[] gotRemoved = [.. opening.Where(id => !left.Contains(id)).Select(id => id.ToString()).Order(StringComparer.Ordinal)];
            if (!wantRemoved.SequenceEqual(gotRemoved))
            {
                differences.Add($"{recorded.BattleId}: units removed differ: want {string.Join(",", wantRemoved)} got {string.Join(",", gotRemoved)}");
            }
        }
        return (map, endedState, beats);
    }

    /// <summary>Every beat of every recorded battle is played as recorded.</summary>
    /// <remarks>
    /// <para>Purpose: See the type.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: No difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryBeatOfEveryRecordedBattlePlaysAsRecorded()
    {
        int battles = 0;
        int beats = 0;
        List<string> differences = [];
        foreach (RecordedBattle recorded in RecordedBattles.FogOff().Concat(RecordedBattles.FogOn()))
        {
            battles++;
            beats += Play(recorded, differences).Beats;
        }

        Assert.Equal(20, battles);
        Assert.Equal(173, beats);
        Assert.True(differences.Count == 0, $"{differences.Count} differences in {beats} beats of {battles} battles. First: {string.Join(" | ", differences.Take(8))}");
    }

    /// <summary>Compares what a beat did with the recording.</summary>
    /// <remarks>
    /// <para>Purpose: The dice, the draws of both streams, the casualties of each phase, the marches, the sub-units after and the activity.</para>
    /// <para>When to use: By the case of this class.</para>
    /// <para>Expected outcome: Each difference is added to the list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="differences">Where a difference is noted.</param>
    /// <param name="where">The battle and beat.</param>
    /// <param name="beat">The recorded beat.</param>
    /// <param name="attempt">The beat played.</param>
    /// <param name="result">Its result.</param>
    /// <param name="context">The start of the beat.</param>
    /// <param name="random">The draws made.</param>
    private static void Compare(List<string> differences, string where, JsonElement beat, BeatAttempt attempt, BeatResult result, BattleContext context, RememberingRandomSources random)
    {
        string NameOf(Owner owner) => owner.Seat is { } seat ? RecordedStartTests.Names[seat.Number - 1] : "neutral";
        string[][] expected = [.. beat.GetProperty("dice").EnumerateArray().Select(list => list.EnumerateArray().Select(ExportedBeatPhaseTests.Text).ToArray())];
        string[][] actual = [[.. result.Fire.AirDice.Select(roll => ExportedBeatPhaseTests.Text(roll, NameOf))], [.. result.Fire.RangedDice.Select(roll => ExportedBeatPhaseTests.Text(roll, NameOf))], [.. result.Melee.Dice.Select(roll => ExportedBeatPhaseTests.Text(roll, NameOf))]];
        for (int stage = 0; stage < 3; stage++)
        {
            if (!expected[stage].SequenceEqual(actual[stage]))
            {
                differences.Add($"{where}: dice {stage} differ ({expected[stage].Length} recorded, {actual[stage].Length} played)");
            }
        }

        foreach (JsonElement stream in beat.GetProperty("draws").EnumerateArray())
        {
            RandomPurpose purpose = stream.GetProperty("purpose").GetString() == "headOnContact" ? RandomPurpose.HeadOnContact : RandomPurpose.Combat;
            double[] want = [.. stream.GetProperty("values").EnumerateArray().Select(value => value.GetDouble())];
            if (!want.SequenceEqual(random.Drawn(purpose)))
            {
                differences.Add($"{where}: {purpose} draws differ");
            }
        }

        BeatPlayback playback = BeatPlayback.Build(context, attempt);
        string[][] losses = [[.. playback.AirRemoved.Select(unit => LossText(unit, NameOf))], [.. playback.RangedRemoved.Select(unit => LossText(unit, NameOf))], [.. playback.MeleeRemoved.Select(unit => LossText(unit, NameOf))]];
        for (int stage = 0; stage < 3; stage++)
        {
            string[] want = [.. beat.GetProperty("losses")[stage].EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetString()}|{row[2].GetString()}|{row[3].GetString()}")];
            if (!want.SequenceEqual(losses[stage]))
            {
                differences.Add($"{where}: losses {stage} differ");
            }
        }

        string[] wantMoves = [.. beat.GetProperty("moves").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetString()}>{row[2].GetString()}")];
        string[] gotMoves = [.. playback.LeadMoves.Concat(playback.OpposingMoves).Select(march => $"{march.Unit}|{march.From}>{march.To}")];
        if (!wantMoves.Order(StringComparer.Ordinal).SequenceEqual(gotMoves.Order(StringComparer.Ordinal)))
        {
            differences.Add($"{where}: marches differ");
        }

        JsonElement after = beat.GetProperty("after");
        string[] wantUnits = [.. after.GetProperty("subUnits").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[4].GetString()}|{row[5].GetString()}").Order(StringComparer.Ordinal)];
        string[] gotUnits = [.. result.Battle.SubUnits.Select(unit => $"{unit.Id}|{unit.Cell}|{unit.EmbarkedOn}").Order(StringComparer.Ordinal)];
        if (!wantUnits.SequenceEqual(gotUnits))
        {
            differences.Add($"{where}: sub-units after differ");
        }

        if (result.Battle.Beat != after.GetProperty("tacticalTurnNumber").GetInt32())
        {
            differences.Add($"{where}: beat number after differs");
        }

        JsonElement activity = after.GetProperty("lastBeatActivity");
        if (result.Battle.LastBeatActivity is not { } found || found.BeatNumber != activity.GetProperty("beatNumber").GetInt32() || found.LeadShots != activity.GetProperty("leadShots").GetInt32()
            || found.OpposingShots != activity.GetProperty("opposingShots").GetInt32() || found.MeleeFought != activity.GetProperty("meleeFought").GetBoolean())
        {
            differences.Add($"{where}: activity differs");
        }
    }

    /// <summary>Writes a casualty as a recorded loss row.</summary>
    /// <remarks>
    /// <para>Purpose: A loss row names the sub-unit, its owner, its type and its cell.</para>
    /// <para>When to use: By <see cref="Compare"/>.</para>
    /// <para>Expected outcome: The row as text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The sub-unit.</param>
    /// <param name="nameOf">Gives the recorded name of an owner.</param>
    private static string LossText(SubUnit unit, Func<Owner, string> nameOf) => $"{unit.Id}|{nameOf(unit.Owner)}|{unit.Type.ToString().ToLowerInvariant()}|{unit.Cell}";
}
