namespace AgentWars.Core.Storage;

/// <summary>Names the reasons why a match file cannot be opened as a match.</summary>
/// <remarks>
/// <para>Purpose: Lets a caller show one plain sentence for each reason, without the text of an exception and without a path.</para>
/// <para>When to use: Read from <see cref="MatchStorageException.Problem"/>, and turned into a sentence by <see cref="MatchFileMessages.For"/>.</para>
/// <para>Expected outcome: The members are in the order in which the checks run, and each is the first check that failed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum MatchFileProblem
{
    /// <summary>There is no file.</summary>
    /// <remarks>
    /// <para>Purpose: The path names nothing.</para>
    /// <para>When to use: When the file does not exist.</para>
    /// <para>Expected outcome: The first check.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Missing,

    /// <summary>The file is not a match file of Agent Wars.</summary>
    /// <remarks>
    /// <para>Purpose: A text file, another program's database or a file of another kind.</para>
    /// <para>When to use: When the file is not a database, or its application ID is not ours.</para>
    /// <para>Expected outcome: Reported before the version is looked at.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    NotAMatchFile,

    /// <summary>The file was saved with another format version.</summary>
    /// <remarks>
    /// <para>Purpose: This program reads only its own version.</para>
    /// <para>When to use: When the stored version differs from <see cref="MatchFileSettings.FormatVersion"/>.</para>
    /// <para>Expected outcome: Reported for an older and for a newer file alike.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    OtherVersion,

    /// <summary>The file has no match in it.</summary>
    /// <remarks>
    /// <para>Purpose: A fresh file that never held a state.</para>
    /// <para>When to use: When the opening state's table or its map is missing.</para>
    /// <para>Expected outcome: Reported before the map is looked at.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    NoMatch,

    /// <summary>The match was played on a map that is not available.</summary>
    /// <remarks>
    /// <para>Purpose: The catalog does not list the map, or its packs are not on this computer.</para>
    /// <para>When to use: When the stored map ID cannot be loaded.</para>
    /// <para>Expected outcome: The last check.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    UnknownMap,

    /// <summary>Another window or program holds the file.</summary>
    /// <remarks>
    /// <para>Purpose: A running match keeps its file locked, and a second writer would corrupt it.</para>
    /// <para>When to use: When the database answers that it is busy.</para>
    /// <para>Expected outcome: Reported before any content is read.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    InUse,

    /// <summary>The file cannot be read.</summary>
    /// <remarks>
    /// <para>Purpose: A truncated or broken file, or a value that is not a stored game value.</para>
    /// <para>When to use: When the content fails to read, though the checks before it passed.</para>
    /// <para>Expected outcome: A full disk or a missing permission is not this problem.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Damaged,

    /// <summary>The file is a recording of the Electron game.</summary>
    /// <remarks>
    /// <para>Purpose: Both programs use the extension <c>.agentwars</c>, and a person can give a recording where a saved match is asked for.</para>
    /// <para>When to use: When the application ID of the file is the Electron game's.</para>
    /// <para>Expected outcome: Reported by the first check of the file's bytes, with a sentence that names the button that opens a recording.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    ElectronRecording,
}
