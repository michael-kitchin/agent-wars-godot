using System.Text.Json;
using AgentWars.Core.Battles;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using Microsoft.Data.Sqlite;

namespace AgentWars.Core.Tests.Storage;

/// <summary>Tests the facts that a load needs, and the refusals around them.</summary>
/// <remarks>
/// <para>Purpose: Proves that the side codes, commanders, tallies, battle notes, memory rows, destroyed parents and waiting battles come back, that the readers keep strategic and tactical rows apart, and that none of them reaches a view.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StoredLoadFactsTests
{
    /// <summary>An AI seat with the code of a human comes back with it, and its next unit takes that code.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that changed hands keeps its first code, so unit IDs and messages stay valid.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The code is <c>h2</c>, and so is the code of the next unit's ID.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void StoredCodeIsReadBackAndNumbersTheNextUnit()
    {
        GameMap map = StoredStates.Map("caribbean");
        MatchState read = StoredStates.RoundTrip(map, StoredLoadStates.BattleFacts());
        MatchSeat seat = read.Seats[1];
        Assert.Equal(SeatKind.Ai, seat.Kind);
        Assert.Equal("h2", seat.Code.ToString());
        Assert.StartsWith("h2", seat.NextUnit(UnitType.Infantry).Id.ToString(), StringComparison.Ordinal);
    }

    /// <summary>The think time is stored in whole milliseconds, rounded down.</summary>
    /// <remarks>
    /// <para>Purpose: The column holds milliseconds, so a fraction is dropped.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 4,321.9 milliseconds come back as 4,321.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThinkTimeIsRoundedDownToWholeMilliseconds()
    {
        GameMap map = StoredStates.Map("caribbean");
        MatchState state = StoredLoadStates.BattleFacts().WithSeat(new SeatId(2), seat => seat with { Tally = new CommanderTally(0.25, 3, TimeSpan.FromMilliseconds(4321.9)) });
        CommanderTally tally = StoredStates.RoundTrip(map, state).Seats[1].Tally;
        Assert.Equal(TimeSpan.FromMilliseconds(4321), tally.ThinkTime);
        Assert.Equal(0.25, tally.CostUsd);
        Assert.Equal(3, tally.Consultations);
    }

    /// <summary>Strategic and tactical rows stay apart, and each beat comes back whole.</summary>
    /// <remarks>
    /// <para>Purpose: A beat with an entry and a note, one with only an entry, one with only a note and one whose strategy differs from the note's share rows in the notes table.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Every list equals what was written, and the strategic notes hold no battle row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BeatsAndLossesComeBackAndStrategicReadersLeaveBattleRowsOut()
    {
        GameMap map = StoredStates.Map("caribbean");
        MatchState state = StoredLoadStates.BattleFacts();
        MatchState read = StoredStates.RoundTrip(map, state);
        MatchSeat written = state.Seats[1];
        MatchSeat back = read.Seats[1];
        Assert.Equal(written.Memory.BattleBeats, back.Memory.BattleBeats);
        Assert.Equal(written.Memory.BattleLosses, back.Memory.BattleLosses);
        Assert.Equal(written.Memory.TurnNotes, back.Memory.TurnNotes);
        Assert.Equal(written.Memory.Broadcasts, back.Memory.Broadcasts);
        Assert.Equal(written.BattleNotes.Length, back.BattleNotes.Length);
        Assert.Null(StateWalker.FirstDifference(written.BattleNotes, back.BattleNotes));
        Assert.Contains(back.Memory.BattleBeats, entry => entry.Beat == 5 && entry.Strategy == "Left.");
        Assert.Contains(back.BattleNotes, note => note.Beat == 5 && note.StrategyText == "Right.");
        Assert.Contains(back.Memory.BattleBeats, entry => entry.Beat == 2 && entry.Strategy is null);
        Assert.Contains(back.BattleNotes, note => note.Beat == 4);
        Assert.DoesNotContain(back.Memory.BattleBeats, entry => entry.Beat == 4);
    }

    /// <summary>A battle note of a battle that is no longer open is not read.</summary>
    /// <remarks>
    /// <para>Purpose: Notes belong to the open battle only.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: With no battle in the state, no seat has a note on the way back.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NotesAreNotReadWithoutAnOpenBattle()
    {
        GameMap map = StoredStates.Map("caribbean");
        MatchState state = StoredLoadStates.BattleFacts() with { Battle = null };
        MatchState read = StoredStates.RoundTrip(map, state);
        Assert.All(read.Seats, seat => Assert.Empty(seat.BattleNotes));
        Assert.Equal(state.Seats[1].Memory.BattleBeats, read.Seats[1].Memory.BattleBeats);
    }

    /// <summary>A battle message and a strategic message come back with their battle and beat.</summary>
    /// <remarks>
    /// <para>Purpose: The table's scope, battle and beat columns carry <see cref="Diplomacy.SideMessage.Battle"/> and its beat.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The message from beat 3 keeps the real battle ID, and the strategic one has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BattleMessagesKeepTheirBattleAndBeat()
    {
        GameMap map = StoredStates.Map("caribbean");
        MatchState state = StoredLoadStates.BattleFacts();
        MatchState read = StoredStates.RoundTrip(map, state);
        Assert.Equal(state.Diplomacy.Messages, read.Diplomacy.Messages);
        Assert.Contains(read.Diplomacy.Messages, message => message.Beat == 3 && message.Battle == state.Battle!.Id && message.Battle?.Value.Contains('-', StringComparison.Ordinal) == true);
        Assert.Contains(read.Diplomacy.Messages, message => message.Battle is null && message.Beat == 0);
    }

    /// <summary>The destroyed parents and the waiting battles come back.</summary>
    /// <remarks>
    /// <para>Purpose: The battle's JSON holds the whole units, and a config group the waiting hexes in order.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Both lists equal what was written.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DestroyedParentsAndChosenBattlesComeBack()
    {
        GameMap map = StoredStates.Map("caribbean");
        MatchState state = StoredLoadStates.BattleFacts();
        MatchState read = StoredStates.RoundTrip(map, state);
        Assert.Equal(2, read.Battle!.DestroyedParents.Length);
        Assert.Null(StateWalker.FirstDifference(state.Battle!.DestroyedParents, read.Battle.DestroyedParents));
        Assert.Equal(state.ChosenBattles, read.ChosenBattles);
        Assert.Equal(2, read.ChosenBattles.Length);
    }

    /// <summary>A missing, wrong or repeated code, and a former player on a human seat, are refused.</summary>
    /// <remarks>
    /// <para>Purpose: The file is the only source of the codes, so a bad one must not be repaired.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Each damaged file throws <see cref="MatchStorageException"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="damage">The statement that damages the file.</param>
    [Theory]
    [InlineData("UPDATE seats SET side_code = '' WHERE seat_order = 1")]
    [InlineData("UPDATE seats SET side_code = 'x1' WHERE seat_order = 1")]
    [InlineData("UPDATE seats SET side_code = 'h7' WHERE seat_order = 1")]
    [InlineData("UPDATE seats SET side_code = 'a1' WHERE seat_order = 1")]
    [InlineData("UPDATE seats SET was_human = 1 WHERE seat_order = 1")]
    public void DamagedCodesAreRefused(string damage)
    {
        GameMap map = StoredStates.Map("caribbean");
        MatchState state = StoredLoadStates.BattleFacts().WithSeat(new SeatId(2), seat => seat with { Code = new SideCode(SeatKind.Ai, 1) });
        using var folder = new TemporaryFolder();
        string path;
        using (MatchFile file = MatchFile.Create(folder.Path, TimeProvider.System))
        {
            path = file.FilePath;
            MatchTables.Initialize(file, map);
            MatchTables.Replace(file, map, state);
        }

        using (var connection = new SqliteConnection($"Data Source={path};Pooling=False"))
        {
            connection.Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = damage;
            command.ExecuteNonQuery();
        }

        Assert.Throws<MatchStorageException>(() => MatchStateReader.Read(path, map));
    }

    /// <summary>Neither view holds a model, a note or a former nickname.</summary>
    /// <remarks>
    /// <para>Purpose: The host-only facts stay out of every view.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The JSON of the view of seat 1 and of the all-sides view holds none of the private texts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoViewHoldsAModelANoteOrAFormerNickname()
    {
        GameMap map = StoredStates.Map("caribbean");
        MatchState state = StoredLoadStates.BattleFacts();
        string[] views =
        [
            JsonSerializer.Serialize(MatchViewProjection.For(map, state, new SeatId(1)), ViewJson.Options),
            JsonSerializer.Serialize(AllSidesView.For(map, state), ViewJson.Options),
        ];
        foreach (string json in views)
        {
            Assert.DoesNotContain("openai/gpt-test", json, StringComparison.Ordinal);
            Assert.DoesNotContain("A note with no entry.", json, StringComparison.Ordinal);
            Assert.DoesNotContain("Lovelace", json, StringComparison.Ordinal);
            Assert.DoesNotContain("1.2345", json, StringComparison.Ordinal);
        }
    }
}
