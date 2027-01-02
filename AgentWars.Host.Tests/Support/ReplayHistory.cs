using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Start;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Storage.Records;
using AgentWars.Core.Terrain;
using AgentWars.Host.Recording;
using AgentWars.Host.Tests.Sessions.Battles;

namespace AgentWars.Host.Tests.Support;

/// <summary>Writes a match history by hand into a match file, for the playback tests.</summary>
/// <remarks>
/// <para>Purpose: Some histories, such as a seat that loses sight of a battle, cannot be made by the rules, so the frames and events are written directly, in the order the host would write them.</para>
/// <para>When to use: By the playback tests. Seats 1 and 2 fight on <see cref="Hex"/> and seat 3 has a unit on the next hex, so it sees the battle until the unit is gone.</para>
/// <para>Expected outcome: Turn 1, a marker battle of two beats on turn 1 and turn 2, with the sight lines of turn 1.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="map">The map.</param>
internal sealed class ReplayHistory(GameMap map)
{
    /// <summary>The seats of the battle, both people.</summary>
    public static readonly BattleSettings Every = new(AiOnlyBattles.None, null, HumanBattles.Every);

    /// <summary>The battle's hex.</summary>
    public HexCell Hex => BattleScenes.Hex(map);

    /// <summary>A land hex next to the battle's, from which the watching unit sees it.</summary>
    public HexCell Near => HexGrid.Disk(Hex, 1).First(cell => cell != Hex && map.Hexes.TryGetValue(cell, out StrategicHex? row) && row.Terrain != TerrainKind.Water);

    /// <summary>The state before the battle, with seats 1 to 3, of which 2 is a person's or an AI's as the code says.</summary>
    /// <param name="seatCode">H for a person, A for an AI, for the three seats.</param>
    public MatchState Opening(string seatCode = "HHH")
    {
        MatchState dealt = new AgentWars.Host.Sessions.HostedMatch(map, SessionTestHarness.SeatsFor(seatCode), 1, new SeededRandomSources()).State;
        return BattleScenes.ContestedOn(BattleScenes.Contested(map, dealt, Every, 1, 2), Near, 3);
    }

    /// <summary>The state with the marker battle open at beat 1.</summary>
    /// <param name="state">The state before it.</param>
    public MatchState Fighting(MatchState state) =>
        BattleSession.Start(map, state, Hex, new SeededRandomSources()).State ?? throw new InvalidOperationException("The battle did not start.");

    /// <summary>Writes the history and closes the file.</summary>
    /// <param name="folder">Where the file goes.</param>
    /// <param name="watcherLosesSight">Whether seat 3's unit is gone at the battle's second beat.</param>
    /// <param name="seatCode">The seats' kinds.</param>
    /// <param name="leftAtOnce">Whether a party left the battle before its second beat was resolved.</param>
    /// <returns>The file.</returns>
    public async Task<string> WriteAsync(string folder, bool watcherLosesSight = false, string seatCode = "HHH", bool leftAtOnce = false)
    {
        MatchState turn1 = Opening(seatCode);
        MatchState beat1 = Fighting(turn1);
        Battle battle = beat1.Battle!;
        MatchState beat2 = beat1 with { Battle = battle with { Beat = 2 } };
        if (watcherLosesSight)
        {
            beat2 = beat2 with { Units = [.. beat2.Units.Where(unit => unit.Owner != Owner.Of(new SeatId(3)))] };
        }

        // The map after the battle lost the units of seat 2 on the hex, and the next turn starts from it.
        MatchState after = turn1 with { Units = [.. turn1.Units.Where(unit => !(unit.Owner == Owner.Of(new SeatId(2)) && unit.Cell == Hex))] };
        var first = new StepKey(1, battle.Id, 1);
        var second = new StepKey(1, battle.Id, 2);
        MatchDatabase database = await MatchDatabase.CreateAsync(folder, map, TestContext.Current.CancellationToken);
        database.Append(new MatchStep(turn1, [], true));
        database.Append(new MatchStep(beat1, [new MatchRecord(first, RecordTypes.BattleStarted, null, new BattleStartedFacts(battle.Id, battle.Hex, battle.Parties))], true));
        database.Append(new MatchStep(beat2, [new MatchRecord(first, RecordTypes.TacticalResolution, null, new BeatPlayback())], true));
        MatchRecord ended = new(second, RecordTypes.BattleEnded, null, new BattleEndedFacts(battle.Id, leftAtOnce ? null : BattleEndReason.Idle, []));
        database.Append(new MatchStep(after, leftAtOnce ? [ended] : [new MatchRecord(second, RecordTypes.TacticalResolution, null, new BeatPlayback()), ended], true));
        database.Append(new MatchStep(after with { TurnNumber = 2 },
            [new MatchRecord(new StepKey(1, null, 0), RecordTypes.SightCues, null, new SightCuesFacts([new Core.Recordings.SightBeam(new SeatId(1), Hex, Near, true)]))], true));
        await database.DisposeAsync();
        return database.FilePath;
    }
}

/// <summary>A store that reads a closed match file and counts the frames it gives, for tests of the sight record.</summary>
/// <remarks>
/// <para>Purpose: Lets a test fill the record from a file and count what was read.</para>
/// <para>When to use: In tests of the playback.</para>
/// <para>Expected outcome: Reads work and writes are ignored.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="path">The file.</param>
internal sealed class FileReadStore(string path) : IMatchStore
{
    /// <summary>How many reads were asked for.</summary>
    public int Reads { get; private set; }

    /// <inheritdoc />
    public Task<T> ReadRecordsAsync<T>(Func<MatchRecordReader, T> read, CancellationToken cancellationToken)
    {
        Reads++;
        using MatchRecordReader reader = MatchRecordReader.Open(path);
        return Task.FromResult(read(reader));
    }

    /// <inheritdoc />
    public void Store(MatchState state)
    {
    }

    /// <inheritdoc />
    public void Append(MatchStep recorded)
    {
    }

    /// <inheritdoc />
    public Task WaitForRoomAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
