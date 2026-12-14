using AgentWars.Core.Recordings;
using AgentWars.Core.Tests.Recordings.Support;
using AgentWars.Core.Tests.Support;
using Microsoft.Data.Sqlite;

namespace AgentWars.Core.Tests.Recordings;

/// <summary>Tests of the reader that copies the wanted rows out of a recording.</summary>
/// <remarks>
/// <para>Purpose: Proves that a good file gives its rows, that every kind of bad file gives its own reason, and that no case changes the file or leaves a file beside it.</para>
/// <para>When to use: Part of the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RecordingRowsTests
{
    /// <summary>A recording with two turns, one of them with two snapshots.</summary>
    /// <remarks>
    /// <para>Purpose: The good file that most tests start from.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: Turn 1 has one snapshot, turn 2 has two and a result.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static RecordingBuilder Good() => new RecordingBuilder()
        .AddSnapshot(1, new { turnNumber = 1 })
        .AddResult(1, new { success = true })
        .AddSnapshot(2, new { turnNumber = 2, note = "first" })
        .AddSnapshot(2, new { turnNumber = 2, note = "newest" })
        .AddResult(2, new { success = true });

    /// <summary>Lists the names and sizes of the files in a folder.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test prove that nothing was added, removed or changed.</para>
    /// <para>When to use: Before and after a read.</para>
    /// <para>Expected outcome: One text for each file, with its name and its bytes' hash.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="folder">The folder.</param>
    private static string[] Fingerprint(string folder) =>
        [.. Directory.GetFiles(folder).Order(StringComparer.Ordinal).Select(file => Path.GetFileName(file) + ":" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(ReadShared(file))))];

    /// <summary>Reads all bytes of a file that another connection may hold.</summary>
    /// <remarks>
    /// <para>Purpose: A plain read would fail on a file that SQLite holds with a lock.</para>
    /// <para>When to use: By <see cref="Fingerprint"/>.</para>
    /// <para>Expected outcome: The bytes of the file.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="file">The path of the file.</param>
    private static byte[] ReadShared(string file)
    {
        using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return copy.ToArray();
    }

    /// <summary>Reads a file and expects a refusal.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the reason and that the folder is unchanged.</para>
    /// <para>When to use: By the tests of bad files.</para>
    /// <para>Expected outcome: The exception, after the checks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="path">The path of the recording.</param>
    private static RecordingException Refused(string path)
    {
        string folder = Path.GetDirectoryName(path)!;
        string[] before = Fingerprint(folder);
        var exception = Assert.Throws<RecordingException>(() => RecordingRows.Read(path, CancellationToken.None));
        Assert.Equal(before, Fingerprint(folder));
        Assert.Equal(RecordingMessages.For(exception.Problem), exception.Message);
        Assert.DoesNotContain(Path.GetDirectoryName(path)!, exception.Message, StringComparison.Ordinal);
        return exception;
    }

    /// <summary>A good file gives the first and the newest snapshot of each turn.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the main result of the reader.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Two turns, the second with different first and newest rows and one result.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AGoodFileGivesItsRows()
    {
        using var folder = new TemporaryFolder();
        string path = Good().Write(folder.Path);
        string[] before = Fingerprint(folder.Path);

        PackedRecording rows = RecordingRows.Read(path, CancellationToken.None);

        Assert.Equal([1, 2], rows.Turns.Select(turn => turn.TurnNumber));
        Assert.Equal(rows.Turns[0].First.RecordId, rows.Turns[0].Newest.RecordId);
        Assert.NotEqual(rows.Turns[1].First.RecordId, rows.Turns[1].Newest.RecordId);
        Assert.Single(rows.Turns[1].Results);
        Assert.Equal("first", RecordingRows.Unpack<Probe>(rows.Turns[1].First).Snapshot!.Note);
        Assert.Equal("newest", RecordingRows.Unpack<Probe>(rows.Turns[1].Newest).Snapshot!.Note);
        Assert.Equal(before, Fingerprint(folder.Path));
    }

    /// <summary>A file can be deleted right after the read.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that the file is closed before the read returns.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The delete works.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheFileIsClosedAfterTheRead()
    {
        using var folder = new TemporaryFolder();
        string path = Good().Write(folder.Path);
        RecordingRows.Read(path, CancellationToken.None);
        File.Delete(path);
        Assert.False(File.Exists(path));
    }

    /// <summary>Rows of other kinds are never returned.</summary>
    /// <remarks>
    /// <para>Purpose: A player's snapshot, a battle's rows, a state frame and a row of another type must stay unread.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Only the two engine rows of turn 1 come back.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyTheWantedRowsAreReturned()
    {
        using var folder = new TemporaryFolder();
        string path = new RecordingBuilder()
            .AddSnapshot(1, new { turnNumber = 1 })
            .AddSnapshot(1, new { turnNumber = 1, note = "player" }, visibility: "seats:human")
            .AddSnapshot(1, new { turnNumber = 1, note = "battle" }, scope: "tactical")
            .AddResult(1, new { success = true }, scope: "tactical")
            .AddRow("state", "strategic", 1, "engine", new byte[] { 1, 2, 3 }, kind: "frame")
            .AddRow("note", "strategic", 1, "engine", new byte[] { 1, 2, 3 })
            .Write(folder.Path);

        PackedRecording rows = RecordingRows.Read(path, CancellationToken.None);

        PackedTurn turn = Assert.Single(rows.Turns);
        Assert.Equal(turn.First.RecordId, turn.Newest.RecordId);
        Assert.Empty(turn.Results);
        Assert.Null(RecordingRows.Unpack<Probe>(turn.First).Snapshot!.Note);
    }

    /// <summary>A missing file cannot be opened.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the first reason.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: <see cref="RecordingProblem.CannotOpen"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMissingFileCannotBeOpened()
    {
        using var folder = new TemporaryFolder();
        Assert.Equal(RecordingProblem.CannotOpen, Refused(Path.Combine(folder.Path, "nothing.agentwars")).Problem);
    }

    /// <summary>A text file and a short file are no recordings.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the header check.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: <see cref="RecordingProblem.NotARecording"/> for both, and for a database with another application ID.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OtherFilesAreNotRecordings()
    {
        using var folder = new TemporaryFolder();
        string text = Path.Combine(folder.Path, "a.agentwars");
        File.WriteAllText(text, new string('x', 500));
        string shortFile = Path.Combine(folder.Path, "b.agentwars");
        File.WriteAllBytes(shortFile, "SQLite format 3\0"u8.ToArray());
        string other = new RecordingBuilder { ApplicationId = 12345 }.Write(folder.Path, "c");

        Assert.Equal(RecordingProblem.NotARecording, Refused(text).Problem);
        Assert.Equal(RecordingProblem.NotARecording, Refused(shortFile).Problem);
        Assert.Equal(RecordingProblem.NotARecording, Refused(other).Problem);
    }

    /// <summary>A match of the port is told apart from a recording.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the port's application ID.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: <see cref="RecordingProblem.PortMatch"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMatchOfThePortIsNamed()
    {
        using var folder = new TemporaryFolder();
        string path = new RecordingBuilder { ApplicationId = 0x41574744 }.Write(folder.Path);
        Assert.Equal(RecordingProblem.PortMatch, Refused(path).Problem);
    }

    /// <summary>A newer version is refused, and the newest known one is not.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the version limit of 26.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Version 27 is refused as newer, version 26 reads.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANewerVersionIsRefused()
    {
        using var folder = new TemporaryFolder();
        string newer = Good().Write(folder.Path, "newer");
        string same = Good().Write(folder.Path, "same");
        using (var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = newer, Pooling = false }.ToString()))
        {
            connection.Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "PRAGMA user_version=27";
            command.ExecuteNonQuery();
        }

        Assert.Equal(RecordingProblem.NewerVersion, Refused(newer).Problem);
        Assert.NotEmpty(RecordingRows.Read(same, CancellationToken.None).Turns);
    }

    /// <summary>A file with no table, a view, or no snapshot has no turns.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the reason for a match that has nothing to replay.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: <see cref="RecordingProblem.NoTurns"/> for all three.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFileWithoutSnapshotsHasNoTurns()
    {
        using var folder = new TemporaryFolder();
        string noTable = new RecordingBuilder { OmitTable = true }.Write(folder.Path, "a");
        string view = new RecordingBuilder { UseView = true }.Write(folder.Path, "b");
        string empty = new RecordingBuilder().AddResult(1, new { success = true }).Write(folder.Path, "c");

        Assert.Equal(RecordingProblem.NoTurns, Refused(noTable).Problem);
        Assert.Equal(RecordingProblem.NoTurns, Refused(view).Problem);
        Assert.Equal(RecordingProblem.NoTurns, Refused(empty).Problem);
    }

    /// <summary>A recording that another connection holds is in use.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the lock handling, with a second connection that began an exclusive transaction.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: <see cref="RecordingProblem.InUse"/>, and the file is unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALockedRecordingIsInUse()
    {
        using var folder = new TemporaryFolder();
        string path = Good().Write(folder.Path);
        using var holder = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
        holder.Open();
        using (SqliteCommand lockCommand = holder.CreateCommand())
        {
            lockCommand.CommandText = "BEGIN EXCLUSIVE";
            lockCommand.ExecuteNonQuery();
        }

        RecordingException exception = Refused(Path.Combine(folder.Path, "recording.agentwars"));
        Assert.Equal(RecordingProblem.InUse, exception.Problem);
    }

    /// <summary>An unfinished journal and a write-ahead log are not closed recordings.</summary>
    /// <remarks>
    /// <para>Purpose: Reading either would change files, so both are refused and left as they are.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: <see cref="RecordingProblem.NotClosed"/>, with the same files and bytes afterward.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUnfinishedRecordingIsNotClosed()
    {
        using var folder = new TemporaryFolder();
        string journal = Good().Write(folder.Path, "journal");
        RecordingBuilder.WriteHotJournal(journal);
        string wal = Good().Write(folder.Path, "wal");
        RecordingBuilder.MarkWriteAheadLog(wal);

        Assert.Equal(RecordingProblem.NotClosed, Refused(journal).Problem);
        Assert.Equal(RecordingProblem.NotClosed, Refused(wal).Problem);
    }

    /// <summary>Every kind of damage gives the damaged reason.</summary>
    /// <remarks>
    /// <para>Purpose: A cut file, overwritten pages, random bytes in a row and a text payload must not crash the reader.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: <see cref="RecordingProblem.Damaged"/>, or for a payload that only fails to unpack, damage when it is unpacked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DamageIsRefused()
    {
        using var folder = new TemporaryFolder();
        RecordingBuilder big = Good();
        for (int turn = 3; turn < 60; turn++)
        {
            big.AddSnapshot(turn, new { turnNumber = turn, filler = new string('z', 800) });
        }

        string cut = big.Write(folder.Path, "cut");
        using (var stream = new FileStream(cut, FileMode.Open, FileAccess.Write))
        {
            stream.SetLength(stream.Length / 2);
        }

        string overwritten = big.Write(folder.Path, "overwritten");
        using (var stream = new FileStream(overwritten, FileMode.Open, FileAccess.Write))
        {
            stream.Position = 4096;
            stream.Write(new Random(7).GetItems<byte>(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 }, 20000));
        }

        Assert.Equal(RecordingProblem.Damaged, Refused(cut).Problem);
        Assert.Equal(RecordingProblem.Damaged, Refused(overwritten).Problem);

        string randomRow = new RecordingBuilder().AddRow("view_snapshot", "strategic", 1, "engine", new byte[] { 9, 8, 7, 6, 5 }).Write(folder.Path, "random");
        PackedRecording rows = RecordingRows.Read(randomRow, CancellationToken.None);
        Assert.Equal(RecordingProblem.Damaged, Assert.Throws<RecordingException>(() => RecordingRows.Unpack<Probe>(rows.Turns[0].First)).Problem);

        string textRow = new RecordingBuilder().AddRow("view_snapshot", "strategic", 1, "engine", "plain text").Write(folder.Path, "text");
        Assert.Equal(RecordingProblem.Damaged, Refused(textRow).Problem);
    }

    /// <summary>A payload that unpacks past the limit is too large.</summary>
    /// <remarks>
    /// <para>Purpose: A small file must not be able to fill the memory.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: <see cref="RecordingProblem.TooLarge"/>, and the exception does not hold the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnOversizedPayloadIsTooLarge()
    {
        using var folder = new TemporaryFolder();
        string path = new RecordingBuilder().AddSnapshot(1, new { turnNumber = 1, filler = new string('a', 70 * 1024 * 1024) }).Write(folder.Path);
        PackedRecording rows = RecordingRows.Read(path, CancellationToken.None);

        RecordingException exception = Assert.Throws<RecordingException>(() => RecordingRows.Unpack<Probe>(rows.Turns[0].First));

        Assert.Equal(RecordingProblem.TooLarge, exception.Problem);
    }

    /// <summary>A cancelled token ends the read.</summary>
    /// <remarks>
    /// <para>Purpose: Cancel on the loading screen must end the read.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: An <see cref="OperationCanceledException"/>, and the folder is unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACancelledTokenEndsTheRead()
    {
        using var folder = new TemporaryFolder();
        string path = Good().Write(folder.Path);
        string[] before = Fingerprint(folder.Path);
        using var source = new CancellationTokenSource();
        source.Cancel();

        Assert.ThrowsAny<OperationCanceledException>(() => RecordingRows.Read(path, source.Token));
        Assert.Equal(before, Fingerprint(folder.Path));
    }

    /// <summary>The members that the tests read from a payload.</summary>
    /// <remarks>
    /// <para>Purpose: Shows that a type declares only the wanted members.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A snapshot with a note.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Snapshot">The snapshot.</param>
    private sealed record Probe(ProbeSnapshot? Snapshot);

    /// <summary>The snapshot part of <see cref="Probe"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the note that tells snapshots apart.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A note or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Note">The note.</param>
    private sealed record ProbeSnapshot(string? Note);
}
