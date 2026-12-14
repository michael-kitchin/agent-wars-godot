namespace AgentWars.Core.Recordings;

/// <summary>The reasons why an Electron recording cannot be watched.</summary>
/// <remarks>
/// <para>Purpose: Names each refusal so the client can show one sentence and the log can name the reason without the file's path or any of its text.</para>
/// <para>When to use: In <see cref="RecordingException.Problem"/>.</para>
/// <para>Expected outcome: One value for every sentence of <see cref="RecordingMessages"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum RecordingProblem
{
    /// <summary>The file is missing or cannot be read.</summary>
    /// <remarks>
    /// <para>Purpose: Covers a missing file, a refused read and SQLITE_CANTOPEN.</para>
    /// <para>When to use: When the file cannot be opened at all.</para>
    /// <para>Expected outcome: The sentence "The file could not be opened."</para>
    /// </remarks>
    CannotOpen,

    /// <summary>The file is not an Agent Wars recording.</summary>
    /// <remarks>
    /// <para>Purpose: Covers a wrong header and a wrong application ID.</para>
    /// <para>When to use: When the first 100 bytes fail the check.</para>
    /// <para>Expected outcome: The sentence "This file is not an Agent Wars recording."</para>
    /// </remarks>
    NotARecording,

    /// <summary>The file is a match of this program.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a player that a match file of the port is not a recording.</para>
    /// <para>When to use: When the application ID is the port's.</para>
    /// <para>Expected outcome: A sentence that names the difference.</para>
    /// </remarks>
    PortMatch,

    /// <summary>The recording comes from a newer version.</summary>
    /// <remarks>
    /// <para>Purpose: Refuses a format that this reader may misread.</para>
    /// <para>When to use: When the user version is above 26.</para>
    /// <para>Expected outcome: A sentence that says the recording is newer.</para>
    /// </remarks>
    NewerVersion,

    /// <summary>The recording has no recorded turn.</summary>
    /// <remarks>
    /// <para>Purpose: Covers a match that was saved before its first turn, and a file without the history table.</para>
    /// <para>When to use: When no snapshot is found.</para>
    /// <para>Expected outcome: A sentence that says nothing was recorded yet.</para>
    /// </remarks>
    NoTurns,

    /// <summary>Another program holds the file.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the player to close the file elsewhere.</para>
    /// <para>When to use: On SQLITE_BUSY, SQLITE_LOCKED or a sharing violation.</para>
    /// <para>Expected outcome: A sentence that asks to close it and retry.</para>
    /// </remarks>
    InUse,

    /// <summary>The recording was not saved completely.</summary>
    /// <remarks>
    /// <para>Purpose: Reading a file with a write-ahead log or a hot journal would change files beside it.</para>
    /// <para>When to use: When a write-ahead log is declared, or SQLite reports a read-only file with a journal to undo.</para>
    /// <para>Expected outcome: A sentence that asks to open it once in the Electron game.</para>
    /// </remarks>
    NotClosed,

    /// <summary>The recording is damaged.</summary>
    /// <remarks>
    /// <para>Purpose: Covers corrupt pages, a file that is not a database and payloads that do not unpack or parse.</para>
    /// <para>When to use: When a read finds data that cannot be right.</para>
    /// <para>Expected outcome: A sentence that says it is damaged.</para>
    /// </remarks>
    Damaged,

    /// <summary>The recording is too large to watch.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a hostile file from filling the memory.</para>
    /// <para>When to use: When a limit on turns, packed bytes or unpacked bytes is passed.</para>
    /// <para>Expected outcome: A sentence that says it is too large.</para>
    /// </remarks>
    TooLarge,

    /// <summary>The map of the recording is not installed.</summary>
    /// <remarks>
    /// <para>Purpose: Refuses before any map is loaded.</para>
    /// <para>When to use: When the map ID is not among the installed maps or not known.</para>
    /// <para>Expected outcome: A sentence that names the map when the port knows it.</para>
    /// </remarks>
    MapNotInstalled,

    /// <summary>The recording does not fit the installed map.</summary>
    /// <remarks>
    /// <para>Purpose: Refuses a recording with a hex, a unit or a home that the loaded map lacks.</para>
    /// <para>When to use: After the map is loaded.</para>
    /// <para>Expected outcome: A sentence that names the installed map.</para>
    /// </remarks>
    MapDiffers,
}
