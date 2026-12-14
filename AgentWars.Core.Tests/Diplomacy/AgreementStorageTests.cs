using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Maps;
using AgentWars.Core.Storage;
using AgentWars.Core.Storage.Tables;
using AgentWars.Core.Tests.Support;
using Microsoft.Data.Sqlite;

namespace AgentWars.Core.Tests.Diplomacy;

/// <summary>Checks the notes about unrecorded entries and the storage of agreements.</summary>
/// <remarks>
/// <para>Purpose: Checks the notes about unrecorded entries and the storage of agreements.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The cases of <c>sideAgreementLimitNotes.test.ts</c>, the storage checks of the store test, and the file round trip.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AgreementStorageTests
{
    /// <summary>The first seat of the tests.</summary>
    /// <remarks>
    /// <para>Purpose: Names a seat once.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId A = new(1);

    /// <summary>The second seat of the tests.</summary>
    /// <remarks>
    /// <para>Purpose: Names a seat once.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Seat 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId B = new(2);

    /// <summary>The third seat of the tests.</summary>
    /// <remarks>
    /// <para>Purpose: Names a seat once.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Seat 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId C = new(3);

    /// <summary>The fourth seat of the tests.</summary>
    /// <remarks>
    /// <para>Purpose: Names a seat once.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Seat 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId D = new(4);

    /// <summary>A written note is read back, and other seats have none.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first case of <c>sideAgreementLimitNotes.test.ts</c>.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The note of the seat equals what was written.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AWrittenNoteIsReadBackAndOtherSeatsHaveNone()
    {
        var note = new AgreementLimitNote(A, 4, [new NotRecordedAgreement(NotRecordedCause.OverLimit, AgreementKind.NonAggression, D, 1)]);

        MatchDiplomacy d = AgreementLimitNotes.Write(MatchDiplomacy.Empty, A, note);

        Assert.Equal(note, AgreementLimitNotes.Of(d, A));
        Assert.Null(AgreementLimitNotes.Of(d, B));
    }

    /// <summary>An empty note or null removes the stored one.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Both ways leave no note for the seat.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AnEmptyNoteOrNullRemovesTheStoredOne()
    {
        var note = new AgreementLimitNote(A, 4, [new NotRecordedAgreement(NotRecordedCause.OverLimit, AgreementKind.NonAggression, D, 1)]);
        foreach (AgreementLimitNote? cleared in new AgreementLimitNote?[] { new AgreementLimitNote(A, 5, []), null })
        {
            MatchDiplomacy d = AgreementLimitNotes.Write(AgreementLimitNotes.Write(MatchDiplomacy.Empty, A, note), A, cleared);
            Assert.Null(AgreementLimitNotes.Of(d, A));
        }

        Assert.Empty(AgreementLimitNotes.Clear(AgreementLimitNotes.Write(MatchDiplomacy.Empty, B, note)).LimitNotes);
    }

    /// <summary>A damaged note, or one with no usable entry, reads as none.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third case through the config group that stores the note.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Each damaged text gives no note, and a good text gives one in the reference's exact form.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ADamagedNoteOrOneWithNoUsableEntryReadsAsNone()
    {
        GameMap map = StoredStates.Map("western_europe");
        MatchState state = DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        var group = new AgreementLimitNoteConfig();
        foreach (string stored in new[] { "not json", "{\"turnNumber\":4}", "{\"turnNumber\":4,\"entries\":[{\"cause\":\"other\"}]}" })
        {
            var values = new Dictionary<string, string>(StringComparer.Ordinal) { ["side_agreement_limit_note_seat1"] = stored };
            Assert.Empty(group.Read(values, map, state).Diplomacy.LimitNotes);
        }

        const string Text = "{\"turnNumber\":2,\"entries\":[{\"cause\":\"kind_unavailable\",\"kind\":\"information_sharing\",\"counterpartSeatId\":\"seat3\",\"cap\":0},{\"cause\":\"over_limit\",\"kind\":\"non_aggression\",\"counterpartSeatId\":\"seat1\",\"cap\":1}]}";
        MatchState read = group.Read(new Dictionary<string, string>(StringComparer.Ordinal) { ["side_agreement_limit_note_seat2"] = Text }, map, state);
        Assert.Equal(Text, Assert.Single(group.Write(map, read)).Value);
        Assert.Equal("side_agreement_limit_note_seat2", Assert.Single(group.Write(map, read)).Key);
    }

    /// <summary>Agreements and notes survive a round trip in the match file.</summary>
    /// <remarks>
    /// <para>Purpose: New: every column of the table holds a value in the sample.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Rows and notes read back equal.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AgreementsAndNotesSurviveARoundTripInTheFile()
    {
        GameMap map = StoredStates.Map("western_europe");
        MatchState state = DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai, SeatKind.Ai) with { Diplomacy = StoredStates.Talk() };

        MatchState read = StoredStates.RoundTrip(map, state);

        Assert.Equal(state.Diplomacy.Agreements.Select(row => row with { Zone = default }), read.Diplomacy.Agreements.Select(row => row with { Zone = default }));
        Assert.Equal<ImmutableArray<HexCell>>(state.Diplomacy.Agreements.Select(row => row.Zone), read.Diplomacy.Agreements.Select(row => row.Zone), (left, right) => left.SequenceEqual(right));
        AgreementLimitNote note = Assert.Single(read.Diplomacy.LimitNotes);
        Assert.Equal(state.Diplomacy.LimitNotes[0].Entries, note.Entries);
    }

    /// <summary>A smaller state written over a larger one leaves nothing of the larger in the file.</summary>
    /// <remarks>
    /// <para>Purpose: The file is replaced whole after each turn, so agreements that closed and notes that were cleared must not come back when the match is read.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No agreement and no note is read after the second write, and the options of the second state are the ones stored.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ASmallerStateWrittenOverALargerOneLeavesNoAgreementOrNote()
    {
        GameMap map = StoredStates.Map("western_europe");
        MatchState talk = DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai, SeatKind.Ai) with { Diplomacy = StoredStates.Talk() };
        MatchState quiet = talk with
        {
            Diplomacy = MatchDiplomacy.Empty,
            Settings = talk.Settings with { Diplomacy = talk.Settings.Diplomacy with { AiMessages = !talk.Settings.Diplomacy.AiMessages } },
        };
        using var folder = new TemporaryFolder();
        string path;
        using (MatchFile file = MatchFile.Create(folder.Path, TimeProvider.System))
        {
            path = file.FilePath;
            MatchTables.Initialize(file, map);
            MatchTables.Replace(file, map, talk);
            MatchTables.Replace(file, map, quiet);
        }

        MatchState read = MatchStateReader.Read(path, map);

        Assert.NotEmpty(talk.Diplomacy.Agreements);
        Assert.NotEmpty(talk.Diplomacy.LimitNotes);
        Assert.Empty(read.Diplomacy.Agreements);
        Assert.Empty(read.Diplomacy.LimitNotes);
        Assert.Equal(quiet.Settings.Diplomacy.AiMessages, read.Settings.Diplomacy.AiMessages);
    }

    /// <summary>A damaged zone in the file reads as empty.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the bad-zone half of the list case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The agreement is still read, with no hexes.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ADamagedZoneInTheFileReadsAsEmpty()
    {
        GameMap map = StoredStates.Map("western_europe");
        MatchState state = DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai, SeatKind.Ai) with { Diplomacy = StoredStates.Talk() };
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
            command.CommandText = "UPDATE side_agreements SET zone_h3_json = 'not json' WHERE agreement_id = 1";
            command.ExecuteNonQuery();
        }

        SideAgreement read = MatchStateReader.Read(path, map).Diplomacy.Agreements.First(row => row.Id == 1);
        Assert.Empty(read.Zone);
        Assert.Equal("Keep out of the pass.", read.Terms);
    }

    /// <summary>The table refuses a self agreement and an end turn before the start.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the checks of the table itself.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Writing such a row fails, so the file cannot hold one.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheTableRefusesASelfAgreementAndAnEndTurnBeforeTheStart()
    {
        GameMap map = StoredStates.Map("western_europe");
        MatchState state = DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        SideAgreement good = new(1, A, B, AgreementKind.NonAggression, 3, 8) { Terms = "x", Status = AgreementStatus.Active, Intent = AgreementIntent.Keep, Reason = "y", UpdatedTurn = 3 };
        foreach (SideAgreement bad in new[] { good with { Counterpart = A }, good with { StartTurn = 5, EndTurn = 4 } })
        {
            using var folder = new TemporaryFolder();
            using MatchFile file = MatchFile.Create(folder.Path, TimeProvider.System);
            MatchTables.Initialize(file, map);
            Assert.ThrowsAny<Exception>(() => MatchTables.Replace(file, map, state with { Diplomacy = MatchDiplomacy.Empty with { Agreements = [bad] } }));
        }
    }

}
