using System.Globalization;

namespace AgentWars.Core.Storage;

/// <summary>The constants that make a match file recognizable.</summary>
/// <remarks>
/// <para>Purpose: Keeps the application ID, the format version and the file name pattern in one place.</para>
/// <para>When to use: By the match file when it creates a file, and by the reader when it checks one.</para>
/// <para>Expected outcome: The same values for every file this build writes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class MatchFileSettings
{
    /// <summary>The application ID, the letters AWGD. The reference uses a different one because neither program can read the other's file.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a match file from any other SQLite file before a table is read.</para>
    /// <para>When to use: When a file is created and when it is read.</para>
    /// <para>Expected outcome: A frozen number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int ApplicationId = 0x41574744;

    /// <summary>The application ID of the Electron game's files, the letters AWSV.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a load tell a recording of the Electron game from any other SQLite file, because both programs use the extension <c>.agentwars</c>.</para>
    /// <para>When to use: By the checks of a match file and by the reader of a recording.</para>
    /// <para>Expected outcome: A frozen number, the same in every release of the Electron game since 2.20.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int ElectronApplicationId = 0x41575356;

    /// <summary>The format version. Any later change to a table or a stored value raises it by one.</summary>
    /// <remarks>
    /// <para>Purpose: A program refuses a file that it would misread.</para>
    /// <para>When to use: When a file is created and when it is read.</para>
    /// <para>Expected outcome: 12, where 6 adds the statistics table, 7 the stored tactical battle, 8 what a load needs (the side codes, the commanders and their tallies, the battle notes, the chosen battles and the sight cue facts) 9 the options of several humans and the marks of the stand-in, 10 the steps that each unit has lost, 11 each unit's service record, and 12 the steps that each battle sub-unit has lost. A file of version 8, 9, 10 or 11 is upgraded once, when it is opened for writing, and older files are refused.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int FormatVersion = 12;

    /// <summary>The oldest format version that <see cref="MatchFileUpgrade"/> turns into the current one.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a match saved before the options and the stand-in marks of several humans be kept.</para>
    /// <para>When to use: By the checks of a file that is opened for writing and by the inspector.</para>
    /// <para>Expected outcome: 8. A version below it, and a version above <see cref="FormatVersion"/>, stay refused.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int OldestUpgradable = 8;

    /// <summary>The extension of a match file.</summary>
    /// <remarks>
    /// <para>Purpose: Lets other tools recognize the file as SQLite.</para>
    /// <para>When to use: By <see cref="FileName"/>.</para>
    /// <para>Expected outcome: A text that starts with a dot.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Extension = ".sqlite";

    /// <summary>The scenario the reference stores for a match between regions.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the meaning of <c>scenario_id</c> the same as in the reference.</para>
    /// <para>When to use: When the fixed keys are written.</para>
    /// <para>Expected outcome: A frozen text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string ScenarioId = "region_vs_region";

    /// <summary>Builds a file name from the time and the match ID.</summary>
    /// <remarks>
    /// <para>Purpose: Names a file so that files sort by time and two matches never share a name.</para>
    /// <para>When to use: When a match file is created.</para>
    /// <para>Expected outcome: <c>match-20260102T030405Z-{32 hex digits}.sqlite</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="now">The time in UTC.</param>
    /// <param name="matchId">The match ID.</param>
    public static string FileName(DateTimeOffset now, Guid matchId) =>
        string.Create(CultureInfo.InvariantCulture, $"match-{now.UtcDateTime:yyyyMMdd'T'HHmmss'Z'}-{matchId:N}{Extension}");
}
