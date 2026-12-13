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
    public const int ApplicationId = 0x41574744;

    /// <summary>The format version. Any later change to a table or a stored value raises it by one.</summary>
    public const int FormatVersion = 1;

    /// <summary>The extension of a match file.</summary>
    public const string Extension = ".sqlite";

    /// <summary>The scenario the reference stores for a match between regions.</summary>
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
